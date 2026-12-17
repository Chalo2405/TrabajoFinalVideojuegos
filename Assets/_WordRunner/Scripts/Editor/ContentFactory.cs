// ============================================================================
// Fábrica de assets de contenido: tiles, animaciones, prefabs y mapas de nivel.
// La usa WordRunnerBuilder. Todo se crea por código para que el resultado sea
// reproducible y cualquier integrante pueda regenerarlo con un clic.
// ============================================================================
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using WordRunner.Core;
using WordRunner.Levels;
using WordRunner.Player;
using WordRunner.Words;

namespace WordRunner.EditorTools
{
    internal static class ContentFactory
    {
        // ---------------- Orden de dibujo (Sorting Order, capa Default) ----------------
        public const int OrderSky = -100, OrderMountains = -90, OrderHills = -80, OrderTrees = -70;
        public const int OrderDecoBack = -5, OrderTiles = 0, OrderProps = 5, OrderPickups = 10, OrderPlayer = 20, OrderFx = 30;

        // =====================================================================
        // Assets básicos
        // =====================================================================
        public static PlayerMovementConfig CreateMovementConfig()
        {
            var cfg = ScriptableObject.CreateInstance<PlayerMovementConfig>();
            cfg.groundLayers = 1 << BuilderUtil.GroundLayer;
            return BuilderUtil.CreateOrReplaceAsset(cfg, $"{BuilderUtil.Root}/Data/PlayerMovementConfig.asset");
        }

        public static PhysicsMaterial2D CreateNoFriction()
        {
            var m = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
            return BuilderUtil.CreateOrReplaceAsset(m, $"{BuilderUtil.Settings}/NoFriction.physicsMaterial2D");
        }

        public static Material CreateParticleMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            var mat = new Material(shader) { name = "M_Particles" };
            var dot = BuilderUtil.Sprite("particle_dot");
            if (dot != null) mat.mainTexture = dot.texture;
            return BuilderUtil.CreateOrReplaceAsset(mat, $"{BuilderUtil.Settings}/M_Particles.mat");
        }

        /// <summary>Rule Tile de suelo: hierba si no hay suelo encima, tierra en el resto.</summary>
        public static RuleTile CreateGroundRuleTile()
        {
            var rt = ScriptableObject.CreateInstance<RuleTile>();
            rt.m_DefaultSprite = BuilderUtil.Sprite("tile_dirt");
            rt.m_DefaultColliderType = Tile.ColliderType.Grid;
            var top = new RuleTile.TilingRule
            {
                m_Sprites = new[] { BuilderUtil.Sprite("tile_grass") },
                m_ColliderType = Tile.ColliderType.Grid,
                m_Neighbors = new List<int> { RuleTile.TilingRuleOutput.Neighbor.NotThis },
                m_NeighborPositions = new List<Vector3Int> { new(0, 1, 0) }
            };
            rt.m_TilingRules.Add(top);
            return BuilderUtil.CreateOrReplaceAsset(rt, $"{BuilderUtil.Tiles}/RT_Ground.asset");
        }

        public static Tile CreatePlatformTile()
        {
            var t = ScriptableObject.CreateInstance<Tile>();
            t.sprite = BuilderUtil.Sprite("tile_platform");
            t.colliderType = Tile.ColliderType.Sprite;
            return BuilderUtil.CreateOrReplaceAsset(t, $"{BuilderUtil.Tiles}/T_Platform.asset");
        }

        // =====================================================================
        // Animaciones del jugador
        // =====================================================================
        private static AnimationClip SpriteClip(string name, (string sprite, float time)[] keys, bool loop, float length)
        {
            var clip = new AnimationClip { frameRate = 12, name = name };
            var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            var frames = keys.Select(k => new ObjectReferenceKeyframe { time = k.time, value = BuilderUtil.Sprite(k.sprite) }).ToList();
            // Último fotograma repetido para fijar la duración del clip.
            frames.Add(new ObjectReferenceKeyframe { time = length, value = BuilderUtil.Sprite(keys[keys.Length - 1].sprite) });
            AnimationUtility.SetObjectReferenceCurve(clip, binding, frames.ToArray());
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            return BuilderUtil.CreateOrReplaceAsset(clip, $"{BuilderUtil.Animation}/{name}.anim");
        }

        /// <summary>Animator con estados Idle, Run, Jump, Fall, Land y Hurt.</summary>
        public static AnimatorController CreatePlayerAnimator()
        {
            var idle = SpriteClip("Player_Idle", new[] { ("player_idle_0", 0f), ("player_idle_1", 1.6f), ("player_idle_0", 1.75f) }, true, 1.8f);
            var run = SpriteClip("Player_Run", new[] { ("player_run_0", 0f), ("player_run_1", 0.1f) }, true, 0.2f);
            var jump = SpriteClip("Player_Jump", new[] { ("player_jump", 0f) }, true, 0.1f);
            var fall = SpriteClip("Player_Fall", new[] { ("player_fall", 0f) }, true, 0.1f);
            var land = SpriteClip("Player_Land", new[] { ("player_land", 0f) }, false, 0.12f);
            var hurt = SpriteClip("Player_Hurt", new[] { ("player_hurt", 0f) }, false, 0.4f);

            string path = $"{BuilderUtil.Animation}/Player.controller";
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null) AssetDatabase.DeleteAsset(path);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("VelY", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Land", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;
            var sIdle = sm.AddState("Idle", new Vector3(300, 0));
            var sRun = sm.AddState("Run", new Vector3(300, 120));
            var sJump = sm.AddState("Jump", new Vector3(600, -60));
            var sFall = sm.AddState("Fall", new Vector3(600, 60));
            var sLand = sm.AddState("Land", new Vector3(600, 180));
            var sHurt = sm.AddState("Hurt", new Vector3(0, 240));
            sIdle.motion = idle; sRun.motion = run; sJump.motion = jump; sFall.motion = fall; sLand.motion = land; sHurt.motion = hurt;
            sm.defaultState = sIdle;

            AnimatorStateTransition T(AnimatorState from, AnimatorState to)
            {
                var t = from.AddTransition(to);
                t.hasExitTime = false; t.duration = 0f; t.hasFixedDuration = true;
                return t;
            }

            T(sIdle, sRun).AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
            T(sRun, sIdle).AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
            foreach (var ground in new[] { sIdle, sRun, sLand })
            {
                var toJump = T(ground, sJump);
                toJump.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");
                toJump.AddCondition(AnimatorConditionMode.Greater, 0.1f, "VelY");
                var toFall = T(ground, sFall);
                toFall.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");
                toFall.AddCondition(AnimatorConditionMode.Less, -0.5f, "VelY");
            }
            T(sJump, sFall).AddCondition(AnimatorConditionMode.Less, 0f, "VelY");
            T(sJump, sLand).AddCondition(AnimatorConditionMode.If, 0, "Grounded");
            T(sFall, sLand).AddCondition(AnimatorConditionMode.If, 0, "Grounded");
            T(sLand, sRun).AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
            var landToIdle = sLand.AddTransition(sIdle);
            landToIdle.hasExitTime = true; landToIdle.exitTime = 1f; landToIdle.duration = 0f;

            var anyHurt = sm.AddAnyStateTransition(sHurt);
            anyHurt.AddCondition(AnimatorConditionMode.If, 0, "Hurt");
            anyHurt.canTransitionToSelf = false; anyHurt.duration = 0f; anyHurt.hasExitTime = false;
            var hurtToIdle = sHurt.AddTransition(sIdle);
            hurtToIdle.hasExitTime = true; hurtToIdle.exitTime = 1f; hurtToIdle.duration = 0f;

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        // =====================================================================
        // Ayudantes de componentes
        // =====================================================================
        public static SpriteRenderer AddSprite(GameObject go, string sprite, int order)
        {
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = BuilderUtil.Sprite(sprite);
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>Luz puntual 2D. 'halo' > 0 activa la luz volumétrica (resplandor visible en el aire).</summary>
        public static Light2D AddPointLight(GameObject go, Color color, float radius, float intensity, float halo = 0f)
        {
            var l = go.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = color;
            l.pointLightOuterRadius = radius;
            l.pointLightInnerRadius = radius * 0.15f;
            l.intensity = intensity;
            l.falloffIntensity = 0.65f;
            if (halo > 0f)
            {
                l.volumetricEnabled = true;
                l.volumeIntensity = halo;
            }
            return l;
        }

        /// <summary>Sistema de partículas configurado para pixel art 2D.</summary>
        public static ParticleSystem AddParticles(GameObject go, Material mat, Color color, float lifetimeMin, float lifetimeMax,
            float speedMin, float speedMax, float sizeMin, float sizeMax, float gravity, float rate, bool loop, bool playOnAwake,
            bool worldSpace, int order = OrderFx)
        {
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 1f;
            main.loop = loop;
            main.playOnAwake = playOnAwake;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetimeMin, lifetimeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startColor = color;
            main.gravityModifier = gravity;
            main.maxParticles = 100;
            main.simulationSpace = worldSpace ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;

            var em = ps.emission;
            em.rateOverTime = rate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.2f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(grad);

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.sortingOrder = order;
            return ps;
        }

        private static void Burst(ParticleSystem ps, int count)
        {
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        }

        // =====================================================================
        // Prefabs
        // =====================================================================
        public sealed class PrefabSet
        {
            public GameObject player, wordPickup, collectBurst, spikes, killZone, movingPlatform, checkpoint, exitDoor, spring;
        }

        public static PrefabSet CreatePrefabs(PlayerMovementConfig cfg, PhysicsMaterial2D noFriction, Material particleMat, AnimatorController animator)
        {
            var set = new PrefabSet();
            set.collectBurst = CreateCollectBurst(particleMat);
            set.wordPickup = CreateWordPickup(particleMat, set.collectBurst);
            set.player = CreatePlayer(cfg, noFriction, particleMat, animator);
            set.spikes = CreateSpikes();
            set.killZone = CreateKillZone();
            set.movingPlatform = CreateMovingPlatform();
            set.checkpoint = CreateCheckpoint(particleMat);
            set.exitDoor = CreateExitDoor(particleMat);
            set.spring = CreateSpring();
            return set;
        }

        private static GameObject CreateCollectBurst(Material mat)
        {
            var go = new GameObject("CollectBurst");
            var ps = AddParticles(go, mat, Color.white, 0.35f, 0.6f, 2f, 5f, 0.12f, 0.25f, 0.6f, 0f, false, true, true);
            Burst(ps, 22);
            var main = ps.main;
            main.stopAction = ParticleSystemStopAction.Destroy;
            return BuilderUtil.SavePrefab(go, $"{BuilderUtil.Prefabs}/FX/CollectBurst.prefab");
        }

        private static GameObject CreateWordPickup(Material mat, GameObject burstPrefab)
        {
            var root = new GameObject("WordPickup") { layer = BuilderUtil.PickupLayer };
            var col = root.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.8f, 1.1f);
            var pickup = root.AddComponent<WordPickup>();

            var visual = BuilderUtil.Child(root, "Visual");
            var bubbleGo = BuilderUtil.Child(visual, "Bubble");
            var bubble = AddSprite(bubbleGo, "word_bubble", OrderPickups - 1);
            bubble.drawMode = SpriteDrawMode.Sliced;
            bubble.size = new Vector2(1.6f, 0.9f);
            // Unlit: el panel oscuro conserva el contraste aunque la palabra tenga su propia luz.
            var unlit = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
            if (unlit != null) bubble.sharedMaterial = unlit;

            var labelGo = BuilderUtil.Child(visual, "Label");
            var label = labelGo.AddComponent<TextMeshPro>();
            label.text = "word";
            label.fontSize = 6f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.sortingOrder = OrderPickups;
            label.rectTransform.sizeDelta = new Vector2(6f, 1.2f);

            var glowGo = BuilderUtil.Child(visual, "Glow");
            var glow = AddPointLight(glowGo, Color.white, 2.2f, 1.1f, halo: 0.05f);

            var sparkGo = BuilderUtil.Child(visual, "Sparkles");
            var sparkles = AddParticles(sparkGo, mat, Color.white, 0.8f, 1.2f, 0.2f, 0.5f, 0.05f, 0.1f, -0.05f, 4f, true, true, false, OrderPickups - 2);
            var sh = sparkles.shape; sh.radius = 0.6f;

            BuilderUtil.SetField(pickup, "visualRoot", visual.transform);
            BuilderUtil.SetField(pickup, "label", label);
            BuilderUtil.SetField(pickup, "bubble", bubble);
            BuilderUtil.SetField(pickup, "glow", glow);
            BuilderUtil.SetField(pickup, "sparkles", sparkles);
            BuilderUtil.SetField(pickup, "collectBurstPrefab", burstPrefab.GetComponent<ParticleSystem>());
            BuilderUtil.SetField(pickup, "collectClip", BuilderUtil.Clip("sfx_pickup"));
            BuilderUtil.SetField(pickup, "rejectClip", BuilderUtil.Clip("sfx_reject"));
            return BuilderUtil.SavePrefab(root, $"{BuilderUtil.Prefabs}/WordPickup.prefab");
        }

        private static GameObject CreatePlayer(PlayerMovementConfig cfg, PhysicsMaterial2D noFriction, Material mat, AnimatorController animator)
        {
            var root = new GameObject("Player") { layer = BuilderUtil.PlayerLayer, tag = "Player" };
            var rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.sharedMaterial = noFriction;

            var capsule = root.AddComponent<CapsuleCollider2D>();
            capsule.size = new Vector2(0.62f, 0.86f);
            capsule.offset = new Vector2(0f, 0.43f);
            capsule.sharedMaterial = noFriction;

            var controller = root.AddComponent<PlayerController>();
            BuilderUtil.SetField(controller, "config", cfg);

            var visual = BuilderUtil.Child(root, "Visual");
            var sr = AddSprite(visual, "player_idle_0", OrderPlayer);
            var anim = visual.AddComponent<Animator>();
            anim.runtimeAnimatorController = animator;

            var dustGo = BuilderUtil.Child(root, "Dust", new Vector3(0f, 0.05f, 0f));
            var dust = AddParticles(dustGo, mat, new Color(0.85f, 0.85f, 0.95f, 0.8f), 0.25f, 0.45f, 0.6f, 1.6f, 0.1f, 0.2f, -0.1f, 0f, false, false, true, OrderPlayer - 1);
            var dsh = dust.shape; dsh.shapeType = ParticleSystemShapeType.Cone; dsh.angle = 70f; dsh.radius = 0.15f;
            dustGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            var lightGo = BuilderUtil.Child(root, "PlayerLight", new Vector3(0f, 0.5f, 0f));
            AddPointLight(lightGo, new Color(1f, 0.93f, 0.85f), 3.5f, 0.8f);

            var animCtrl = root.AddComponent<PlayerAnimationController>();
            BuilderUtil.SetField(animCtrl, "animator", anim);
            BuilderUtil.SetField(animCtrl, "visual", visual.transform);
            BuilderUtil.SetField(animCtrl, "dustParticles", dust);

            var health = root.AddComponent<PlayerHealth>();
            BuilderUtil.SetField(health, "spriteRenderer", sr);

            return BuilderUtil.SavePrefab(root, $"{BuilderUtil.Prefabs}/Player.prefab");
        }

        private static GameObject CreateSpikes()
        {
            var root = new GameObject("Spikes") { layer = BuilderUtil.HazardLayer };
            AddSprite(root, "spikes", OrderProps);
            var col = root.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.85f, 0.4f);
            col.offset = new Vector2(0f, -0.28f);
            root.AddComponent<Hazard>();
            return BuilderUtil.SavePrefab(root, $"{BuilderUtil.Prefabs}/Obstacles/Spikes.prefab");
        }

        private static GameObject CreateSpring()
        {
            var root = new GameObject("Spring") { layer = BuilderUtil.HazardLayer };
            var visual = BuilderUtil.Child(root, "Visual");
            AddSprite(visual, "spring", OrderProps);
            var col = root.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.9f, 0.35f);
            col.offset = new Vector2(0f, 0.6f);
            var spring = root.AddComponent<Spring>();
            BuilderUtil.SetField(spring, "visual", visual.transform);
            BuilderUtil.SetField(spring, "bounceClip", BuilderUtil.Clip("sfx_jump"));
            return BuilderUtil.SavePrefab(root, $"{BuilderUtil.Prefabs}/Obstacles/Spring.prefab");
        }

        private static GameObject CreateKillZone()
        {
            var root = new GameObject("KillZone") { layer = BuilderUtil.HazardLayer };
            var col = root.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(10f, 2f);
            var hz = root.AddComponent<Hazard>();
            BuilderUtil.SetBool(hz, "instantRespawn", true);
            return BuilderUtil.SavePrefab(root, $"{BuilderUtil.Prefabs}/Obstacles/KillZone.prefab");
        }

        private static GameObject CreateMovingPlatform()
        {
            var root = new GameObject("MovingPlatform") { layer = BuilderUtil.GroundLayer };
            AddSprite(root, "platform_moving", OrderTiles);
            var col = root.AddComponent<BoxCollider2D>();
            col.size = new Vector2(3f, 0.5f);
            // De un solo sentido: se sube saltando desde abajo (sin golpearse la cabeza) y un
            // ascensor que baja no aplasta al jugador que espera debajo.
            col.usedByEffector = true;
            var effector = root.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;
            effector.useSideFriction = false;
            var rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            root.AddComponent<MovingPlatform>();
            return BuilderUtil.SavePrefab(root, $"{BuilderUtil.Prefabs}/Obstacles/MovingPlatform.prefab");
        }

        private static GameObject CreateCheckpoint(Material mat)
        {
            var root = new GameObject("Checkpoint");
            var flagGo = BuilderUtil.Child(root, "Flag");
            var flag = AddSprite(flagGo, "flag_off", OrderProps);
            var col = root.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1f, 2f);
            col.offset = new Vector2(0f, 1f);
            var lightGo = BuilderUtil.Child(root, "Light", new Vector3(0.2f, 1.6f, 0f));
            var light = AddPointLight(lightGo, WordRunnerPalette.Correct, 3.5f, 1.4f, halo: 0.1f);
            var fxGo = BuilderUtil.Child(root, "Activate", new Vector3(0.2f, 1.6f, 0f));
            var fx = AddParticles(fxGo, mat, WordRunnerPalette.Correct, 0.4f, 0.8f, 1.5f, 3.5f, 0.1f, 0.2f, 0.3f, 0f, false, false, true);
            Burst(fx, 18);

            var cp = root.AddComponent<Checkpoint>();
            BuilderUtil.SetField(cp, "flagRenderer", flag);
            BuilderUtil.SetField(cp, "inactiveSprite", BuilderUtil.Sprite("flag_off"));
            BuilderUtil.SetField(cp, "activeSprite", BuilderUtil.Sprite("flag_on"));
            BuilderUtil.SetField(cp, "flagLight", light);
            BuilderUtil.SetField(cp, "activateParticles", fx);
            return BuilderUtil.SavePrefab(root, $"{BuilderUtil.Prefabs}/Checkpoint.prefab");
        }

        private static GameObject CreateExitDoor(Material mat)
        {
            var root = new GameObject("ExitDoor");
            var doorGo = BuilderUtil.Child(root, "Door");
            var door = AddSprite(doorGo, "door_closed", OrderProps);
            var col = root.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.8f, 1.6f);
            col.offset = new Vector2(0f, 0.8f);
            var lightGo = BuilderUtil.Child(root, "Light", new Vector3(0f, 1.2f, 0f));
            var light = AddPointLight(lightGo, WordRunnerPalette.Error, 4f, 1.6f, halo: 0.15f);
            var fxGo = BuilderUtil.Child(root, "OpenFx", new Vector3(0f, 1f, 0f));
            var fx = AddParticles(fxGo, mat, WordRunnerPalette.Correct, 0.6f, 1.2f, 1f, 3f, 0.1f, 0.22f, -0.2f, 0f, false, false, true);
            Burst(fx, 40);
            var audio = root.AddComponent<AudioSource>();
            audio.playOnAwake = false;

            var exit = root.AddComponent<ExitDoor>();
            BuilderUtil.SetField(exit, "doorRenderer", door);
            BuilderUtil.SetField(exit, "closedSprite", BuilderUtil.Sprite("door_closed"));
            BuilderUtil.SetField(exit, "openSprite", BuilderUtil.Sprite("door_open"));
            BuilderUtil.SetField(exit, "doorLight", light);
            BuilderUtil.SetField(exit, "openParticles", fx);
            BuilderUtil.SetField(exit, "audioSource", audio);
            BuilderUtil.SetField(exit, "openClip", BuilderUtil.Clip("sfx_door"));
            return BuilderUtil.SavePrefab(root, $"{BuilderUtil.Prefabs}/ExitDoor.prefab");
        }

        // =====================================================================
        // Mapas de nivel
        // =====================================================================
        public sealed class MapSpec
        {
            public string name;
            public int width, height;
            public List<(int x0, int x1, int h)> ground = new();      // suelo de x0 a x1-1, superficie en y = h
            public List<(int x, int y, int len)> platforms = new();   // plataformas one-way (superficie en y+1)
            public List<(int x, int y)> spikes = new();
            public List<Vector2> checkpoints = new();
            public List<(Vector2 pos, Vector2 travel, float speed)> movers = new();
            public List<Vector2> lamps = new();
            public List<(string sprite, Vector2 pos)> deco = new();
            public Vector2 playerStart, door;
            public Vector2[] spawnPoints;
            // Añadidos para los 6 mapas de la entrega final:
            public List<(int x, int y, int w, int h)> blocks = new(); // bloques sólidos: islas, techos, pilares
            public List<Vector2> springs = new();                     // trampolines (posición de la base)
            public MapTheme theme = new();
        }

        /// <summary>Colores de cada mapa: cielo y capas del fondo, tiles, luz global y faroles.</summary>
        public sealed class MapTheme
        {
            public Color sky = Color.white, mountains = Color.white, hills = Color.white, trees = Color.white;
            /// <summary>Cielo propio del mapa. Con siluetas "neutras" (blancas) los colores de arriba son los colores finales.</summary>
            public string skySprite = "bg_sky";
            public bool neutralLayers;
            public Color tiles = Color.white, platforms = Color.white;
            public Color light = new Color(0.55f, 0.6f, 1f);
            public float lightIntensity = 0.38f;
            public Color lamp = new Color(1f, 0.72f, 0.42f);
        }

        public static GameObject CreateMapPrefab(MapSpec spec, PrefabSet prefabs, RuleTile groundTile, Tile platformTile, LevelData previewLevel)
        {
            var root = new GameObject(spec.name);
            var map = root.AddComponent<LevelMap>();

            // --- Grid y tilemaps ---
            var gridGo = BuilderUtil.Child(root, "Grid");
            gridGo.AddComponent<Grid>();

            var groundGo = BuilderUtil.Child(gridGo, "Ground");
            groundGo.layer = BuilderUtil.GroundLayer;
            var ground = groundGo.AddComponent<Tilemap>();
            groundGo.AddComponent<TilemapRenderer>().sortingOrder = OrderTiles;
            var groundRb = groundGo.AddComponent<Rigidbody2D>();
            groundRb.bodyType = RigidbodyType2D.Static;
            var groundCol = groundGo.AddComponent<TilemapCollider2D>();
            groundCol.compositeOperation = Collider2D.CompositeOperation.Merge;
            var composite = groundGo.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;

            foreach (var (x0, x1, h) in spec.ground)
                for (int x = x0; x < x1; x++)
                    for (int y = -4; y < h; y++)
                        ground.SetTile(new Vector3Int(x, y, 0), groundTile);
            foreach (var (bx, by, bw, bh) in spec.blocks)
                for (int x = bx; x < bx + bw; x++)
                    for (int y = by; y < by + bh; y++)
                        ground.SetTile(new Vector3Int(x, y, 0), groundTile);
            ground.color = spec.theme.tiles;

            var platGo = BuilderUtil.Child(gridGo, "Platforms");
            platGo.layer = BuilderUtil.GroundLayer;
            var plat = platGo.AddComponent<Tilemap>();
            platGo.AddComponent<TilemapRenderer>().sortingOrder = OrderTiles;
            var platCol = platGo.AddComponent<TilemapCollider2D>();
            platCol.usedByEffector = true;
            var effector = platGo.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;
            foreach (var (x, y, len) in spec.platforms)
                for (int i = 0; i < len; i++)
                    plat.SetTile(new Vector3Int(x + i, y, 0), platformTile);
            plat.color = spec.theme.platforms;

            // --- Fondo parallax de 3 capas + cielo ---
            var bg = BuilderUtil.Child(root, "Background");
            float centerX = spec.width / 2f;
            float bgWidth = spec.width + 80f;
            // Cámara de referencia: donde arranca la cámara (sobre el jugador).
            Vector2 refCam = spec.playerStart + new Vector2(0f, 1.5f);
            var th = spec.theme;
            string sfx = th.neutralLayers ? "_n" : "";
            Parallax(bg, "Sky", th.skySprite, OrderSky, new Vector3(refCam.x, refCam.y + 1f, 0f), new Vector2(60f, 16f), 1f, 1f, refCam).color = th.sky;
            Parallax(bg, "Mountains", "bg_mountains" + sfx, OrderMountains, new Vector3(refCam.x, -0.5f, 0f), new Vector2(bgWidth, 4.5f), 0.85f, 0.9f, refCam).color = th.mountains;
            Parallax(bg, "Hills", "bg_hills" + sfx, OrderHills, new Vector3(refCam.x, -1f, 0f), new Vector2(bgWidth, 3.5f), 0.65f, 0.8f, refCam).color = th.hills;
            Parallax(bg, "Trees", "bg_trees" + sfx, OrderTrees, new Vector3(refCam.x, -1.5f, 0f), new Vector2(bgWidth, 3.5f), 0.4f, 0.6f, refCam).color = th.trees;

            // --- Luces 2D ---
            var lights = BuilderUtil.Child(root, "Lights");
            var globalGo = BuilderUtil.Child(lights, "GlobalLight");
            var global = globalGo.AddComponent<Light2D>();
            global.lightType = Light2D.LightType.Global;
            global.color = th.light;
            global.intensity = th.lightIntensity;
            foreach (var lp in spec.lamps)
            {
                var lampGo = BuilderUtil.Child(lights, "Lamp", lp);
                AddSprite(lampGo, "deco_lamp", OrderDecoBack);
                var lightGo = BuilderUtil.Child(lampGo, "Light", new Vector3(0f, 1.3f, 0f));
                AddPointLight(lightGo, th.lamp, 5f, 1.6f, halo: 0.12f);
            }

            // --- Decoración ---
            var deco = BuilderUtil.Child(root, "Decoration");
            foreach (var (sprite, pos) in spec.deco)
                AddSprite(BuilderUtil.Child(deco, sprite, pos), sprite, OrderDecoBack);

            // --- Obstáculos ---
            var hazards = BuilderUtil.Child(root, "Hazards");
            foreach (var (x, y) in spec.spikes)
                Place(prefabs.spikes, hazards, new Vector2(x + 0.5f, y + 0.5f));
            var kill = Place(prefabs.killZone, hazards, new Vector2(centerX, -7f));
            kill.GetComponent<BoxCollider2D>().size = new Vector2(spec.width + 60f, 2f);
            foreach (var sp in spec.springs) Place(prefabs.spring, hazards, sp);
            foreach (var (pos, travel, speed) in spec.movers)
            {
                var mover = Place(prefabs.movingPlatform, hazards, pos);
                mover.GetComponent<MovingPlatform>().Configure(travel, speed);
                EditorUtility.SetDirty(mover.GetComponent<MovingPlatform>());
            }

            // --- Checkpoints, inicio y puerta ---
            var gameplay = BuilderUtil.Child(root, "Gameplay");
            foreach (var cp in spec.checkpoints) Place(prefabs.checkpoint, gameplay, cp);
            var start = BuilderUtil.Child(gameplay, "PlayerStart", spec.playerStart + new Vector2(0f, 0.05f));
            var door = Place(prefabs.exitDoor, gameplay, spec.door);
            var words = BuilderUtil.Child(gameplay, "Words");

            // --- Límites de cámara (confiner) ---
            var boundsGo = BuilderUtil.Child(root, "CameraBounds");
            boundsGo.layer = BuilderUtil.CameraBoundsLayer;
            var poly = boundsGo.AddComponent<PolygonCollider2D>();
            poly.isTrigger = true;
            poly.points = new[]
            {
                new Vector2(-1f, -2.5f), new Vector2(spec.width + 1f, -2.5f),
                new Vector2(spec.width + 1f, spec.height), new Vector2(-1f, spec.height)
            };

            map.playerStart = start.transform;
            map.exitDoor = door.GetComponent<ExitDoor>();
            map.cameraBounds = poly;
            map.wordContainer = words.transform;
            map.previewLevel = previewLevel;

            return BuilderUtil.SavePrefab(root, $"{BuilderUtil.Prefabs}/Levels/{spec.name}.prefab");
        }

        private static SpriteRenderer Parallax(GameObject parent, string name, string sprite, int order, Vector3 pos, Vector2 size,
                                     float fx, float fy, Vector2 refCam)
        {
            var go = BuilderUtil.Child(parent, name, pos);
            var sr = AddSprite(go, sprite, order);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = size;
            go.AddComponent<ParallaxLayer>().Configure(fx, fy, refCam);
            return sr;
        }

        private static GameObject Place(GameObject prefab, GameObject parent, Vector2 pos)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.transform);
            go.transform.position = pos;
            return go;
        }
    }
}
