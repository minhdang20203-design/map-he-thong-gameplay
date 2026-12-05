using UnityEngine;

namespace Foothill.Overworld
{
    [ExecuteAlways]
    public sealed class MeadowRiver : MonoBehaviour
    {
        public const float ReviewCycleSeconds = 4f;

        [SerializeField, Range(.2f, 1.8f)] private float currentSpeed = 1f;
        [SerializeField, Range(0f, 1.5f)] private float rippleStrength = 1f;
        [SerializeField, Range(0f, 1.5f)] private float sunGlints = 1f;

        private static readonly int RiverMotion = Shader.PropertyToID("_MeadowRiverMotion");

        private void OnEnable() => SetPreviewTime(Application.IsPlaying(gameObject) ? Time.time : 0f);

        private void LateUpdate()
        {
            if (Application.IsPlaying(gameObject))
                SetPreviewTime(Time.time);
        }

        public void SetPreviewTime(float seconds)
        {
            float cycle = Mathf.Repeat(seconds * currentSpeed, ReviewCycleSeconds) / ReviewCycleSeconds;
            Shader.SetGlobalVector(RiverMotion, new Vector4(cycle, rippleStrength, sunGlints, 0f));
        }
    }
}
