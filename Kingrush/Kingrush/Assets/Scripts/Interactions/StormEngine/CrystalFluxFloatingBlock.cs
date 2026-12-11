using UnityEngine;

namespace GlowKeeper
{
    [DisallowMultipleComponent]
    [AddComponentMenu("GlowKeeper/Puzzles/Crystal Flux Floating Block")]
    public sealed class CrystalFluxFloatingBlock : MonoBehaviour
    {
        [Tooltip("Maximum distance above and below the resting position, in parent-space units.")]
        [Min(0f)] public float amplitude = 0.045f;

        [Tooltip("Complete up-and-down cycles per second.")]
        [Min(0f)] public float frequency = 0.25f;

        [Tooltip("Offsets this block's motion so the blocks can float independently.")]
        [Range(0f, 360f)] public float phaseDegrees;

        private Vector3 restPosition;
        private float startTime;

        private void OnEnable()
        {
            restPosition = transform.localPosition;
            startTime = Time.time;
        }

        private void LateUpdate()
        {
            float phase = (Time.time - startTime) * frequency * Mathf.PI * 2f
                + phaseDegrees * Mathf.Deg2Rad;
            transform.localPosition = restPosition + Vector3.up * (Mathf.Sin(phase) * amplitude);
        }

        private void OnDisable()
        {
            transform.localPosition = restPosition;
        }
    }
}
