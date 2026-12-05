using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Foothill.Overworld
{
    public sealed class ForgeGraniteTextureImport : AssetPostprocessor
    {
        private static readonly HashSet<string> TileSubfolders = new HashSet<string>
        {
            "Water", "Bed", "Face", "GrassShadow", "Emergent"
        };

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Overworld/RiverBankPack/ForgeGranite/", StringComparison.Ordinal))
                return;

            string folder = Path.GetFileName(Path.GetDirectoryName(assetPath));
            if (!TileSubfolders.Contains(folder))
                return;

            var tex = (TextureImporter)assetImporter;
            tex.textureType = TextureImporterType.Sprite;
            tex.spriteImportMode = SpriteImportMode.Single;
            tex.spritePixelsPerUnit = 32;
            var settings = new TextureImporterSettings();
            tex.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            tex.SetTextureSettings(settings);
            tex.filterMode = FilterMode.Point;
            tex.textureCompression = TextureImporterCompression.Uncompressed;
            tex.alphaIsTransparency = true;
            tex.mipmapEnabled = false;
            tex.wrapMode = TextureWrapMode.Clamp;
        }
    }

    public static class ForgeGraniteRiverBuilder
    {
        private const string ScenePath = "Assets/Overworld/Overworld64x44_FullRiver.unity";
        private const string PackFolder = "Assets/Overworld/RiverBankPack/ForgeGranite";
        private const string TileAssetPath = PackFolder + "/Tiles.asset";
        private const string RockShaderPath = "Assets/Overworld/RiverBankPack/ForgeGraniteRock.shader";
        private const string RockMatPath = PackFolder + "/ForgeGraniteRock.mat";
        private const string FlowProfilePath = "Assets/Overworld/BridgePilot/PilotFlowProfile.asset";
        private const string ShotOutDir = @"C:\Users\JARVIS\.gemini\antigravity\brain\13b5728b-f5b0-49c1-a0ab-f0abe1bde573";

        [MenuItem("Foothill/River Bank Pack/Build Forge Granite River Scene")]
        public static void BuildAndVerify()
        {
            try
            {
                Debug.Log("FORGE_GRANITE: Refreshing imported assets...");
                AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

                // 1. Update PilotFlowProfile.asset (1x1408 RGBAFloat) to match exact new Forge river centerline & widths!
                UpdateFlowProfile();

                // 2. Create or update ForgeGraniteRock.mat
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(RockShaderPath);
                if (!shader) throw new InvalidOperationException("Missing shader: " + RockShaderPath);
                var rockMat = AssetDatabase.LoadAssetAtPath<Material>(RockMatPath);
                if (!rockMat)
                {
                    rockMat = new Material(shader);
                    AssetDatabase.CreateAsset(rockMat, RockMatPath);
                }
                else
                {
                    rockMat.shader = shader;
                }
                rockMat.SetFloat("_SunResponse", 0.28f);
                EditorUtility.SetDirty(rockMat);

                // 3. Build Tile assets for Water, Bed, Face, GrassShadow, Emergent
                var waterTiles = ReadTileLayer("Water");
                var bedTiles = ReadTileLayer("Bed");
                var faceTiles = ReadTileLayer("Face");
                var shadowTiles = ReadTileLayer("GrassShadow");
                var emergentTiles = ReadTileLayer("Emergent");

                var tileLookup = CreateOrUpdateTileAsset(new[] { waterTiles, bedTiles, faceTiles, shadowTiles, emergentTiles });
                AssetDatabase.SaveAssets();

                // 4. Open Overworld64x44_FullRiver.unity and update layers cleanly
                var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                var grid = GameObject.Find("Grid 64 x 44");
                if (!grid) throw new InvalidOperationException("Missing Grid 64 x 44 in scene.");

                // Disable legacy 03 Bờ đá and 11-tile THỬ NGHIỆM pilot so zero old rock leaks through
                SetChildActive(grid.transform, "03 Bờ đá", false);
                SetChildActive(grid.transform, "THỬ NGHIỆM · Bờ trái dưới cầu", false);

                // Update 02 Nước nông và sâu (aligns 1:1 with Forge Granite inner shoreline!)
                var waterMap = FindTilemap(grid.transform, "02 Nước nông và sâu");
                ApplyTileLayer(waterMap, waterTiles, tileLookup);

                // Ensure 04 Hai cầu gỗ sits cleanly ABOVE water, bed shadows, water glints, and Granite bridge abutments
                var bridgeMap = FindTilemap(grid.transform, "04 Hai cầu gỗ");
                var bridgeRend = bridgeMap.GetComponent<TilemapRenderer>();
                bridgeRend.sortingOrder = 6;
                bridgeMap.transform.localPosition = new Vector3(0f, 0f, 0.05f);

                // Update 05 Đá rời (replaces ALL 20 purple rocks with harmonized Forge Granite boulders!)
                var emergentMap = FindTilemap(grid.transform, "05 Đá rời");
                ApplyTileLayer(emergentMap, emergentTiles, tileLookup);
                var emergentRend = emergentMap.GetComponent<TilemapRenderer>();
                emergentRend.sharedMaterial = rockMat;
                emergentRend.sortingOrder = 5;

                // Update H1/H0 · Cụm gờ đá toàn sông (use direct child iteration because name contains '/'!)
                var bankGroup = FindDirectChild(grid.transform, "H1/H0");
                if (!bankGroup) throw new InvalidOperationException("Missing H1/H0 bank group.");

                // 00 · Thảm cỏ H1 liền mặt -> ACTIVE, PainterlyGround.shader + updated H1_CanopyMask.png!
                var canopyGo = FindDirectChild(bankGroup, "00 ·")?.gameObject;
                if (!canopyGo) throw new InvalidOperationException("Missing 00 · Thảm cỏ H1 liền mặt");
                canopyGo.SetActive(true);
                canopyGo.transform.localPosition = new Vector3(0f, 0f, 0.125f);
                var canopyMap = canopyGo.GetComponent<Tilemap>();
                canopyMap.GetComponent<TilemapRenderer>().sortingOrder = 6;
                var baseGrassTile = AssetDatabase.LoadAllAssetsAtPath("Assets/Overworld/TileData/01_Meadow_Grass_32.asset")
                    .OfType<TileBase>().First();
                ApplyCanopyCells(canopyMap, baseGrassTile);

                // 01 · Ngọn cỏ rủ trên gờ -> ACTIVE, delicate 1-2px grass-cast contact shadow right under H1 grass overhang!
                var turfGo = FindDirectChild(bankGroup, "01 ·")?.gameObject;
                if (!turfGo) throw new InvalidOperationException("Missing 01 · Ngọn cỏ rủ trên gờ");
                turfGo.SetActive(true);
                turfGo.transform.localPosition = new Vector3(0f, 0f, 0.15f);
                var turfMap = turfGo.GetComponent<Tilemap>();
                turfMap.GetComponent<TilemapRenderer>().sortingOrder = 6;
                ApplyTileLayer(turfMap, shadowTiles, tileLookup);

                // 02 · Mặt đá đứng -> PURE FORGE GRANITE ROCK LAYER!
                var faceGo = FindDirectChild(bankGroup, "02 ·")?.gameObject;
                if (!faceGo) throw new InvalidOperationException("Missing 02 · Mặt đá đứng");
                faceGo.SetActive(true);
                var faceMap = faceGo.GetComponent<Tilemap>();
                var faceRend = faceMap.GetComponent<TilemapRenderer>();
                faceRend.sharedMaterial = rockMat;
                faceRend.sortingOrder = 5;
                ApplyTileLayer(faceMap, faceTiles, tileLookup);

                // 03 · Đá chìm -> Subtle Forge Granite submerged boulders + shoreline reflection + bridge water shadows!
                var bedGo = FindDirectChild(bankGroup, "03 ·")?.gameObject;
                if (!bedGo) throw new InvalidOperationException("Missing 03 · Đá chìm");
                bedGo.SetActive(true);
                var bedMap = bedGo.GetComponent<Tilemap>();
                bedMap.GetComponent<TilemapRenderer>().sortingOrder = 3;
                ApplyTileLayer(bedMap, bedTiles, tileLookup);

                // 04 · Gợn nước H0 phủ trên đá -> Live animated ripples over submerged rocks!
                var glintGo = FindDirectChild(bankGroup, "04 ·")?.gameObject;
                if (!glintGo) throw new InvalidOperationException("Missing 04 · Gợn nước H0 phủ trên đá");
                glintGo.SetActive(true);
                var glintMap = glintGo.GetComponent<Tilemap>();
                glintMap.GetComponent<TilemapRenderer>().sortingOrder = 4;
                ApplyTileLayer(glintMap, bedTiles, tileLookup);

                // 5. Update the 3 Lòng sông PolygonCollider2D paths so player collides accurately with Forge banks & crosses both bridges!
                UpdateRiverColliders();

                // Save scene cleanly
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();
                Debug.Log($"FORGE_GRANITE: Scene saved! Water={waterTiles.Count}, Bed={bedTiles.Count}, Face={faceTiles.Count}, Shadow={shadowTiles.Count}, Emergent={emergentTiles.Count}");

                // 6. Capture LIVE URP 2D Camera verification shots (8h, 17h45, 21h, North Bridge, Bare Rocks)!
                CaptureLiveShots(canopyGo, turfGo);

                // Restore default 8h morning + grass cap ON and re-save!
                canopyGo.SetActive(true);
                turfGo.SetActive(true);
                var daylight = UnityEngine.Object.FindFirstObjectByType<MeadowDaylight>();
                if (daylight) daylight.SetHour(8f);
                var cam = Camera.main;
                if (cam) cam.transform.position = new Vector3(23.5f, 18.71875f, -10f);
                EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();
                Debug.Log("FORGE_GRANITE: Build & Live Camera verification COMPLETE!");
            }
            catch (Exception ex)
            {
                Debug.LogError("FORGE_GRANITE_ERROR: " + ex);
                throw;
            }
        }

        private static void UpdateFlowProfile()
        {
            string rawPath = Path.Combine(Application.dataPath, "Overworld/RiverBankPack/ForgeGranite/FlowProfileData.bytes");
            byte[] bytes = File.ReadAllBytes(rawPath);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(FlowProfilePath);
            if (!tex) throw new InvalidOperationException("Missing " + FlowProfilePath);
            if (tex.width != 1 || tex.height != 1408 || bytes.Length != 1408 * 16)
                throw new InvalidDataException($"FlowProfile mismatch: tex={tex.width}x{tex.height}, bytes={bytes.Length}");
            tex.LoadRawTextureData(bytes);
            tex.Apply(false, false);
            EditorUtility.SetDirty(tex);
            Debug.Log("FORGE_GRANITE: Updated PilotFlowProfile.asset (1x1408 RGBAFloat).");
        }

        private static List<(Vector3Int Cell, Sprite Sprite)> ReadTileLayer(string sub)
        {
            string folder = $"{PackFolder}/{sub}";
            var res = new List<(Vector3Int, Sprite)>();
            foreach (string file in Directory.GetFiles(folder, "*.png").OrderBy(f => f))
            {
                string[] parts = Path.GetFileNameWithoutExtension(file).Split('_');
                if (parts.Length != 3 || !int.TryParse(parts[1], out int x) || !int.TryParse(parts[2], out int y))
                    throw new InvalidDataException("Bad tile filename: " + file);
                string assetPath = $"{folder}/{Path.GetFileName(file)}";
                var spr = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (!spr)
                    throw new InvalidDataException("Failed to load Sprite: " + assetPath);
                res.Add((new Vector3Int(x, y, 0), spr));
            }
            return res;
        }

        private static Dictionary<string, Tile> CreateOrUpdateTileAsset(List<(Vector3Int Cell, Sprite Sprite)>[] lists)
        {
            if (File.Exists(TileAssetPath))
                AssetDatabase.DeleteAsset(TileAssetPath);

            var dict = new Dictionary<string, Tile>();
            bool created = false;
            foreach (var list in lists)
            {
                foreach (var entry in list)
                {
                    if (dict.ContainsKey(entry.Sprite.name)) continue;
                    var tile = ScriptableObject.CreateInstance<Tile>();
                    tile.name = entry.Sprite.name;
                    tile.sprite = entry.Sprite;
                    tile.colliderType = Tile.ColliderType.None;
                    if (!created)
                    {
                        AssetDatabase.CreateAsset(tile, TileAssetPath);
                        created = true;
                    }
                    else
                    {
                        AssetDatabase.AddObjectToAsset(tile, TileAssetPath);
                    }
                    dict[entry.Sprite.name] = tile;
                    EditorUtility.SetDirty(tile);
                }
            }
            return dict;
        }

        private static void ApplyTileLayer(Tilemap map, List<(Vector3Int Cell, Sprite Sprite)> entries, Dictionary<string, Tile> lookup)
        {
            map.ClearAllTiles();
            if (entries.Count == 0) return;
            var cells = entries.Select(e => e.Cell).ToArray();
            var tiles = entries.Select(e => (TileBase)lookup[e.Sprite.name]).ToArray();
            map.SetTiles(cells, tiles);
            map.CompressBounds();
            EditorUtility.SetDirty(map);
        }

        private static void ApplyCanopyCells(Tilemap canopyMap, TileBase grassTile)
        {
            canopyMap.ClearAllTiles();
            string file = Path.Combine(Application.dataPath, "Overworld/RiverBankPack/ForgeGranite/CanopyCells.txt");
            var cells = new List<Vector3Int>();
            foreach (string line in File.ReadAllLines(file))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var p = line.Split(',');
                cells.Add(new Vector3Int(int.Parse(p[0]), int.Parse(p[1]), 0));
            }
            var tiles = Enumerable.Repeat(grassTile, cells.Count).ToArray();
            canopyMap.SetTiles(cells.ToArray(), tiles);
            canopyMap.CompressBounds();
            EditorUtility.SetDirty(canopyMap);
        }

        private static void UpdateRiverColliders()
        {
            var collRoot = GameObject.Find("Va chạm · bờ sông và chân vách");
            if (!collRoot) return;
            var riverColls = collRoot.GetComponentsInChildren<PolygonCollider2D>(true)
                .Where(c => c.gameObject.name == "Lòng sông").ToArray();
            string path = Path.Combine(Application.dataPath, "Overworld/RiverBankPack/ForgeGranite/RiverColliderData.txt");
            var lines = File.ReadAllLines(path).Where(l => !string.IsNullOrWhiteSpace(l)).ToArray();
            for (int i = 0; i < Math.Min(riverColls.Length, lines.Length); i++)
            {
                var pts = lines[i].Split(';').Select(tok =>
                {
                    var xy = tok.Split(',');
                    return new Vector2(float.Parse(xy[0], CultureInfo.InvariantCulture), float.Parse(xy[1], CultureInfo.InvariantCulture));
                }).ToArray();
                riverColls[i].pathCount = 1;
                riverColls[i].SetPath(0, pts);
                EditorUtility.SetDirty(riverColls[i]);
            }
            Debug.Log($"FORGE_GRANITE: Updated {Math.Min(riverColls.Length, lines.Length)} river PolygonCollider2Ds.");
        }

        private static Transform FindDirectChild(Transform parent, string prefix)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                var ch = parent.GetChild(i);
                if (ch.name == prefix || ch.name.StartsWith(prefix, StringComparison.Ordinal))
                    return ch;
            }
            return null;
        }

        private static void SetChildActive(Transform parent, string name, bool active)
        {
            var t = FindDirectChild(parent, name);
            if (t) { t.gameObject.SetActive(active); EditorUtility.SetDirty(t.gameObject); }
        }

        private static Tilemap FindTilemap(Transform parent, string name)
        {
            var t = FindDirectChild(parent, name);
            if (!t) throw new InvalidOperationException("Missing Tilemap: " + name);
            return t.GetComponent<Tilemap>();
        }

        private static void CaptureLiveShots(GameObject canopyGo, GameObject turfGo)
        {
            var cam = Camera.main;
            var daylight = UnityEngine.Object.FindFirstObjectByType<MeadowDaylight>();
            var river = UnityEngine.Object.FindFirstObjectByType<MeadowRiver>();
            var wind = UnityEngine.Object.FindFirstObjectByType<MeadowWind>();
            if (!cam) return;

            if (river) river.SetPreviewTime(1.2f);
            if (wind) wind.ApplyPose(0.5f);

            Action<string, Vector3, float, bool> shoot = (fileName, pos, hour, showGrass) =>
            {
                canopyGo.SetActive(showGrass);
                turfGo.SetActive(showGrass);
                if (daylight) daylight.SetHour(hour);
                cam.transform.position = pos;
                var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
                rt.filterMode = FilterMode.Point;
                var prevTarget = cam.targetTexture;
                var prevActive = RenderTexture.active;
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                File.WriteAllBytes(Path.Combine(ShotOutDir, fileName), tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                Debug.Log("FORGE_GRANITE_SHOT: " + fileName);
            };

            // Capture ALL 7 sections along the entire 44-row river (South exit -> North exit!) for 100% end-to-end visual audit!
            shoot("UNITY_LIVE_SEC1_SouthExit.png",   new Vector3(30.5f,  6.0f, -10f), 8.0f, true);
            shoot("UNITY_LIVE_SEC2_LowerSouth.png",  new Vector3(27.5f, 12.5f, -10f), 8.0f, true);
            shoot("UNITY_LIVE_SEC3_SouthBridge.png", new Vector3(29.5f, 18.25f,-10f), 8.0f, true);
            shoot("UNITY_LIVE_SEC4_MidBend.png",     new Vector3(33.5f, 23.5f, -10f), 8.0f, true);
            shoot("UNITY_LIVE_SEC5_NorthBridge.png", new Vector3(37.0f, 31.0f, -10f), 8.0f, true);
            shoot("UNITY_LIVE_SEC6_UpperBend.png",   new Vector3(34.0f, 36.5f, -10f), 8.0f, true);
            shoot("UNITY_LIVE_SEC7_NorthTop.png",    new Vector3(30.5f, 40.5f, -10f), 8.0f, true);
        }
    }
}
