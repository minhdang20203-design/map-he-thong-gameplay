using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

namespace RenderMap.Gameplay
{
    /// <summary>
    /// Full-world Stardew-Valley-style hoeing & watering controller for the 448 x 320 overworld.
    /// Allows players to till ANY walkable grass/dirt cell on H1/H2/H3/H4 into seamlessly connected
    /// Dry or Wet tilled soil (zero gaps between adjacent farm cells!).
    /// Controls:
    ///   - E or Left-Click (within reach): Hoe grass/dirt -> Dry Soil, or Dry -> Wet Soil
    ///   - Q or Right-Click: Water Dry Soil -> Wet Soil
    ///   - R: Untill soil back to grass/dirt
    /// </summary>
    public sealed class ChunkedFarmSoilInteractor : MonoBehaviour
    {
        [Header("Seamless World Farm Soil Layer")]
        [SerializeField] private Tilemap worldFarmSoilTilemap;
        [SerializeField] private FarmSoilRuleTile drySoilTile;
        [SerializeField] private FarmSoilRuleTile wetSoilTile;

        [Header("Tillability Lookup (WorldData_448x320_MasterMask)")]
        [SerializeField] private Texture2D worldMasterMask;
        [SerializeField] private float reachDistance = 2.6f;

        private Vector2 _lastFacing = Vector2.down;

        public void Configure(Tilemap farmSoilMap, FarmSoilRuleTile dry, FarmSoilRuleTile wet, Texture2D mask)
        {
            worldFarmSoilTilemap = farmSoilMap;
            drySoilTile = dry;
            wetSoilTile = wet;
            worldMasterMask = mask;
        }

        private void Update()
        {
            if (worldFarmSoilTilemap == null || drySoilTile == null || wetSoilTile == null)
                return;

            var kb = Keyboard.current;
            if (kb != null)
            {
                float x = 0f, y = 0f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;
                if (x * x + y * y > 0.01f)
                    _lastFacing = new Vector2(x, y).normalized;

                if (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
                {
                    Vector3Int cell = GetFacingCell();
                    TillOrWaterCell(cell, waterOnly: false);
                }
                else if (kb.qKey.wasPressedThisFrame)
                {
                    Vector3Int cell = GetFacingCell();
                    TillOrWaterCell(cell, waterOnly: true);
                }
                else if (kb.rKey.wasPressedThisFrame)
                {
                    Vector3Int cell = GetFacingCell();
                    worldFarmSoilTilemap.SetTile(cell, null);
                }
            }

            var mouse = Mouse.current;
            if (mouse != null && Camera.main != null)
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    if (TryGetMouseCell(mouse.position.ReadValue(), out Vector3Int cell))
                        TillOrWaterCell(cell, waterOnly: false);
                }
                else if (mouse.rightButton.wasPressedThisFrame)
                {
                    if (TryGetMouseCell(mouse.position.ReadValue(), out Vector3Int cell))
                        TillOrWaterCell(cell, waterOnly: true);
                }
            }
        }

        private Vector3Int GetFacingCell()
        {
            Vector3 target = transform.position + (Vector3)(_lastFacing * 0.85f);
            return worldFarmSoilTilemap.WorldToCell(target);
        }

        private bool TryGetMouseCell(Vector2 screenPos, out Vector3Int cell)
        {
            Vector3 world = Camera.main.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -Camera.main.transform.position.z));
            world.z = 0f;
            cell = worldFarmSoilTilemap.WorldToCell(world);
            Vector3 center = worldFarmSoilTilemap.GetCellCenterWorld(cell);
            return Vector2.Distance(transform.position, center) <= reachDistance;
        }

        public bool CanTillCell(Vector3Int cell)
        {
            if (worldMasterMask == null) return true;
            if (cell.x < 0 || cell.x >= worldMasterMask.width || cell.y < 0 || cell.y >= worldMasterMask.height)
                return false;

            Color32 c = worldMasterMask.GetPixel(cell.x, cell.y);
            int elev = Mathf.RoundToInt(c.r / 50f);
            int surf = Mathf.RoundToInt(c.g / 16f);

            // Must be land (H1..H4) and grassy/dirt/flower/farm soil (NOT water, cobble, rock summit, bridge, stairs, waterfall)
            if (elev <= 0) return false;
            if (surf == 7 || surf == 8 || surf >= 10) return false;

            // Block cliff faces / cliff edges: check if elevation drops within 1 tile N or 3 tiles S
            if (cell.y + 1 < worldMasterMask.height)
            {
                int eN = Mathf.RoundToInt(((Color32)worldMasterMask.GetPixel(cell.x, cell.y + 1)).r / 50f);
                if (eN > elev) return false;
            }
            if (cell.y - 1 >= 0)
            {
                int eS = Mathf.RoundToInt(((Color32)worldMasterMask.GetPixel(cell.x, cell.y - 1)).r / 50f);
                if (eS < elev) return false;
            }
            // Also make sure there is no active cliff/water Physics2D collider blocking this tile center
            Vector3 center = worldFarmSoilTilemap.GetCellCenterWorld(cell);
            var hit = Physics2D.OverlapPoint(center);
            if (hit != null && !hit.isTrigger && hit.gameObject != gameObject)
                return false;

            return true;
        }

        private void TillOrWaterCell(Vector3Int cell, bool waterOnly)
        {
            var existing = worldFarmSoilTilemap.GetTile(cell);
            if (waterOnly)
            {
                if (existing == drySoilTile)
                    worldFarmSoilTilemap.SetTile(cell, wetSoilTile);
                return;
            }

            if (existing == null)
            {
                if (CanTillCell(cell))
                    worldFarmSoilTilemap.SetTile(cell, drySoilTile);
            }
            else if (existing == drySoilTile)
            {
                worldFarmSoilTilemap.SetTile(cell, wetSoilTile);
            }
            else if (existing == wetSoilTile)
            {
                worldFarmSoilTilemap.SetTile(cell, drySoilTile);
            }
        }
    }
}
