using System;
using UnityEngine;

namespace RenderMap.Presentation
{
    /// <summary>
    /// Streams the 7 x 5 = 35 overworld chunks (64 x 64 tiles each = 448 x 320 total)
    /// around the active camera / player so only nearby chunks render & simulate physics (60+ fps).
    /// </summary>
    [ExecuteAlways]
    public sealed class ChunkStreamingController : MonoBehaviour
    {
        [Serializable]
        public struct ChunkEntry
        {
            public int cx;
            public int cy;
            public GameObject root;
        }

        [Header("World Grid Spec (448 x 320 = 7 x 5 Chunks of 64 x 64)")]
        [SerializeField] private int chunksX = 7;
        [SerializeField] private int chunksY = 5;
        [SerializeField] private int chunkSize = 64;

        [Header("Streaming Settings")]
        [SerializeField] private Transform focusTarget;
        [SerializeField] private int activeRadius = 1;
        [SerializeField] private bool showAllChunksInEditMode = true;
        [SerializeField] private ChunkEntry[] chunks = Array.Empty<ChunkEntry>();

        private int _lastFocusCx = int.MinValue;
        private int _lastFocusCy = int.MinValue;
        private bool _lastEditShowAll;

        public int ActiveChunkCount { get; private set; }
        public int TotalChunkCount => chunks != null ? chunks.Length : 0;

        public void Configure(Transform target, int gridX, int gridY, int size, ChunkEntry[] entries)
        {
            focusTarget = target;
            chunksX = gridX;
            chunksY = gridY;
            chunkSize = size;
            chunks = entries ?? Array.Empty<ChunkEntry>();
            _lastFocusCx = int.MinValue;
            _lastFocusCy = int.MinValue;
            RefreshActiveChunks(force: true);
        }

        private void OnEnable()
        {
            RefreshActiveChunks(force: true);
        }

        private void LateUpdate()
        {
            RefreshActiveChunks(force: false);
        }

        public void RefreshActiveChunks(bool force)
        {
            if (chunks == null || chunks.Length == 0) return;

            if (!Application.isPlaying && showAllChunksInEditMode)
            {
                if (!force && _lastEditShowAll) return;
                _lastEditShowAll = true;
                int count = 0;
                for (int i = 0; i < chunks.Length; i++)
                {
                    if (chunks[i].root != null)
                    {
                        if (!chunks[i].root.activeSelf) chunks[i].root.SetActive(true);
                        count++;
                    }
                }
                ActiveChunkCount = count;
                return;
            }

            _lastEditShowAll = false;
            Vector3 pos = Vector3.zero;
            if (focusTarget != null)
            {
                pos = focusTarget.position;
            }
            else if (Camera.main != null)
            {
                pos = Camera.main.transform.position;
            }

            int fcx = Mathf.Clamp(Mathf.FloorToInt(pos.x / chunkSize), 0, chunksX - 1);
            int fcy = Mathf.Clamp(Mathf.FloorToInt(pos.y / chunkSize), 0, chunksY - 1);

            if (!force && fcx == _lastFocusCx && fcy == _lastFocusCy) return;
            _lastFocusCx = fcx;
            _lastFocusCy = fcy;

            // Keep tight camera-radius window active (typically 2-4 visible chunks, max 3x3 = 9 near corners)
            int active = 0;
            float camHalfW = 12f;
            float camHalfH = 8f;
            if (Camera.main != null && Camera.main.orthographic)
            {
                camHalfH = Camera.main.orthographicSize + 4f;
                camHalfW = camHalfH * Mathf.Max(1.0f, Camera.main.aspect) + 4f;
            }

            for (int i = 0; i < chunks.Length; i++)
            {
                var entry = chunks[i];
                if (entry.root == null) continue;

                float minX = entry.cx * chunkSize;
                float maxX = minX + chunkSize;
                float minY = entry.cy * chunkSize;
                float maxY = minY + chunkSize;

                // Activate if within expanded camera AABB OR immediate 1-chunk neighborhood when moving fast
                bool nearCamera = (pos.x + camHalfW + 8f >= minX) && (pos.x - camHalfW - 8f <= maxX)
                               && (pos.y + camHalfH + 8f >= minY) && (pos.y - camHalfH - 8f <= maxY);
                bool withinRadius = Mathf.Abs(entry.cx - fcx) <= activeRadius && Mathf.Abs(entry.cy - fcy) <= activeRadius;
                bool shouldBeActive = Application.isPlaying ? nearCamera : withinRadius;

                if (entry.root.activeSelf != shouldBeActive)
                    entry.root.SetActive(shouldBeActive);
                if (shouldBeActive) active++;
            }

            ActiveChunkCount = active;
        }
    }
}
