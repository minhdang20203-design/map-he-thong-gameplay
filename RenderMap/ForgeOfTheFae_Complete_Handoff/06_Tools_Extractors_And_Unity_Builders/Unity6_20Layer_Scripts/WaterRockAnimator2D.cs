using UnityEngine;

namespace RenderMap.Presentation
{
    /// <summary>
    /// Synchronized 4-frame sprite animator for 01A water boulders (wildernessRockWater*a..d)
    /// matching the 4.5 fps SyncAnimation rhythm of wildernessTilesCliffsWater.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class WaterRockAnimator2D : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float fps = 4.5f;

        private SpriteRenderer _sr;
        private int _lastFrame = -1;

        public void Configure(Sprite[] animFrames, float speedFps = 4.5f)
        {
            frames = animFrames;
            fps = speedFps;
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
            if (_sr == null || frames == null || frames.Length < 2) return;
            int idx = Mathf.FloorToInt(Time.time * fps) % frames.Length;
            if (idx != _lastFrame)
            {
                _lastFrame = idx;
                _sr.sprite = frames[idx];
            }
        }
    }
}
