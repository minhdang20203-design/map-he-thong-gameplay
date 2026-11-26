using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RenderMap.Presentation
{
    /// <summary>
    /// Pixel-snapped LateUpdate camera follow clamped to the 40x30 vertical slice map.
    /// Follows Unity's 2d-pixel-perfect skill best practices (LateUpdate + RoundToPixel).
    /// </summary>
    public sealed class PixelCameraFollow2D : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float smoothSpeed = 8.0f;
        [SerializeField] private Rect worldBounds = new Rect(0f, 0f, 40f, 30f);

        private Camera _cam;
        private PixelPerfectCamera _ppCam;
        private Vector3 _smoothPos;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _ppCam = GetComponent<PixelPerfectCamera>();
            _smoothPos = transform.position;
        }

        private void LateUpdate()
        {
            if (target == null || _cam == null) return;

            Vector3 desired = new Vector3(target.position.x, target.position.y + 0.5f, transform.position.z);
            _smoothPos = Vector3.Lerp(_smoothPos, desired, 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime));

            float halfH = _cam.orthographicSize;
            float halfW = halfH * _cam.aspect;
            float minX = worldBounds.xMin + halfW;
            float maxX = worldBounds.xMax - halfW;
            float minY = worldBounds.yMin + halfH;
            float maxY = worldBounds.yMax - halfH;

            Vector3 clamped = _smoothPos;
            clamped.x = (minX < maxX) ? Mathf.Clamp(clamped.x, minX, maxX) : worldBounds.center.x;
            clamped.y = (minY < maxY) ? Mathf.Clamp(clamped.y, minY, maxY) : worldBounds.center.y;
            clamped.z = transform.position.z;

            transform.position = _ppCam != null ? _ppCam.RoundToPixel(clamped) : clamped;
        }

        public void Configure(Transform followTarget, Rect bounds)
        {
            target = followTarget;
            worldBounds = bounds;
            if (followTarget != null)
            {
                _smoothPos = new Vector3(followTarget.position.x, followTarget.position.y + 0.5f, transform.position.z);
            }
        }
    }
}
