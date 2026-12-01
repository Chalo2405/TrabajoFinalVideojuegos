// ============================================================================
// Temblor de cámara leve ante errores (daño y oración incorrecta).
// Usa CinemachineImpulseSource; la cámara virtual necesita un
// CinemachineImpulseListener (lo añade el constructor automático).
// ============================================================================
using Unity.Cinemachine;
using UnityEngine;
using WordRunner.Core;

namespace WordRunner.Levels
{
    [RequireComponent(typeof(CinemachineImpulseSource))]
    public class CameraShaker : MonoBehaviour
    {
        [SerializeField] private float damageForce = 0.35f;
        [SerializeField] private float wrongSentenceForce = 0.2f;

        private CinemachineImpulseSource _impulse;

        private void Awake() => _impulse = GetComponent<CinemachineImpulseSource>();

        private void OnEnable()
        {
            GameEvents.PlayerDamaged += OnDamaged;
            GameEvents.SentenceAnalyzed += OnAnalyzed;
        }

        private void OnDisable()
        {
            GameEvents.PlayerDamaged -= OnDamaged;
            GameEvents.SentenceAnalyzed -= OnAnalyzed;
        }

        private void OnDamaged() => Shake(damageForce);

        private void OnAnalyzed(SentenceAnalysisResult r)
        {
            if (!r.isCorrect) Shake(wrongSentenceForce);
        }

        /// <summary>Genera un impulso aleatorio de la fuerza indicada.</summary>
        public void Shake(float force)
        {
            if (_impulse == null) return;
            Vector2 dir = Random.insideUnitCircle.normalized;
            _impulse.GenerateImpulseWithVelocity(new Vector3(dir.x, dir.y, 0f) * force);
        }
    }
}
