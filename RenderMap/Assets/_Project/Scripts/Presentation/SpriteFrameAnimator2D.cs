using UnityEngine;

namespace RenderMap.Presentation
{
    /// <summary>
    /// Lightweight zero-GC frame-synced sprite animator for 4-frame animated WaterRocks,
    /// synchronized with Unity's AnimatedTile water speed (4.5 FPS).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SpriteFrameAnimator2D : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float fps = 4.5f;

        private SpriteRenderer _sr;
        private int _lastFrame = -1;

        public void Configure(Sprite[] animFrames, float framesPerSecond = 4.5f)
        {
            frames = animFrames;
            fps = framesPerSecond;
            _sr = GetComponent<SpriteRenderer>();
            if (_sr != null && frames != null && frames.Length > 0)
                _sr.sprite = frames[0];
        }

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            if (frames == null || frames.Length == 0 || _sr == null) return;
            int idx = Mathf.FloorToInt(Time.time * fps) % frames.Length;
            if (idx != _lastFrame)
            {
                _lastFrame = idx;
                _sr.sprite = frames[idx];
            }
        }
    }
}
