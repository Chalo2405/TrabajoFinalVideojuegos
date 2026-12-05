// ============================================================================
// RF8 - Reserva de efectos de partículas.
// Uso:  ParticlePool.Play(prefab, posición, color);
// Cada prefab tiene su propia reserva. Cuando el sistema termina, Unity llama a
// OnParticleSystemStopped (Stop Action = Callback) y el efecto vuelve solo a la
// reserva, en lugar de destruirse.
// ============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace WordRunner.Core
{
    public static class ParticlePool
    {
        private const int Prewarm = 4;
        private static readonly Dictionary<ParticleSystem, ComponentPool<ParticleSystem>> Pools = new();

        /// <summary>Reproduce un efecto reutilizando instancias. Devuelve el sistema usado.</summary>
        public static ParticleSystem Play(ParticleSystem prefab, Vector3 position, Color? color = null)
        {
            if (prefab == null) return null;
            if (!Pools.TryGetValue(prefab, out var pool))
            {
                pool = new ComponentPool<ParticleSystem>(prefab, Prewarm, persistent: true);
                Pools[prefab] = pool;
            }

            var ps = pool.Get(position);
            var main = ps.main;
            main.stopAction = ParticleSystemStopAction.Callback; // avisar al terminar, no destruir
            if (color.HasValue) main.startColor = color.Value;

            var returner = ps.GetComponent<ReturnToParticlePool>();
            if (returner == null) returner = ps.gameObject.AddComponent<ReturnToParticlePool>();
            returner.Bind(pool, ps);

            ps.Clear(true);
            ps.Play(true);
            return ps;
        }

        /// <summary>Estadística para depurar/exponer: instancias creadas de un prefab.</summary>
        public static int CreatedCount(ParticleSystem prefab) =>
            prefab != null && Pools.TryGetValue(prefab, out var p) ? p.CountAll : 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Pools.Clear();
    }

    /// <summary>Devuelve el sistema de partículas a su reserva cuando termina.</summary>
    public class ReturnToParticlePool : MonoBehaviour
    {
        private ComponentPool<ParticleSystem> _pool;
        private ParticleSystem _ps;

        public void Bind(ComponentPool<ParticleSystem> pool, ParticleSystem ps) { _pool = pool; _ps = ps; }

        // Unity lo llama cuando el sistema termina y su Stop Action es Callback.
        private void OnParticleSystemStopped() => _pool?.Release(_ps);
    }
}
