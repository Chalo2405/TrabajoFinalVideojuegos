// ============================================================================
// Los 6 mapas deben tener un plataformeo con sentido: todas las palabras, banderas
// y la puerta alcanzables desde el inicio, y siempre con forma de volver (MapValidator).
// ============================================================================
using NUnit.Framework;
using WordRunner.EditorTools;

namespace WordRunner.Tests
{
    public class MapsTests
    {
        [Test]
        public void EveryWordCheckpointAndDoor_IsReachable_AndThereIsAlwaysAWayBack()
        {
            var problems = MapValidator.ValidateAll();
            Assert.IsEmpty(problems, "Problemas de plataformeo:\n" + string.Join("\n", problems));
        }

        [Test]
        public void GroundCheck_IsNarrowerThanThePlayer_SoWallsAreNotGround()
        {
            var cfg = UnityEngine.ScriptableObject.CreateInstance<WordRunner.Player.PlayerMovementConfig>();
            Assert.Less(cfg.groundCheckSize.x, 0.62f, "La caja de suelo no puede ser más ancha que la cápsula (0.62)");
            Assert.LessOrEqual(WordRunner.Player.PlayerController.MaxGroundCheckWidth, 0.55f);
        }
    }
}
