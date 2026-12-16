// ============================================================================
// RF6 - Velocidad del mundo según el nivel de inglés (dificultad dinámica).
// La fija el LearningDirector con el valor "speed" del nivel actual y la leen
// los objetos que se mueven solos: palabras flotantes y plataformas móviles.
//   0.85 = más lento (A1 · Inicial)   1 = normal   1.3 = más rápido (A2 · Avanzado)
// ============================================================================
using UnityEngine;

namespace WordRunner.Core
{
    public static class WorldSpeed
    {
        public static float Multiplier { get; set; } = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Multiplier = 1f;
    }
}
