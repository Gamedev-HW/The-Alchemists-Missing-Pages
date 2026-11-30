using UnityEngine;

namespace PotionLab
{
    /// <summary>Shakes the camera for a moment whenever its event is raised (the cauldron exploding). Sits on the camera.</summary>
    public class CameraShake : MonoBehaviour
    {
        [SerializeField] GameEvent shakeWhen;
        [SerializeField] float seconds = 0.5f;
        [Tooltip("How far the camera moves at the start of the shake, in units. It calms down to nothing.")]
        [SerializeField] float strength = 0.22f;
        [SerializeField] float frequency = 28f;

        Vector3 rest;
        float startedAt;
        bool shaking;

        void Awake()
        {
            rest = transform.localPosition;
        }

        void OnEnable()
        {
            if (shakeWhen != null) shakeWhen.Raised += Shake;
        }

        void OnDisable()
        {
            if (shakeWhen != null) shakeWhen.Raised -= Shake;
            StopShaking();
        }

        public void Shake()
        {
            if (!shaking) rest = transform.localPosition;
            startedAt = Time.time;
            shaking = true;
        }

        void LateUpdate()
        {
            if (!shaking) return;
            float progress = seconds > 0f ? (Time.time - startedAt) / seconds : 1f;
            if (progress >= 1f)
            {
                StopShaking();
                return;
            }
            float t = Time.time * frequency;
            var offset = new Vector2(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f);
            transform.localPosition = rest + (Vector3)(offset * (2f * strength * (1f - progress)));
        }

        void StopShaking()
        {
            if (shaking) transform.localPosition = rest;
            shaking = false;
        }
    }
}
