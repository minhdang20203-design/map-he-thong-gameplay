using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

namespace RenderMap.Gameplay
{
    /// <summary>
    /// 8-directional top-down pixel-art controller for Chi Tham (32x64 @ PPU 32)
    /// using Unity 6 Input System + Rigidbody2D.linearVelocity + live Stardew-style farming demo.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerController2D : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 4.6f;
        [SerializeField] private float animFps = 8.0f;

        [Header("8-Dir Walk Sheet (32 sprites: 8 rows x 4 cols)")]
        [Tooltip("Order: Row0=S, Row1=SW, Row2=W, Row3=NW, Row4=N, Row5=NE, Row6=E, Row7=SE")]
        [SerializeField] private Sprite[] walkSprites;
        [SerializeField] private SpriteRenderer bodyRenderer;

        [Header("Interactive Farm Demo (Press E / Space on H2 Farm Yard)")]
        [SerializeField] private Tilemap tilledSoilTilemap;
        [SerializeField] private TileBase drySoilTile;
        [SerializeField] private TileBase wetSoilTile;
        [SerializeField] private Vector2Int farmMinCell = new Vector2Int(13, 15);
        [SerializeField] private Vector2Int farmMaxCell = new Vector2Int(21, 19);

        private Rigidbody2D _rb;
        private Vector2 _moveInput;
        private Vector2 _facingDir = Vector2.down;
        private int _dirIndex; // 0=S, 1=SW, 2=W, 3=NW, 4=N, 5=NE, 6=E, 7=SE
        private float _animTimer;
        private int _frameIndex;
        private readonly Dictionary<Vector3Int, int> _soilState = new Dictionary<Vector3Int, int>();

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            if (bodyRenderer == null)
                bodyRenderer = GetComponent<SpriteRenderer>();

            Time.fixedDeltaTime = 1f / 60f;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            float x = 0f, y = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;

            _moveInput = new Vector2(x, y);
            if (_moveInput.sqrMagnitude > 1f)
                _moveInput.Normalize();

            if (_moveInput.sqrMagnitude > 0.01f)
            {
                _facingDir = _moveInput.normalized;
                _dirIndex = DirectionToRowIndex(_facingDir);
                _animTimer += Time.deltaTime * animFps;
                _frameIndex = Mathf.FloorToInt(_animTimer) % 4;
            }
            else
            {
                _animTimer = 0f;
                _frameIndex = 0;
            }

            UpdateSpriteFrame();

            if (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
            {
                TryInteractFarmSoil();
            }
        }

        private void FixedUpdate()
        {
            _rb.linearVelocity = _moveInput * moveSpeed;
        }

        private void UpdateSpriteFrame()
        {
            if (bodyRenderer == null || walkSprites == null || walkSprites.Length < 32)
                return;

            int idx = _dirIndex * 4 + _frameIndex;
            if (idx >= 0 && idx < walkSprites.Length && walkSprites[idx] != null)
            {
                bodyRenderer.sprite = walkSprites[idx];
            }
        }

        private static int DirectionToRowIndex(Vector2 dir)
        {
            // Angle in degrees where South (0,-1) = 0 deg, going clockwise:
            // S=0, SW=1, W=2, NW=3, N=4, NE=5, E=6, SE=7
            float angle = Mathf.Atan2(-dir.x, -dir.y) * Mathf.Rad2Deg;
            if (angle < 0f) angle += 360f;
            int sector = Mathf.RoundToInt(angle / 45f) % 8;
            return sector;
        }

        private void TryInteractFarmSoil()
        {
            if (tilledSoilTilemap == null || drySoilTile == null || wetSoilTile == null)
                return;

            Vector3 targetWorld = transform.position + (Vector3)(_facingDir * 0.75f);
            Vector3Int cell = tilledSoilTilemap.WorldToCell(targetWorld);
            if (cell.x < farmMinCell.x || cell.x > farmMaxCell.x || cell.y < farmMinCell.y || cell.y > farmMaxCell.y)
                return;

            var existing = tilledSoilTilemap.GetTile(cell);
            int curState = 0;
            if (existing == drySoilTile) curState = 1;
            else if (existing == wetSoilTile) curState = 2;
            else if (_soilState.TryGetValue(cell, out var s)) curState = s;

            int nextState = (curState + 1) % 3;
            _soilState[cell] = nextState;

            if (nextState == 1)
                tilledSoilTilemap.SetTile(cell, drySoilTile);
            else if (nextState == 2)
                tilledSoilTilemap.SetTile(cell, wetSoilTile);
            else
                tilledSoilTilemap.SetTile(cell, null);
        }

        public void SetupReferences(SpriteRenderer renderer, Sprite[] sprites, Tilemap soilMap, TileBase dryTile, TileBase wetTile)
        {
            bodyRenderer = renderer;
            walkSprites = sprites;
            tilledSoilTilemap = soilMap;
            drySoilTile = dryTile;
            wetSoilTile = wetTile;
            UpdateSpriteFrame();
        }
    }
}
