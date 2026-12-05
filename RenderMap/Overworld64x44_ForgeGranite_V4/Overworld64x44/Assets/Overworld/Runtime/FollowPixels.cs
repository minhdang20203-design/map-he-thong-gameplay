using UnityEngine;

namespace Foothill.Overworld
{
    [DefaultExecutionOrder(100)]
    public sealed class FollowPixels : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector2 worldSize;
        private const float Ppu = 32f;
        private const float HalfWidth = 10f;
        private const float HalfHeight = 5.625f;

        public void Configure(Transform player, Vector2 mapSize)
        {
            target = player;
            worldSize = mapSize;
            SnapToTarget();
        }

        private void LateUpdate() => SnapToTarget();

        private void SnapToTarget()
        {
            Vector3 p = target.position;
            float x = Mathf.Clamp(p.x, HalfWidth, worldSize.x - HalfWidth);
            float y = Mathf.Clamp(p.y + .5f, HalfHeight, worldSize.y - HalfHeight);
            transform.position = new Vector3(Mathf.Round(x * Ppu) / Ppu, Mathf.Round(y * Ppu) / Ppu, -10f);
        }
    }
}

