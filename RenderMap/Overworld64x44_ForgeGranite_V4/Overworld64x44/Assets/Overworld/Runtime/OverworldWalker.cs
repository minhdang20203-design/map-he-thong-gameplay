using UnityEngine;

namespace Foothill.Overworld
{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(SpriteRenderer))]
    public sealed class OverworldWalker : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float speed = 3.4f;

        private Rigidbody2D body;
        private SpriteRenderer artwork;
        private Vector2 desiredMove;
        private int direction;
        private float animationTime;

        public bool KeyboardEnabled { get; set; } = true;
        public Vector2 Feet => body.position;

        public void Configure(Sprite[] walkFrames) => frames = walkFrames;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            artwork = GetComponent<SpriteRenderer>();
        }

        public void SetMove(Vector2 input) => desiredMove = Vector2.ClampMagnitude(input, 1f);

        private void Update()
        {
            if (KeyboardEnabled)
            {
                SetMove(new Vector2(
                    Press(KeyCode.D, KeyCode.RightArrow) - Press(KeyCode.A, KeyCode.LeftArrow),
                    Press(KeyCode.W, KeyCode.UpArrow) - Press(KeyCode.S, KeyCode.DownArrow)));
            }
            if (desiredMove.sqrMagnitude > 0f)
            {
                float degrees = Mathf.Atan2(-desiredMove.x, -desiredMove.y) * Mathf.Rad2Deg;
                int octant = Mathf.RoundToInt(degrees / 45f);
                direction = (octant + 8) % 8;
                animationTime += Time.deltaTime;
            }
            else
            {
                animationTime = 0f;
            }
            int frame = Mathf.FloorToInt(animationTime * 9f) % 4;
            artwork.sprite = frames[direction * 4 + frame];
        }

        private void FixedUpdate() => body.MovePosition(body.position + desiredMove * (speed * Time.fixedDeltaTime));

        private static int Press(KeyCode key, KeyCode arrow) =>
            Input.GetKey(key) || Input.GetKey(arrow) ? 1 : 0;
    }
}

