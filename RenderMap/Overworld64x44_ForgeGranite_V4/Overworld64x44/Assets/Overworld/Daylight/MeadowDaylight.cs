using UnityEngine;

namespace Foothill.Overworld
{
    [ExecuteAlways]
    public sealed class MeadowDaylight : MonoBehaviour
    {
        [SerializeField, Range(0f, 24f)] private float hour = 8f;
        [SerializeField, Min(1f)] private float secondsPerDay = 150f;

        private static readonly int Ambient = Shader.PropertyToID("_FoothillAmbient");
        private static readonly int Sun = Shader.PropertyToID("_FoothillSun");
        private static readonly int Clock = Shader.PropertyToID("_FoothillLightClock");

        private static readonly Gradient AmbientColors = MakeGradient(new[]
        {
            Key(0, .52f, .67f, .86f), Key(4.6f, .52f, .67f, .86f),
            Key(8f, .82f, .89f, .80f), Key(12f, .99f, 1.02f, .95f),
            Key(16f, .90f, .94f, .88f), Key(18f, .78f, .82f, .85f),
            Key(21f, .52f, .67f, .86f), Key(24f, .52f, .67f, .86f)
        });
        private static readonly Gradient SunColors = MakeGradient(new[]
        {
            Key(0, .64f, .80f, 1f), Key(5f, 1f, .59f, .34f),
            Key(8f, 1f, .83f, .42f), Key(12f, 1f, .97f, .73f),
            Key(16f, 1f, .84f, .45f), Key(18f, 1f, .59f, .28f),
            Key(21f, .64f, .80f, 1f), Key(24f, .64f, .80f, 1f)
        });

        private static readonly AnimationCurve SunStrength = new AnimationCurve(
            new Keyframe(4.8f, 0f), new Keyframe(8f, 1.04f),
            new Keyframe(12f, 0.61f), new Keyframe(17f, 0.93f),
            new Keyframe(19.7f, 0f));

        public float Hour => hour;
        public bool IsRunning { get; private set; } = true;

        private void OnEnable() => ApplyLighting();

        private void Update()
        {
            if (Application.IsPlaying(gameObject))
            {
                ReadPreviewKeys();
                if (IsRunning)
                    hour = Mathf.Repeat(hour + Time.deltaTime * 24f / Mathf.Max(1f, secondsPerDay), 24f);
            }
            ApplyLighting();
        }

        private void ReadPreviewKeys()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) SetHour(8f);
            if (Input.GetKeyDown(KeyCode.Alpha2)) SetHour(12f);
            if (Input.GetKeyDown(KeyCode.Alpha3)) SetHour(17.75f);
            if (Input.GetKeyDown(KeyCode.Alpha4)) SetHour(21f);
            if (Input.GetKeyDown(KeyCode.Alpha0)) Resume();
        }

        public void SetHour(float value)
        {
            hour = Mathf.Repeat(value, 24f);
            IsRunning = false;
            ApplyLighting();
        }

        public void Resume() => IsRunning = true;

        private void ApplyLighting()
        {
            float phase = hour / 24f;
            Color ambient = AmbientColors.Evaluate(phase);
            Color sun = SunColors.Evaluate(phase);
            float strength = Mathf.Max(0f, SunStrength.Evaluate(hour));
            float direction = Mathf.InverseLerp(5f, 20f, hour);
            float windTime = Application.IsPlaying(gameObject) ? Time.time : 0f;
            Shader.SetGlobalVector(Ambient, new Vector4(ambient.r, ambient.g, ambient.b, 1f));
            Shader.SetGlobalVector(Sun, new Vector4(sun.r, sun.g, sun.b, strength));
            Shader.SetGlobalVector(Clock, new Vector4(direction, windTime, 0f, 0f));
        }

        private static GradientColorKey Key(float hour, float r, float g, float b)
            => new GradientColorKey(new Color(r, g, b), hour / 24f);

        private static Gradient MakeGradient(GradientColorKey[] keys)
        {
            var gradient = new Gradient();
            gradient.SetKeys(keys, new[] { new GradientAlphaKey(1f, 0f) });
            return gradient;
        }
    }
}
