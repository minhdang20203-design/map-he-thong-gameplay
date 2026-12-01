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
        [SerializeField] private float cameraLookaheadTiles = 16f;
        [SerializeField] private float reevalMoveThresholdTiles = 2f;
        [SerializeField] private bool showAllChunksInEditMode = true;
        [SerializeField] private ChunkEntry[] chunks = Array.Empty<ChunkEntry>();

        private int _lastFocusCx = int.MinValue;
        private int _lastFocusCy = int.MinValue;
        private Vector2 _lastEvalPos = new Vector2(float.NaN, float.NaN);
        private float _lastCamOrtho = -1f;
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
            _lastEvalPos = new Vector2(float.NaN, float.NaN);
            _lastCamOrtho = -1f;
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
            Camera mainCam = Camera.main;
            Vector3 focusPos = Vector3.zero;
            if (focusTarget != null)
                focusPos = focusTarget.position;
            else if (mainCam != null)
                focusPos = mainCam.transform.position;

            Vector3 camPos = mainCam != null ? mainCam.transform.position : focusPos;
            float camOrtho = (mainCam != null && mainCam.orthographic) ? mainCam.orthographicSize : 8f;

            int fcx = Mathf.Clamp(Mathf.FloorToInt(focusPos.x / chunkSize), 0, chunksX - 1);
            int fcy = Mathf.Clamp(Mathf.FloorToInt(focusPos.y / chunkSize), 0, chunksY - 1);

            // Re-evaluate whenever chunk index changes, camera zoom changes, OR player/camera moves >= 2 tiles
            // (Fixes BUG_01 where staying in the same chunk near a border skipped nearCamera pre-loading!)
            Vector2 evalPos = new Vector2(camPos.x, camPos.y);
            float moveSq = float.IsNaN(_lastEvalPos.x) ? float.MaxValue : (evalPos - _lastEvalPos).sqrMagnitude;
            float threshSq = reevalMoveThresholdTiles * reevalMoveThresholdTiles;
            bool sameChunk = (fcx == _lastFocusCx && fcy == _lastFocusCy);
            bool sameOrtho = Mathf.Abs(camOrtho - _lastCamOrtho) < 0.25f;

            if (!force && sameChunk && sameOrtho && moveSq < threshSq)
                return;

            _lastFocusCx = fcx;
            _lastFocusCy = fcy;
            _lastEvalPos = evalPos;
            _lastCamOrtho = camOrtho;

            float camHalfH = camOrtho + cameraLookaheadTiles;
            float camHalfW = camOrtho * (mainCam != null ? Mathf.Max(1.0f, mainCam.aspect) : 1.78f) + cameraLookaheadTiles;

            int active = 0;
            for (int i = 0; i < chunks.Length; i++)
            {
                var entry = chunks[i];
                if (entry.root == null) continue;

                float minX = entry.cx * chunkSize;
                float maxX = minX + chunkSize;
                float minY = entry.cy * chunkSize;
                float maxY = minY + chunkSize;

                // Always keep full 3x3 chunk neighborhood around player preloaded (64+ tiles lookahead in every direction!)
                // PLUS any chunk touching the expanded camera AABB (covers camera pans & wide zoom-outs with zero pop-in!)
                bool withinRadius = Mathf.Abs(entry.cx - fcx) <= activeRadius && Mathf.Abs(entry.cy - fcy) <= activeRadius;
                bool nearCamera = (camPos.x + camHalfW >= minX) && (camPos.x - camHalfW <= maxX)
                               && (camPos.y + camHalfH >= minY) && (camPos.y - camHalfH <= maxY);
                bool shouldBeActive = withinRadius || nearCamera;

                if (entry.root.activeSelf != shouldBeActive)
                    entry.root.SetActive(shouldBeActive);
                if (shouldBeActive) active++;
            }

            ActiveChunkCount = active;
        }
    }
}
