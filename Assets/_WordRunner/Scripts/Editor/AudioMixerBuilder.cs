// ============================================================================
// RF13 - Crea el Audio Mixer del juego: Resources/Audio/WordRunnerMixer.mixer
//
//   Master
//    ├─ Music  (volumen expuesto "MusicVolume", filtro "Lowpass Simple")
//    ├─ SFX    (volumen expuesto "SfxVolume")
//    └─ Voice  (volumen expuesto "VoiceVolume")
//
//   Snapshots (transiciones según el desempeño, las usa PerformanceAudio):
//    - Normal  : mezcla estándar
//    - Tension : música apagada (paso bajo a 900 Hz) y un poco más grave
//    - Triumph : música brillante y un poco más aguda, efectos algo más fuertes
// Los volúmenes de Opciones mueven los parámetros expuestos (no chocan con los
// snapshots, que solo cambian el filtro y el tono).
//
// Unity no ofrece API pública para crear mixers por código, así que se usan por
// reflexión las clases internas del editor (AudioMixerController y compañía).
// Menú: WordRunner/Audio/Crear Audio Mixer.   Batch: -executeMethod ...AudioMixerBuilder.Batch
// ============================================================================
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace WordRunner.EditorTools
{
    public static class AudioMixerBuilder
    {
        public const string MixerPath = "Assets/_WordRunner/Resources/Audio/WordRunnerMixer.mixer";
        private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        [MenuItem("WordRunner/Audio/Crear Audio Mixer (RF13)")]
        public static void CreateMenu() => Create();

        public static void Batch()
        {
            try { Create(); AssetDatabase.SaveAssets(); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        private static Type T(string name)
        {
            var asm = typeof(Editor).Assembly;
            return asm.GetTypes().FirstOrDefault(t => t.Name == name) ?? throw new MissingMemberException($"No se encontró el tipo interno {name}");
        }

        private static object Call(object target, string method, params object[] args)
        {
            var type = target as Type ?? target.GetType();
            var m = type.GetMethods(All).FirstOrDefault(x => x.Name == method && x.GetParameters().Length == args.Length)
                    ?? throw new MissingMethodException(type.Name, method);
            return m.Invoke(target is Type ? null : target, args);
        }

        private static object Get(object target, string prop) =>
            target.GetType().GetProperty(prop, All)?.GetValue(target) ?? throw new MissingMemberException(target.GetType().Name, prop);

        private static void Set(object target, string prop, object value) =>
            (target.GetType().GetProperty(prop, All) ?? throw new MissingMemberException(target.GetType().Name, prop)).SetValue(target, value);

        public static AudioMixer Create()
        {
            System.IO.Directory.CreateDirectory("Assets/_WordRunner/Resources/Audio");
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(MixerPath) != null) AssetDatabase.DeleteAsset(MixerPath);

            var controllerType = T("AudioMixerController");
            var groupType = T("AudioMixerGroupController");
            var effectType = T("AudioMixerEffectController");
            var groupPathType = T("AudioGroupParameterPath");

            // Mixer con el grupo Master y el snapshot inicial.
            var controller = Call(controllerType, "CreateMixerControllerAtPath", MixerPath);
            var master = Get(controller, "masterGroup");

            object NewGroup(string name)
            {
                var g = Call(controller, "CreateNewGroup", name, false);
                Call(controller, "AddChildToParent", g, master);
                return g;
            }
            var music = NewGroup("Music");
            var sfx = NewGroup("SFX");
            var voice = NewGroup("Voice");

            // Volúmenes expuestos para Opciones.
            void Expose(object group, string name)
            {
                var guid = (GUID)Call(group, "GetGUIDForVolume");
                var path = Activator.CreateInstance(groupPathType, group, guid);
                Call(controller, "AddExposedParameter", path);
                var arr = (Array)Get(controller, "exposedParameters");
                for (int i = 0; i < arr.Length; i++)
                {
                    object p = arr.GetValue(i);
                    var guidField = p.GetType().GetField("guid", All);
                    if (!guid.Equals(guidField.GetValue(p))) continue;
                    p.GetType().GetField("name", All).SetValue(p, name);
                    arr.SetValue(p, i);
                }
                Set(controller, "exposedParameters", arr);
            }
            Expose(music, "MusicVolume");
            Expose(sfx, "SfxVolume");
            Expose(voice, "VoiceVolume");

            // Filtro paso bajo en la música (lo abre o cierra cada snapshot).
            var lowpass = Activator.CreateInstance(effectType, "Lowpass Simple");
            ((UnityEngine.Object)lowpass).hideFlags = HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset((UnityEngine.Object)lowpass, (UnityEngine.Object)controller);
            Call(lowpass, "PreallocateGUIDs");
            Call(music, "InsertEffect", lowpass, 1);
            string cutoff = FindParameter("Lowpass Simple", "cutoff") ?? "Cutoff freq";

            // Snapshots: Normal (el inicial), Tension y Triumph.
            var normal = Get(controller, "startSnapshot");
            ((UnityEngine.Object)normal).name = "Normal";
            Set(controller, "TargetSnapshot", normal);
            Call(controller, "CloneNewSnapshotFromTarget", false);
            var tension = Get(controller, "TargetSnapshot");
            ((UnityEngine.Object)tension).name = "Tension";
            Set(controller, "TargetSnapshot", normal);
            Call(controller, "CloneNewSnapshotFromTarget", false);
            var triumph = Get(controller, "TargetSnapshot");
            ((UnityEngine.Object)triumph).name = "Triumph";

            void Configure(object snapshot, float lowpassHz, float musicPitch, float sfxDb)
            {
                Call(lowpass, "SetValueForParameter", controller, snapshot, cutoff, lowpassHz);
                Call(snapshot, "SetValue", (GUID)Call(music, "GetGUIDForPitch"), musicPitch);
                Call(sfx, "SetValueForVolume", controller, snapshot, sfxDb);
            }
            Configure(normal, 22000f, 1f, 0f);
            Configure(tension, 900f, 0.96f, 0f);
            Configure(triumph, 22000f, 1.03f, 1.5f);

            Set(controller, "TargetSnapshot", normal);
            EditorUtility.SetDirty((UnityEngine.Object)controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(MixerPath, ImportAssetOptions.ForceUpdate);

            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            Debug.Log($"[Mixer] Creado {MixerPath}: grupos {string.Join(", ", mixer.FindMatchingGroups("Master").Select(g => g.name))}; " +
                      $"snapshots Normal/Tension/Triumph = {mixer.FindSnapshot("Normal") != null}/{mixer.FindSnapshot("Tension") != null}/{mixer.FindSnapshot("Triumph") != null}; " +
                      $"MusicVolume expuesto = {mixer.GetFloat("MusicVolume", out _)}; parámetro de corte = '{cutoff}'");
            return mixer;
        }

        /// <summary>Nombre real de un parámetro de un efecto nativo (p. ej. "Cutoff freq").</summary>
        private static string FindParameter(string effect, string contains)
        {
            try
            {
                var defs = T("MixerEffectDefinitions");
                var m = defs.GetMethod("GetEffectParameters", All);
                if (m == null) return null;
                foreach (var p in (Array)m.Invoke(null, new object[] { effect }))
                {
                    var name = p.GetType().GetField("name", All)?.GetValue(p) as string;
                    if (name != null && name.IndexOf(contains, StringComparison.OrdinalIgnoreCase) >= 0) return name;
                }
            }
            catch (Exception e) { Debug.LogWarning($"[Mixer] No se pudo leer los parámetros de {effect}: {e.Message}"); }
            return null;
        }
    }
}
