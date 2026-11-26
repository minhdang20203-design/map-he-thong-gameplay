#pragma warning disable 0618
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RenderMap.Gameplay;
using RenderMap.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace RenderMap.Editor
{
    /// <summary>
    /// Architectural Overworld 448 x 320 (7 x 5 = 35 Chunks of 64 x 64) Scene Builder — V2 Hand-Crafted Quality!
    /// Key visual upgrades matching reference standards (PREVIEW_28, 01A Concept, & Organic 3-Shade Grass):
    ///   1. Architectural Terrace Quantization: H3 (72px) & H4 (102px) cliffs form bold uninterrupted horizontal
    ///      headlands & coves (min run >= 5 tiles, bold terrace steps >= 3-4 tiles) -> ZERO jagged 1-tile comb teeth!
    ///   2. True 45-degree Octagonal World Tree 2-Tier Island using authentic 45° cliff tiles (c=6..14, r=0..5).
    ///   3. 3-Shade Nested Organic Grass (Light -> MidTone01A -> DarkForest) using full 8-neighbor 90° + 45° + InnerCorner
    ///      curved blob autotiling + scattered micro grass tufts, tiny blossoms & pebbles!
    ///   4. Winding dirt trails & sunlit clearings framed with 90° + 45° curved grass cutouts (matching surrounding shade).
    ///   5. Picturesque 3-tile-wide stepped 3-tier NW waterfalls tightly framed by cliff cheeks + graceful curved Arch Bridges!
    ///   6. Stardew-Valley seamless 16-tile Dry + Wet FarmSoilRuleTile (zero gaps, full-world interactive hoeing/watering).
    /// </summary>
    public static class Overworld448SceneBuilder
    {
        private const int PPU = 32;
        private const int MapW = 448;
        private const int MapH = 320;
        private const int ChunkSize = 64;
        private const int ChunksX = MapW / ChunkSize; // 7
        private const int ChunksY = MapH / ChunkSize; // 5

        private const string TilesRoot = "Assets/_Project/Art/Tilesets/Overworld_01A_32px/01_Tiles";
        private const string BridgesRoot = "Assets/_Project/Art/Tilesets/Overworld_01A_32px/03_Bridges";
        private const string CharPath = "Assets/_Project/Art/Characters/chitham_8dir_walk_32x64_PPU32.png";
        private const string MaskPath = "Assets/_Project/Data/Overworld_448x320/WorldData_448x320_MasterMask.png";

        private const string GeneratedTileDir = "Assets/_Project/Data/Overworld_448x320/Tiles";
        private const string PaletteDir = "Assets/_Project/Data/Overworld_448x320/TilePalettes";
        private const string ScenePath = "Assets/_Project/Scenes/01_Overworld_448x320.unity";

        private const string GrassTexPath = TilesRoot + "/wildernessTilesGrass.png";
        private const string GrassMidTexPath = TilesRoot + "/wildernessTilesGrass_MidTone01A.png";
        private const string GrassTuftsTexPath = TilesRoot + "/wildernessTilesGrass_Tufts01A.png";
        private const string DualGrassMidTexPath = TilesRoot + "/DUALGRID_GrassMid_01A_16tile.png";
        private const string DualGrassDarkTexPath = TilesRoot + "/DUALGRID_GrassDark_01A_16tile.png";
        private const string DualDirtTexPath = TilesRoot + "/DUALGRID_DirtClearing_01A_16tile.png";
        private const string CliffGrassTexPath = TilesRoot + "/wildernessTilesCliffsGrass.png";
        private const string CliffDirtTexPath = TilesRoot + "/wildernessTilesCliffs.png";
        private const string WaterTexPath = TilesRoot + "/wildernessTilesCliffsWater.png";
        private const string FlowersTexPath = TilesRoot + "/wildernessTilesFlowers.png";
        private const string SoilDryTexPath = TilesRoot + "/FARM_Soil_01A_Dry_16tile.png";
        private const string SoilWetTexPath = TilesRoot + "/FARM_Soil_01A_Wet_16tile.png";

        private const string StairsSouth3TPath = TilesRoot + "/MODULAR_Stairs_01A_Standard3T_96x88.png";
        private const string StairsSouth4TPath = TilesRoot + "/MODULAR_Stairs_01A_Grand4T_96x112.png";
        private const string StairsEast3TPath = TilesRoot + "/MODULAR_Stairs_01A_East_3T_128x96.png";
        private const string StairsWest3TPath = TilesRoot + "/MODULAR_Stairs_01A_West_3T_128x96.png";

        [MenuItem("RenderMap/2. Build 448x320 Overworld Raw Map (35 Chunks, 01A)")]
        public static void BuildSceneMenu()
        {
            BuildScene(captureScreenshots: false, screenshotOutDir: null);
            Debug.Log("[Overworld448] Successfully built V2 Hand-Crafted 448x320 Overworld Map (35 Chunks) at " + ScenePath);
        }

        [MenuItem("RenderMap/2B. Build 448x320 Raw Map + Export 6 Preview PNGs")]
        public static void BuildSceneAndCaptureMenu()
        {
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Overworld448_Shots"));
            BuildScene(captureScreenshots: true, screenshotOutDir: outDir);
            Debug.Log("[Overworld448] Built V2 Map + Exported 6 Preview PNGs -> " + outDir);
        }

        public static void BuildAndCaptureCLI()
        {
            string outDir = Environment.GetEnvironmentVariable("OVERWORLD_SHOT_DIR");
            if (string.IsNullOrEmpty(outDir))
                outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Overworld448_Shots"));
            BuildScene(captureScreenshots: true, screenshotOutDir: outDir);
            Debug.Log("[Overworld448] CLI Build + Verification + Screenshot Capture complete -> " + outDir);
        }

        private sealed class TileLibrary
        {
            public Dictionary<(int, int), Tile> grass = new Dictionary<(int, int), Tile>();
            public Dictionary<(int, int), Tile> grassMid = new Dictionary<(int, int), Tile>();
            public Tile[] dualGrassMid = new Tile[16];
            public Tile[] dualGrassDark = new Tile[16];
            public Tile[] dualDirt = new Tile[16];
            public Dictionary<(int, int), Tile> tufts = new Dictionary<(int, int), Tile>();
            public Dictionary<(int, int), Tile> cliffGrass = new Dictionary<(int, int), Tile>();
            public Dictionary<(int, int), Tile> cliffDirt = new Dictionary<(int, int), Tile>();
            public Dictionary<(int, int), Tile> flowers = new Dictionary<(int, int), Tile>();
            public Dictionary<(int, int), AnimatedTile> waterAnim = new Dictionary<(int, int), AnimatedTile>();

            public FarmSoilRuleTile soilDry;
            public FarmSoilRuleTile soilWet;
            public Tile colliderTile;

            public Sprite stairsSouth3T;
            public Sprite stairsSouth4T;
            public Sprite stairsEast3T;
            public Sprite stairsWest3T;
            public Sprite stairsLow2T;

            public Sprite archHorWBase, archHorMidBase, archHorMidPillarBase, archHorEBase;
            public Sprite archHorWAbove, archHorMidAbove, archHorEAbove;

            public Sprite plankHorW, plankHorE;
            public Sprite[] plankHorMid = new Sprite[6];
            public Sprite plankRailHorW, plankRailHorE;
            public Sprite[] plankRailHorMid = new Sprite[6];

            public Sprite plankVertTop, plankVertBot;
            public Sprite[] plankVertMid = new Sprite[6];
        }

        private struct StairPlacement
        {
            public string name;
            public int ux;
            public int uy;
            public int widthTiles;
            public int heightTiles;
            public bool isHorizontal;
            public Sprite sprite;
            public float pixelOffsetY;
        }

        private struct BridgePlacement
        {
            public string name;
            public int x0;
            public int y0;
            public int bw;
            public int bh;
            public bool isArch;
            public bool isVertical;
        }

        private struct WaterfallSpec
        {
            public int cx;
            public int uyTop; // top row of 3-row (or 4-row) waterfall
            public int width; // 3 or 4 tiles wide (tightly framed by stone cliff cheeks like PREVIEW_28!)
            public int height; // 3 for H3, 4 for H4, 2 for low weir
            public bool isLowWeir;
        }

        public static void BuildScene(bool captureScreenshots, string screenshotOutDir)
        {
            EnsureFolders();

            QualitySettings.antiAliasing = 0;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;

            // 1. Configure PPU 32 Pixel-Perfect Sprite Importers + stable 32x32 slicing
            ConfigureAllImporters();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 2. Create fresh scene FIRST before loading/creating Tile & RuleTile objects!
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 3. Build Tile, AnimatedTile, FarmSoilRuleTile, and Official Tile Palette assets
            var lib = BuildTileLibraryAndPalette();

            // 4. Load MasterMask & apply Architectural Terrace Quantization + Scenic Gorge Sculpting!
            var maskTex = AssetDatabase.LoadAssetAtPath<Texture2D>(MaskPath);
            if (maskTex == null)
                throw new InvalidOperationException("Missing master mask texture at " + MaskPath);

            int[] elev = new int[MapW * MapH];
            int[] surf = new int[MapW * MapH];
            var waterfalls = new List<WaterfallSpec>();
            BuildArchitecturalWorldData(maskTex, elev, surf, waterfalls);

            // 5. Setup Main PixelPerfectCamera (640x360, PPU 32, orthoSize = 5.625)
            var mainCamGo = new GameObject("Main Camera");
            mainCamGo.tag = "MainCamera";
            mainCamGo.transform.position = new Vector3(78f, 117f, -10f);
            var mainCam = mainCamGo.AddComponent<Camera>();
            mainCam.orthographic = true;
            mainCam.orthographicSize = (360f * 0.5f) / PPU; // 5.625f
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = new Color(24f / 255f, 65f / 255f, 110f / 255f, 1f);
            mainCam.allowHDR = false;
            mainCam.allowMSAA = false;
            mainCam.allowDynamicResolution = false;

            var camData = mainCamGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = false;

            var ppCam = mainCamGo.AddComponent<PixelPerfectCamera>();
            ppCam.assetsPPU = PPU;
            ppCam.refResolutionX = 640;
            ppCam.refResolutionY = 360;
            ppCam.gridSnapping = PixelPerfectCamera.GridSnapping.PixelSnapping;
            ppCam.cropFrame = PixelPerfectCamera.CropFrame.Windowbox;

            var camFollow = mainCamGo.AddComponent<PixelCameraFollow2D>();

            // 6. Neutral Daylight URP 2D Global Light (preserves 100% locked 01A colors!)
            var lightRoot = new GameObject("Lighting_URP2D");
            var globalLightGo = new GameObject("GlobalLight2D");
            globalLightGo.transform.SetParent(lightRoot.transform);
            var globalLight = globalLightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.color = Color.white;
            globalLight.intensity = 1.0f;

            Material spriteLitMat = FindDefaultSpriteLitMaterial();

            // 7. Build Master Grid + Seamless World Farm Soil Layer + 7x5 = 35 Streamed Chunks!
            var worldRoot = new GameObject("World_448x320_Grid");
            var grid = worldRoot.AddComponent<Grid>();
            grid.cellLayout = GridLayout.CellLayout.Rectangle;
            grid.cellSize = new Vector3(1f, 1f, 0f);
            grid.cellGap = Vector3.zero;

            var streamer = worldRoot.AddComponent<ChunkStreamingController>();
            var worldFarmMap = CreateTilemapChild(worldRoot.transform, "TM_WorldFarmSoil", "Island", 45, spriteLitMat);

            var chunkEntries = new ChunkStreamingController.ChunkEntry[ChunksX * ChunksY];
            var tmWater = new Tilemap[ChunksX * ChunksY];
            var tmWaterBanks = new Tilemap[ChunksX * ChunksY];
            var tmGround = new Tilemap[ChunksX * ChunksY];
            var tmGrassMid = new Tilemap[ChunksX * ChunksY];
            var tmGrassDark = new Tilemap[ChunksX * ChunksY];
            var tmDirtCutout = new Tilemap[ChunksX * ChunksY];
            var tmMicroDetails = new Tilemap[ChunksX * ChunksY];
            var tmCliffsLow = new Tilemap[ChunksX * ChunksY];
            var tmCliffsH3 = new Tilemap[ChunksX * ChunksY];
            var tmCliffsH4 = new Tilemap[ChunksX * ChunksY];
            var tmWaterfalls = new Tilemap[ChunksX * ChunksY];
            var tmCollision = new Tilemap[ChunksX * ChunksY];
            var chunkPropsRoot = new Transform[ChunksX * ChunksY];

            for (int cy = 0; cy < ChunksY; cy++)
            {
                for (int cx = 0; cx < ChunksX; cx++)
                {
                    int cIdx = cy * ChunksX + cx;
                    var cGo = new GameObject($"Chunk_{cx}_{cy}");
                    cGo.transform.SetParent(worldRoot.transform, false);
                    chunkEntries[cIdx] = new ChunkStreamingController.ChunkEntry { cx = cx, cy = cy, root = cGo };

                    tmWater[cIdx] = CreateTilemapChild(cGo.transform, "TM_Water", "Water", 0, spriteLitMat);
                    tmWaterBanks[cIdx] = CreateTilemapChild(cGo.transform, "TM_WaterBanks", "Water", 10, spriteLitMat);
                    tmGround[cIdx] = CreateTilemapChild(cGo.transform, "TM_Ground_BaseLight", "Island", 0, spriteLitMat);
                    tmGrassMid[cIdx] = CreateTilemapChild(cGo.transform, "TM_Grass_MidDualGrid", "Island", 10, spriteLitMat);
                    tmGrassMid[cIdx].transform.localPosition = new Vector3(-0.5f, -0.5f, 0f);
                    tmGrassDark[cIdx] = CreateTilemapChild(cGo.transform, "TM_Grass_DarkDualGrid", "Island", 20, spriteLitMat);
                    tmGrassDark[cIdx].transform.localPosition = new Vector3(-0.5f, -0.5f, 0f);
                    tmDirtCutout[cIdx] = CreateTilemapChild(cGo.transform, "TM_DirtPaths_DualGrid", "Island", 25, spriteLitMat);
                    tmDirtCutout[cIdx].transform.localPosition = new Vector3(-0.5f, -0.5f, 0f);
                    tmMicroDetails[cIdx] = CreateTilemapChild(cGo.transform, "TM_MicroTufts_Flowers", "Island", 35, spriteLitMat);
                    tmCliffsLow[cIdx] = CreateTilemapChild(cGo.transform, "TM_Cliffs_Low38px", "Cliffs", 0, spriteLitMat);
                    tmCliffsH3[cIdx] = CreateTilemapChild(cGo.transform, "TM_Cliffs_H3_72px", "Cliffs", 10, spriteLitMat);
                    tmCliffsH4[cIdx] = CreateTilemapChild(cGo.transform, "TM_Cliffs_H4_102px", "Cliffs", 20, spriteLitMat);
                    tmWaterfalls[cIdx] = CreateTilemapChild(cGo.transform, "TM_Waterfalls_4f", "Cliffs", 35, spriteLitMat);
                    tmCollision[cIdx] = CreateCollisionTilemapChild(cGo.transform, "TM_Collision");

                    var pGo = new GameObject("Structures_Stairs_Bridges");
                    pGo.transform.SetParent(cGo.transform, false);
                    chunkPropsRoot[cIdx] = pGo.transform;
                }
            }

            // 8. Resolve exact Bridges & Staircases against the quantized architectural cliffs!
            var bridges = BuildBridgeList(elev);
            var stairs = ResolveStairPlacements(elev, lib);

            bool[] isBridgeWalkable = new bool[MapW * MapH];
            bool[] isBridgeRailingBlock = new bool[MapW * MapH];
            bool[] isStairWalkable = new bool[MapW * MapH];
            MarkBridgeAndStairMasks(bridges, stairs, isBridgeWalkable, isBridgeRailingBlock, isStairWalkable);

            // 9. Populate ALL 143,360 tiles with 3-shade organic grass, clean architectural cliffs, octagonal island & 3-tile cascades!
            PopulateWorldTerrain(
                elev, surf, waterfalls, lib,
                tmWater, tmWaterBanks, tmGround, tmGrassMid, tmGrassDark, tmDirtCutout, tmMicroDetails,
                tmCliffsLow, tmCliffsH3, tmCliffsH4, tmWaterfalls, tmCollision,
                worldFarmMap, isBridgeWalkable, isBridgeRailingBlock, isStairWalkable);

            // 10. Place 5 Multi-Directional Stone Staircases & 6 Graceful Modular Wooden Bridges
            PlaceStaircases(stairs, chunkPropsRoot, spriteLitMat);
            PlaceBridges(bridges, lib, chunkPropsRoot, spriteLitMat);

            // 11. Compress bounds & generate CompositeCollider2D per chunk
            for (int cIdx = 0; cIdx < ChunksX * ChunksY; cIdx++)
            {
                tmWater[cIdx].CompressBounds();
                tmWaterBanks[cIdx].CompressBounds();
                tmGround[cIdx].CompressBounds();
                tmGrassMid[cIdx].CompressBounds();
                tmGrassDark[cIdx].CompressBounds();
                tmDirtCutout[cIdx].CompressBounds();
                tmMicroDetails[cIdx].CompressBounds();
                tmCliffsLow[cIdx].CompressBounds();
                tmCliffsH3[cIdx].CompressBounds();
                tmCliffsH4[cIdx].CompressBounds();
                tmWaterfalls[cIdx].CompressBounds();
                tmCollision[cIdx].CompressBounds();
                var comp = tmCollision[cIdx].GetComponent<CompositeCollider2D>();
                if (comp != null) comp.GenerateGeometry();
            }
            worldFarmMap.CompressBounds();
            worldFarmMap.RefreshAllTiles();

            // 12. Spawn playable Chi Tham at Starter Homestead
            var playerGo = SpawnChiTham(new Vector3(78.5f, 117.5f, 0f), spriteLitMat, worldFarmMap, lib, maskTex);
            camFollow.Configure(playerGo.transform, new Rect(0f, 0f, MapW, MapH));
            streamer.Configure(playerGo.transform, ChunksX, ChunksY, ChunkSize, chunkEntries);

            // Save Scene FIRST, then run FarmSoilRuleTile 3x3 automated test
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            VerifyFarmSoilRuleTile(lib);

            // 13. Capture 6 real Unity Game-Camera verification screenshots!
            if (captureScreenshots && !string.IsNullOrEmpty(screenshotOutDir))
            {
                Directory.CreateDirectory(screenshotOutDir);
                CaptureVerificationShots(mainCam, ppCam, streamer, playerGo, screenshotOutDir);
            }
        }

        // =========================================================================
        // 1. IMPORTERS & STABLE 32x32 SLICING
        // =========================================================================
        private static void ConfigureAllImporters()
        {
            ConfigureTileSheet32(GrassTexPath);
            ConfigureTileSheet32(GrassMidTexPath);
            ConfigureTileSheet32(DualGrassMidTexPath);
            ConfigureTileSheet32(DualGrassDarkTexPath);
            ConfigureTileSheet32(DualDirtTexPath);
            ConfigureTileSheet32(GrassTuftsTexPath);
            ConfigureTileSheet32(CliffGrassTexPath);
            ConfigureTileSheet32(CliffDirtTexPath);
            ConfigureTileSheet32(WaterTexPath);
            ConfigureTileSheet32(FlowersTexPath);
            ConfigureTileSheet32(SoilDryTexPath);
            ConfigureTileSheet32(SoilWetTexPath);

            string[] singleSprites = {
                StairsSouth3TPath, StairsSouth4TPath, StairsEast3TPath, StairsWest3TPath,
                BridgesRoot + "/MODULAR_ArchBridge_01A_Hor_W_Base.png",
                BridgesRoot + "/MODULAR_ArchBridge_01A_Hor_Mid_Base.png",
                BridgesRoot + "/MODULAR_ArchBridge_01A_Hor_MidPillar_Base.png",
                BridgesRoot + "/MODULAR_ArchBridge_01A_Hor_E_Base.png",
                BridgesRoot + "/MODULAR_ArchBridge_01A_Hor_W_Above.png",
                BridgesRoot + "/MODULAR_ArchBridge_01A_Hor_Mid_Above.png",
                BridgesRoot + "/MODULAR_ArchBridge_01A_Hor_E_Above.png",
                BridgesRoot + "/wildernessObjectsBridgePlankHorW.png",
                BridgesRoot + "/wildernessObjectsBridgePlankHorE.png",
                BridgesRoot + "/wildernessObjectsBridgePlankHor00.png",
                BridgesRoot + "/wildernessObjectsBridgePlankHor01.png",
                BridgesRoot + "/wildernessObjectsBridgePlankHor02.png",
                BridgesRoot + "/wildernessObjectsBridgePlankHor03.png",
                BridgesRoot + "/wildernessObjectsBridgePlankHor04.png",
                BridgesRoot + "/wildernessObjectsBridgePlankHor05.png",
                BridgesRoot + "/wildernessObjectsBridgePlankRailingHorW.png",
                BridgesRoot + "/wildernessObjectsBridgePlankRailingHorE.png",
                BridgesRoot + "/wildernessObjectsBridgePlankRailingHor00.png",
                BridgesRoot + "/wildernessObjectsBridgePlankRailingHor01.png",
                BridgesRoot + "/wildernessObjectsBridgePlankRailingHor02.png",
                BridgesRoot + "/wildernessObjectsBridgePlankRailingHor03.png",
                BridgesRoot + "/wildernessObjectsBridgePlankRailingHor04.png",
                BridgesRoot + "/wildernessObjectsBridgePlankRailingHor05.png",
                BridgesRoot + "/wildernessBridgePlankVertTop.png",
                BridgesRoot + "/wildernessBridgePlankVertBottom.png",
                BridgesRoot + "/wildernessBridgePlankVert00.png",
                BridgesRoot + "/wildernessBridgePlankVert01.png",
                BridgesRoot + "/wildernessBridgePlankVert02.png",
                BridgesRoot + "/wildernessBridgePlankVert03.png",
                BridgesRoot + "/wildernessBridgePlankVert04.png",
                BridgesRoot + "/wildernessBridgePlankVert05.png"
            };
            foreach (var p in singleSprites)
                ConfigureSingleSprite(p, Vector2.zero);

            var maskImp = AssetImporter.GetAtPath(MaskPath) as TextureImporter;
            if (maskImp != null)
            {
                maskImp.textureType = TextureImporterType.Default;
                maskImp.isReadable = true;
                maskImp.mipmapEnabled = false;
                maskImp.filterMode = FilterMode.Point;
                maskImp.textureCompression = TextureImporterCompression.Uncompressed;
                maskImp.npotScale = TextureImporterNPOTScale.None;
                maskImp.sRGBTexture = false;
                maskImp.SaveAndReimport();
            }
        }

        private static void ConfigureSingleSprite(string assetPath, Vector2 pivot)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) { Debug.LogWarning("[Overworld448] Missing sprite texture: " + assetPath); return; }
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = PPU;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.maxTextureSize = 4096;
            imp.alphaIsTransparency = true;
            var settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            imp.SetTextureSettings(settings);
            imp.SaveAndReimport();
        }

        private static void ConfigureTileSheet32(string assetPath)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) throw new InvalidOperationException("Missing tileset texture: " + assetPath);

            string diskPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
            byte[] pngBytes = File.ReadAllBytes(diskPath);
            var tmp = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tmp.LoadImage(pngBytes);
            int w = tmp.width, h = tmp.height;
            Color32[] pixels = tmp.GetPixels32();
            UnityEngine.Object.DestroyImmediate(tmp);

            int cols = w / 32;
            int rows = h / 32;

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Multiple;
            imp.spritePixelsPerUnit = PPU;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.maxTextureSize = 4096;
            imp.alphaIsTransparency = true;
            var settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            imp.SetTextureSettings(settings);

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dataProvider = factory.GetSpriteEditorDataProviderFromObject(imp);
            dataProvider.InitSpriteEditorDataProvider();

            var existingRects = dataProvider.GetSpriteRects();
            var existingIdByName = new Dictionary<string, GUID>();
            if (existingRects != null)
            {
                foreach (var er in existingRects)
                    if (!string.IsNullOrEmpty(er.name)) existingIdByName[er.name] = er.spriteID;
            }
            GUID GetStableId(string spriteName) => existingIdByName.TryGetValue(spriteName, out var id) ? id : GUID.Generate();

            var rects = new List<SpriteRect>();
            for (int r = 0; r < rows; r++)
            {
                int unityY = h - (r + 1) * 32;
                for (int c = 0; c < cols; c++)
                {
                    int unityX = c * 32;
                    bool hasOpaque = false;
                    for (int dy = 0; dy < 32 && !hasOpaque; dy++)
                    {
                        int rowBase = (unityY + dy) * w + unityX;
                        for (int dx = 0; dx < 32; dx++)
                            if (pixels[rowBase + dx].a > 0) { hasOpaque = true; break; }
                    }
                    if (!hasOpaque) continue;

                    string spName = $"t_{c}_{r}";
                    rects.Add(new SpriteRect
                    {
                        name = spName,
                        spriteID = GetStableId(spName),
                        rect = new Rect(unityX, unityY, 32, 32),
                        alignment = SpriteAlignment.Center,
                        pivot = new Vector2(0.5f, 0.5f)
                    });
                }
            }

            if (assetPath == CliffGrassTexPath)
            {
                rects.Add(new SpriteRect
                {
                    name = "stairs_low_96x64",
                    spriteID = GetStableId("stairs_low_96x64"),
                    rect = new Rect(0, h - 9 * 32, 96, 64),
                    alignment = SpriteAlignment.BottomLeft,
                    pivot = Vector2.zero
                });
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            dataProvider.Apply();
            imp.SaveAndReimport();
        }

        // =========================================================================
        // 2. BUILD TILE, ANIMATED TILE, FARM SOIL RULETILE & TILE PALETTE ASSETS
        // =========================================================================
        private static Dictionary<string, Sprite> LoadSpriteMap(string assetPath)
        {
            var dict = new Dictionary<string, Sprite>();
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(assetPath))
                if (obj is Sprite sp) dict[sp.name] = sp;
            return dict;
        }

        private static Tile GetOrCreateTile(string fileName, Sprite sprite, Tile.ColliderType colType = Tile.ColliderType.None)
        {
            string path = GeneratedTileDir + "/" + fileName + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, path);
            }
            tile.sprite = sprite;
            tile.color = Color.white;
            tile.colliderType = colType;
            EditorUtility.SetDirty(tile);
            return tile;
        }

        private static AnimatedTile GetOrCreateAnimatedTile(string fileName, Sprite[] frames, float fps = 4.5f)
        {
            string path = GeneratedTileDir + "/" + fileName + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<AnimatedTile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<AnimatedTile>();
                AssetDatabase.CreateAsset(tile, path);
            }
            tile.m_AnimatedSprites = frames;
            tile.m_MinSpeed = fps;
            tile.m_MaxSpeed = fps;
            tile.m_AnimationStartTime = 0f;
            tile.m_AnimationStartFrame = 0;
            tile.m_TileColliderType = Tile.ColliderType.None;
            tile.m_TileAnimationFlags = TileAnimationFlags.SyncAnimation;
            EditorUtility.SetDirty(tile);
            return tile;
        }

        private static FarmSoilRuleTile BuildFarmSoilRuleTileAsset(string assetName, string texPath, bool isWatered)
        {
            var spMap = LoadSpriteMap(texPath);
            string path = GeneratedTileDir + "/" + assetName + ".asset";
            var rt = AssetDatabase.LoadAssetAtPath<FarmSoilRuleTile>(path);
            if (rt == null)
            {
                rt = ScriptableObject.CreateInstance<FarmSoilRuleTile>();
                AssetDatabase.CreateAsset(rt, path);
            }

            rt.isWatered = isWatered;
            rt.m_DefaultSprite = spMap["t_0_0"];
            rt.m_DefaultColliderType = Tile.ColliderType.None;
            rt.m_TilingRules = new List<RuleTile.TilingRule>();

            for (int mask = 15; mask >= 0; mask--)
            {
                bool hasN = (mask & 1) != 0;
                bool hasE = (mask & 2) != 0;
                bool hasS = (mask & 4) != 0;
                bool hasW = (mask & 8) != 0;
                Sprite sp = spMap[$"t_{mask % 4}_{mask / 4}"];

                rt.m_TilingRules.Add(new RuleTile.TilingRule
                {
                    m_Sprites = new[] { sp },
                    m_Output = RuleTile.TilingRuleOutput.OutputSprite.Single,
                    m_RuleTransform = RuleTile.TilingRuleOutput.Transform.Fixed,
                    m_ColliderType = Tile.ColliderType.None,
                    m_NeighborPositions = new List<Vector3Int>
                    {
                        new Vector3Int(0,  1, 0),
                        new Vector3Int(1,  0, 0),
                        new Vector3Int(0, -1, 0),
                        new Vector3Int(-1, 0, 0)
                    },
                    m_Neighbors = new List<int>
                    {
                        hasN ? RuleTile.TilingRuleOutput.Neighbor.This : RuleTile.TilingRuleOutput.Neighbor.NotThis,
                        hasE ? RuleTile.TilingRuleOutput.Neighbor.This : RuleTile.TilingRuleOutput.Neighbor.NotThis,
                        hasS ? RuleTile.TilingRuleOutput.Neighbor.This : RuleTile.TilingRuleOutput.Neighbor.NotThis,
                        hasW ? RuleTile.TilingRuleOutput.Neighbor.This : RuleTile.TilingRuleOutput.Neighbor.NotThis
                    }
                });
            }

            EditorUtility.SetDirty(rt);
            return rt;
        }

        private static TileLibrary BuildTileLibraryAndPalette()
        {
            var lib = new TileLibrary();

            var gMap = LoadSpriteMap(GrassTexPath);
            var gmMap = LoadSpriteMap(GrassMidTexPath);
            var gtMap = LoadSpriteMap(GrassTuftsTexPath);
            var cgMap = LoadSpriteMap(CliffGrassTexPath);
            var cdMap = LoadSpriteMap(CliffDirtTexPath);
            var wMap = LoadSpriteMap(WaterTexPath);
            var fMap = LoadSpriteMap(FlowersTexPath);

            void PopulateTiles(string prefix, Dictionary<string, Sprite> src, Dictionary<(int, int), Tile> dst)
            {
                foreach (var kv in src)
                {
                    if (!kv.Key.StartsWith("t_")) continue;
                    var parts = kv.Key.Split('_');
                    int c = int.Parse(parts[1]), r = int.Parse(parts[2]);
                    dst[(c, r)] = GetOrCreateTile($"{prefix}_{c}_{r}", kv.Value);
                }
            }

            PopulateTiles("G", gMap, lib.grass);
            PopulateTiles("GM", gmMap, lib.grassMid);
            PopulateTiles("GT", gtMap, lib.tufts);
            PopulateTiles("CG", cgMap, lib.cliffGrass);
            PopulateTiles("CD", cdMap, lib.cliffDirt);
            PopulateTiles("FL", fMap, lib.flowers);

            void PopulateDual16(string prefix, string texPath, Tile[] dst)
            {
                var spMap = LoadSpriteMap(texPath);
                for (int mask = 1; mask < 16; mask++)
                {
                    if (spMap.TryGetValue($"t_{mask % 4}_{mask / 4}", out var sp))
                        dst[mask] = GetOrCreateTile($"{prefix}_{mask}", sp);
                }
            }
            PopulateDual16("DGM", DualGrassMidTexPath, lib.dualGrassMid);
            PopulateDual16("DGD", DualGrassDarkTexPath, lib.dualGrassDark);
            PopulateDual16("DGT", DualDirtTexPath, lib.dualDirt);

            int[] fColOff = { 0, 21, 0, 21 };
            int[] fRowOff = { 0, 0, 9, 9 };
            for (int r = 0; r < 9; r++)
            {
                for (int c = 0; c < 21; c++)
                {
                    if (!wMap.TryGetValue($"t_{c}_{r}", out var sp0)) continue;
                    var frames = new Sprite[4];
                    for (int f = 0; f < 4; f++)
                    {
                        wMap.TryGetValue($"t_{c + fColOff[f]}_{r + fRowOff[f]}", out var spf);
                        frames[f] = spf != null ? spf : sp0;
                    }
                    lib.waterAnim[(c, r)] = GetOrCreateAnimatedTile($"WA_{c}_{r}", frames, 4.5f);
                }
            }

            lib.soilDry = BuildFarmSoilRuleTileAsset("RT_FarmSoil_01A_Dry", SoilDryTexPath, isWatered: false);
            lib.soilWet = BuildFarmSoilRuleTileAsset("RT_FarmSoil_01A_Wet", SoilWetTexPath, isWatered: true);
            lib.colliderTile = GetOrCreateTile("SYS_GridCollider", gMap["t_1_1"], Tile.ColliderType.Grid);

            lib.stairsSouth3T = AssetDatabase.LoadAssetAtPath<Sprite>(StairsSouth3TPath);
            lib.stairsSouth4T = AssetDatabase.LoadAssetAtPath<Sprite>(StairsSouth4TPath);
            lib.stairsEast3T = AssetDatabase.LoadAssetAtPath<Sprite>(StairsEast3TPath);
            lib.stairsWest3T = AssetDatabase.LoadAssetAtPath<Sprite>(StairsWest3TPath);
            cgMap.TryGetValue("stairs_low_96x64", out lib.stairsLow2T);

            lib.archHorWBase = AssetDatabase.LoadAssetAtPath<Sprite>(BridgesRoot + "/MODULAR_ArchBridge_01A_Hor_W_Base.png");
            lib.archHorMidBase = AssetDatabase.LoadAssetAtPath<Sprite>(BridgesRoot + "/MODULAR_ArchBridge_01A_Hor_Mid_Base.png");
            lib.archHorMidPillarBase = AssetDatabase.LoadAssetAtPath<Sprite>(BridgesRoot + "/MODULAR_ArchBridge_01A_Hor_MidPillar_Base.png");
            lib.archHorEBase = AssetDatabase.LoadAssetAtPath<Sprite>(BridgesRoot + "/MODULAR_ArchBridge_01A_Hor_E_Base.png");
            lib.archHorWAbove = AssetDatabase.LoadAssetAtPath<Sprite>(BridgesRoot + "/MODULAR_ArchBridge_01A_Hor_W_Above.png");
            lib.archHorMidAbove = AssetDatabase.LoadAssetAtPath<Sprite>(BridgesRoot + "/MODULAR_ArchBridge_01A_Hor_Mid_Above.png");
            lib.archHorEAbove = AssetDatabase.LoadAssetAtPath<Sprite>(BridgesRoot + "/MODULAR_ArchBridge_01A_Hor_E_Above.png");

            lib.plankHorW = AssetDatabase.LoadAssetAtPath<Sprite>(BridgesRoot + "/wildernessObjectsBridgePlankHorW.png");
            lib.plankHorE = AssetDatabase.LoadAssetAtPath<Sprite>(BridgesRoot + "/wildernessObjectsBridgePlankHorE.png");
            lib.plankRailHorW = AssetDatabase.LoadAssetAtPath<Sprite>(BridgesRoot + "/wildernessObjectsBridgePlankRailingHorW.png");
            lib.plankRailHorE = AssetDatabase.LoadAssetAtPath<Sprite>(BridgesRoot + "/wildernessObjectsBridgePlankRailingHorE.png");
            lib.plankVertTop = AssetDatabase.LoadAssetAtPath<Sprite>(BridgesRoot + "/wildernessBridgePlankVertTop.png");
            lib.plankVertBot = AssetDatabase.LoadAssetAtPath<Sprite>(BridgesRoot + "/wildernessBridgePlankVertBottom.png");
            for (int i = 0; i < 6; i++)
            {
                lib.plankHorMid[i] = AssetDatabase.LoadAssetAtPath<Sprite>(BridgesRoot + $"/wildernessObjectsBridgePlankHor0{i}.png");
                lib.plankRailHorMid[i] = AssetDatabase.LoadAssetAtPath<Sprite>(BridgesRoot + $"/wildernessObjectsBridgePlankRailingHor0{i}.png");
                lib.plankVertMid[i] = AssetDatabase.LoadAssetAtPath<Sprite>(BridgesRoot + $"/wildernessBridgePlankVert0{i}.png");
            }

            BuildOfficialTilePalette(lib);
            AssetDatabase.SaveAssets();
            return lib;
        }

        private static void BuildOfficialTilePalette(TileLibrary lib)
        {
            string palPath = PaletteDir + "/Overworld_01A_32px_Palette.prefab";
            if (File.Exists(palPath))
                AssetDatabase.DeleteAsset(palPath);

            var paletteGo = GridPaletteUtility.CreateNewPalette(
                PaletteDir,
                "Overworld_01A_32px_Palette",
                GridLayout.CellLayout.Rectangle,
                GridPalette.CellSizing.Automatic,
                new Vector3(1f, 1f, 0f),
                GridLayout.CellSwizzle.XYZ);

            if (paletteGo != null)
            {
                var tm = paletteGo.GetComponentInChildren<Tilemap>();
                if (tm != null)
                {
                    tm.SetTile(new Vector3Int(0, 0, 0), lib.grass[(1, 1)]);
                    tm.SetTile(new Vector3Int(1, 0, 0), lib.grassMid[(1, 1)]);
                    tm.SetTile(new Vector3Int(2, 0, 0), lib.grass[(17, 1)]);
                    tm.SetTile(new Vector3Int(3, 0, 0), lib.cliffDirt[(2, 2)]);
                    tm.SetTile(new Vector3Int(4, 0, 0), lib.waterAnim[(2, 2)]);
                    tm.SetTile(new Vector3Int(5, 0, 0), lib.soilDry);
                    tm.SetTile(new Vector3Int(6, 0, 0), lib.soilWet);
                    tm.SetTile(new Vector3Int(7, 0, 0), lib.cliffGrass[(2, 17)]);
                    tm.SetTile(new Vector3Int(8, 0, 0), lib.cliffGrass[(2, 21)]);
                    tm.SetTile(new Vector3Int(9, 0, 0), lib.cliffGrass[(2, 22)]);
                    EditorUtility.SetDirty(tm);
                }
                PrefabUtility.SavePrefabAsset(paletteGo);
            }

            bool hasGridPalette = AssetDatabase.LoadAllAssetsAtPath(palPath).Any(a => a is GridPalette);
            if (!hasGridPalette)
                Debug.LogError("[Overworld448] Tile Palette verification failed: missing GridPalette sub-asset!");
            else
                Debug.Log("[Overworld448] Verified Tile Palette prefab + GridPalette sub-asset at " + palPath);
        }

        private static void VerifyFarmSoilRuleTile(TileLibrary lib)
        {
            var testScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                var go = new GameObject("_TempRuleTileTest");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, testScene);
                go.AddComponent<Grid>();
                var tmGo = new GameObject("TM");
                tmGo.transform.SetParent(go.transform);
                var tm = tmGo.AddComponent<Tilemap>();

                for (int y = 0; y < 3; y++)
                    for (int x = 0; x < 3; x++)
                        tm.SetTile(new Vector3Int(x, y, 0), x == 2 ? (TileBase)lib.soilWet : lib.soilDry);
                tm.RefreshAllTiles();

                Sprite centerSp = tm.GetSprite(new Vector3Int(1, 1, 0));
                Sprite nwSp = tm.GetSprite(new Vector3Int(0, 2, 0));
                Sprite seWetSp = tm.GetSprite(new Vector3Int(2, 0, 0));

                if (centerSp == null || centerSp.name != "t_3_3" ||
                    nwSp == null || nwSp.name != "t_2_1" ||
                    seWetSp == null || seWetSp.name != "t_1_2")
                {
                    throw new InvalidOperationException($"[Overworld448] FarmSoilRuleTile 3x3 check FAILED!");
                }
                Debug.Log($"[Overworld448] Verified FarmSoilRuleTile 3x3 Dry+Wet seamless merge PASS (center={centerSp.name}, nw={nwSp.name}, seWet={seWetSp.name})");
            }
            finally
            {
                EditorSceneManager.CloseScene(testScene, true);
            }
        }

        // =========================================================================
        // 3. ARCHITECTURAL TERRACE QUANTIZATION & SCENIC WATERFALL GORGE SCULPTING
        //    Transforms noisy 1px splines into clean RPG Headlands, Coves & Octagons!
        // =========================================================================
        private static int Idx(int ux, int uy) => uy * MapW + ux;

        private static int Hash2(int x, int y, int seed)
        {
            unchecked
            {
                int n = x * 374761393 + y * 668265263 + seed * 1442695041;
                n = (n ^ (n >> 13)) * 1274126177;
                return Math.Abs(n ^ (n >> 16));
            }
        }

        private static double SmoothNoise(double x, double y, int seed)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
            double fx = x - xi, fy = y - yi;
            double ux = fx * fx * (3.0 - 2.0 * fx);
            double uy = fy * fy * (3.0 - 2.0 * fy);
            double H(int a, int b) => (Hash2(a, b, seed) & 0xFFFF) / 65535.0;
            return (H(xi, yi) * (1.0 - ux) + H(xi + 1, yi) * ux) * (1.0 - uy)
                 + (H(xi, yi + 1) * (1.0 - ux) + H(xi + 1, yi + 1) * ux) * uy;
        }

        private static double Fbm(double x, double y, int seed)
        {
            return SmoothNoise(x * 0.048, y * 0.048, seed) * 0.58
                 + SmoothNoise(x * 0.105, y * 0.105, seed + 31) * 0.30
                 + SmoothNoise(x * 0.210, y * 0.210, seed + 67) * 0.12;
        }

        private static void BuildArchitecturalWorldData(Texture2D maskTex, int[] elev, int[] surf, List<WaterfallSpec> waterfalls)
        {
            Color32[] cols = maskTex.GetPixels32();
            int[] rawE = new int[MapW * MapH];
            int[] rawS = new int[MapW * MapH];
            for (int uy = 0; uy < MapH; uy++)
            {
                for (int ux = 0; ux < MapW; ux++)
                {
                    Color32 c = cols[uy * MapW + ux];
                    rawE[Idx(ux, uy)] = Mathf.Clamp(Mathf.RoundToInt(c.r / 50f), 0, 4);
                    rawS[Idx(ux, uy)] = Mathf.Clamp(Mathf.RoundToInt(c.g / 16f), 0, 15);
                }
            }

            // Copy base surfaces & water
            Array.Copy(rawE, elev, elev.Length);
            Array.Copy(rawS, surf, surf.Length);

            // -----------------------------------------------------------------
            // A. QUANTIZE H3 & H4 MOUNTAIN RANGES INTO BOLD ARCHITECTURAL TERRACES!
            //    Instead of jagged 1px stair-steps, quantize H3 & H4 onto clean
            //    8-tile-wide horizontal headlands stepping by 4 tiles vertically!
            //    -> Every south cliff wall is a clean 8..24 tile wide uninterrupted 72px/102px wall
            //       with crisp 90° headlands & recessed bays JUST LIKE PREVIEW_28 & 01A Concept!
            // -----------------------------------------------------------------
            void QuantizeTier(int tierElev, int blockW, int blockH)
            {
                int gxCount = (MapW + blockW - 1) / blockW;
                int gyCount = (MapH + blockH - 1) / blockH;
                bool[,] macro = new bool[gxCount, gyCount];

                for (int gy = 0; gy < gyCount; gy++)
                {
                    for (int gx = 0; gx < gxCount; gx++)
                    {
                        int hits = 0, total = 0;
                        int x0 = gx * blockW, x1 = Math.Min(MapW, x0 + blockW);
                        int y0 = gy * blockH, y1 = Math.Min(MapH, y0 + blockH);
                        for (int y = y0; y < y1; y++)
                            for (int x = x0; x < x1; x++)
                            {
                                total++;
                                if (rawE[Idx(x, y)] >= tierElev) hits++;
                            }
                        macro[gx, gy] = hits * 2 >= total;
                    }
                }

                // Write quantized bold terrace blocks back to elev[] (preserving water channels!)
                for (int uy = 0; uy < MapH; uy++)
                {
                    int gy = uy / blockH;
                    for (int ux = 0; ux < MapW; ux++)
                    {
                        if (rawE[Idx(ux, uy)] == 0) continue; // keep river/lakes untouched for now
                        int gx = ux / blockW;
                        if (macro[gx, gy])
                        {
                            if (elev[Idx(ux, uy)] < tierElev) elev[Idx(ux, uy)] = tierElev;
                        }
                        else if (elev[Idx(ux, uy)] == tierElev)
                        {
                            elev[Idx(ux, uy)] = tierElev - 1;
                        }
                    }
                }
            }

            // Quantize H3 (8w x 4h bold headlands!) and H4 (8w x 5h majestic summit terraces!)
            QuantizeTier(3, blockW: 8, blockH: 4);
            QuantizeTier(4, blockW: 8, blockH: 5);

            // Re-carve Cozy NW Inner Glade cleanly as a bold rectangular-rounded H2 meadow (ux=24..75, uy=216..247)
            for (int uy = 216; uy < 248; uy++)
            {
                for (int ux = 24; ux < 76; ux++)
                {
                    // Clean stepped octagonal cove inside NW mountains (zero jagged 1-tile steps!)
                    int dx = Math.Abs(ux - 50);
                    int dy = Math.Abs(uy - 232);
                    if (dx <= 24 && dy <= 14 && (dx + dy * 1.45 <= 34))
                    {
                        // Snap glade perimeter onto 4x4 terrace cells so its surrounding H3 cliffs are razor-clean!
                        int gx = (ux / 4) * 4 + 2, gy = (uy / 4) * 4 + 2;
                        if (Math.Abs(gx - 50) + Math.Abs(gy - 232) * 1.45 <= 34)
                        {
                            elev[Idx(ux, uy)] = 2;
                            if (surf[Idx(ux, uy)] != 4) surf[Idx(ux, uy)] = 2;
                        }
                    }
                }
            }

            // Ensure H4 always sits cleanly on H3 with >= 5-tile vertical terrace shelf (so 102px H4 cliffs NEVER collide with 72px H3 cliffs!)
            for (int uy = 5; uy < MapH - 1; uy++)
            {
                for (int ux = 0; ux < MapW; ux++)
                {
                    if (elev[Idx(ux, uy)] == 4)
                    {
                        bool tooCloseToH2 = false;
                        for (int dy = 1; dy <= 5; dy++)
                            if (elev[Idx(ux, uy - dy)] <= 2 && elev[Idx(ux, uy - dy)] != 0) { tooCloseToH2 = true; break; }
                        if (tooCloseToH2) elev[Idx(ux, uy)] = 3;
                    }
                }
            }

            // Set H4 surface to clean Summit Limestone (7), H3 surface to grass (2)
            for (int i = 0; i < MapW * MapH; i++)
            {
                if (elev[i] == 4) surf[i] = 7;
                else if (elev[i] == 3 && surf[i] == 7) surf[i] = 2;
            }

            // -----------------------------------------------------------------
            // B. SCULPT PICTURESQUE NW 3-TIER WATERFALL GORGE (LIKE PREVIEW_28 & IMAGE 2!)
            //    Instead of a flat 13-tile-wide canal, carve dramatic rock headlands squeezing
            //    each waterfall down to an iconic 3-tile-wide (96px) cascade pouring into
            //    a 7-tile Sapphire plunge pool -> then widening gracefully under a 7-tile Arch Bridge!
            // -----------------------------------------------------------------
            // Clear NW Gorge region (ux = 92..112, uy = 212..319) and sculpt cleanly!
            void SetCell(int x, int y, int e, int s)
            {
                if (x < 0 || x >= MapW || y < 0 || y >= MapH) return;
                elev[Idx(x, y)] = e;
                surf[Idx(x, y)] = s;
            }

            // 1. Upper H4 Headwater Stream (uy = 278..319, 5 tiles wide centered at ux=102)
            for (int uy = 276; uy < MapH; uy++)
                for (int ux = 94; ux <= 110; ux++)
                {
                    bool inStream = (ux >= 100 && ux <= 104);
                    SetCell(ux, uy, inStream ? 0 : 4, inStream ? 1 : 7);
                }

            // Waterfall Tier 1 (uyTop = 275 -> 272, 3 tiles wide ux=101..103, H4->H3 drop!)
            for (int uy = 272; uy <= 275; uy++)
                for (int ux = 94; ux <= 110; ux++)
                {
                    bool inChute = (ux >= 101 && ux <= 103);
                    SetCell(ux, uy, inChute ? 0 : 4, inChute ? 13 : 7);
                }
            waterfalls.Add(new WaterfallSpec { cx = 102, uyTop = 275, width = 3, height = 4, isLowWeir = false });

            // Plunge Pool 1 (uy = 259..271, 7 tiles wide ux=99..105 framed by H3 gorge!)
            for (int uy = 259; uy <= 271; uy++)
                for (int ux = 94; ux <= 110; ux++)
                {
                    bool inPool = (ux >= 99 && ux <= 105);
                    SetCell(ux, uy, inPool ? 0 : 3, inPool ? 1 : 2);
                }

            // Waterfall Tier 2 (uyTop = 258 -> 256, 3 tiles wide ux=101..103, 72px H3 terrace drop!)
            for (int uy = 256; uy <= 258; uy++)
                for (int ux = 94; ux <= 110; ux++)
                {
                    bool inChute = (ux >= 101 && ux <= 103);
                    SetCell(ux, uy, inChute ? 0 : 3, inChute ? 13 : 2);
                }
            waterfalls.Add(new WaterfallSpec { cx = 102, uyTop = 258, width = 3, height = 3, isLowWeir = false });

            // Plunge Pool 2 (uy = 239..255, 7 tiles wide ux=99..105 framed by H3 gorge!)
            for (int uy = 239; uy <= 255; uy++)
                for (int ux = 94; ux <= 110; ux++)
                {
                    bool inPool = (ux >= 99 && ux <= 105);
                    SetCell(ux, uy, inPool ? 0 : 3, inPool ? 1 : 2);
                }

            // Waterfall Tier 3 (uyTop = 238 -> 236, 3 tiles wide ux=101..103 -> drops straight into Arch Bridge Basin!)
            for (int uy = 236; uy <= 238; uy++)
                for (int ux = 94; ux <= 110; ux++)
                {
                    bool inChute = (ux >= 101 && ux <= 103);
                    SetCell(ux, uy, inChute ? 0 : 3, inChute ? 13 : 2);
                }
            waterfalls.Add(new WaterfallSpec { cx = 102, uyTop = 238, width = 3, height = 3, isLowWeir = false });

            // Scenic Arch Bridge Basin (uy = 212..235): clean 6-tile-wide Sapphire pool (ux=99..104) right under a graceful 8-tile Wooden Arch Bridge!
            // With clean H2 sunlit meadow banks on BOTH sides (ux=90..98 & ux=105..116) so the Arch Bridge sits in lush open view JUST LIKE PREVIEW_28!
            for (int uy = 214; uy <= 235; uy++)
            {
                for (int ux = 92; ux <= 114; ux++)
                {
                    bool inRiver = (ux >= 99 && ux <= 105);
                    int targetE = inRiver ? 0 : 2;
                    int targetS = inRiver ? 1 : 2;
                    // Preserve dirt approach road at uy = 223..226!
                    if (!inRiver && uy >= 223 && uy <= 226) targetS = 4;
                    SetCell(ux, uy, targetE, targetS);
                }
            }

            // Gentle Weir pouring into World Tree Lake (ux=172..176, uy=151 -> 150)
            waterfalls.Add(new WaterfallSpec { cx = 174, uyTop = 151, width = 5, height = 2, isLowWeir = true });

            // -----------------------------------------------------------------
            // C. SCULPT TRUE 45-DEGREE OCTAGONAL WORLD TREE 2-TIER ISLAND (CENTER 178, 117)
            //    ZERO jagged 1-tile steps — matches zoom_cliff_45_low.png 100% natively!
            // -----------------------------------------------------------------
            int wtCx = 178, wtCy = 117;
            // First fill clean elliptical/octagonal Sapphire World Tree Lake (radius ~36 x 29)
            for (int uy = wtCy - 34; uy <= wtCy + 34; uy++)
            {
                for (int ux = wtCx - 42; ux <= wtCx + 42; ux++)
                {
                    if (ux < 1 || ux >= MapW - 1 || uy < 1 || uy >= MapH - 1) continue;
                    int dx = Math.Abs(ux - wtCx);
                    int dy = Math.Abs(uy - wtCy);
                    // Clean octagonal lake basin (flat N/S/W/E + clean 45° corners)
                    bool inLake = (dx <= 35 && dy <= 28 && (dx + dy) <= 50);
                    if (inLake)
                    {
                        elev[Idx(ux, uy)] = 0;
                        surf[Idx(ux, uy)] = 0;
                    }
                }
            }

            // H1 Outer Lush Grass Island Ring (EXACT 45° Octagon: |dx| <= 20, |dy| <= 16, |dx|+|dy| <= 28!)
            for (int uy = wtCy - 18; uy <= wtCy + 18; uy++)
            {
                for (int ux = wtCx - 22; ux <= wtCx + 22; ux++)
                {
                    int dx = Math.Abs(ux - wtCx);
                    int dy = Math.Abs(uy - wtCy);
                    if (dx <= 20 && dy <= 16 && (dx + dy) <= 28)
                    {
                        elev[Idx(ux, uy)] = 1;
                        surf[Idx(ux, uy)] = 2;
                    }
                }
            }

            // H2 Inner Cobble World Tree Sanctuary (EXACT 45° Octagon: |dx| <= 12, |dy| <= 10, |dx|+|dy| <= 17 -> holds 14x16 World Tree!)
            int innerCy = wtCy + 1;
            for (int uy = innerCy - 12; uy <= innerCy + 12; uy++)
            {
                for (int ux = wtCx - 14; ux <= wtCx + 14; ux++)
                {
                    int dx = Math.Abs(ux - wtCx);
                    int dy = Math.Abs(uy - innerCy);
                    if (dx <= 12 && dy <= 10 && (dx + dy) <= 17)
                    {
                        elev[Idx(ux, uy)] = 2;
                        surf[Idx(ux, uy)] = 8; // Cobble sanctuary
                    }
                }
            }

            // Clean dirt entry trails on H1 outer ring connecting West & East Plank Bridges + South Stairs
            for (int ux = wtCx - 20; ux <= wtCx - 13; ux++)
                for (int uy = wtCy - 1; uy <= wtCy + 1; uy++)
                    surf[Idx(ux, uy)] = 4;
            for (int ux = wtCx + 13; ux <= wtCx + 20; ux++)
                for (int uy = wtCy - 1; uy <= wtCy + 1; uy++)
                    surf[Idx(ux, uy)] = 4;
            for (int uy = wtCy - 14; uy <= innerCy - 9; uy++)
                for (int ux = wtCx - 1; ux <= wtCx + 1; ux++)
                    surf[Idx(ux, uy)] = 4;

            // Narrow SE River slightly at Scenic Arch Bridge (uy = 74..80, ux = 345..353) so Arch Bridge is a graceful 10-tile span!
            for (int uy = 72; uy <= 82; uy++)
            {
                for (int ux = 340; ux <= 364; ux++)
                {
                    bool inNarrow = (ux >= 347 && ux <= 354);
                    elev[Idx(ux, uy)] = inNarrow ? 0 : 2;
                    surf[Idx(ux, uy)] = inNarrow ? 1 : ((uy >= 76 && uy <= 78) ? 4 : 2);
                }
            }

            // Add a few picturesque organic sunlit dirt/sand clearings in the plains (like Reference Image 3!)
            void PaintOrganicClearing(int cx, int cy, double rx, double ry, int seed)
            {
                for (int uy = (int)(cy - ry - 4); uy <= (int)(cy + ry + 4); uy++)
                {
                    for (int ux = (int)(cx - rx - 4); ux <= (int)(cx + rx + 4); ux++)
                    {
                        if (ux < 2 || ux >= MapW - 2 || uy < 2 || uy >= MapH - 2) continue;
                        if (elev[Idx(ux, uy)] != 2) continue;
                        int cs = surf[Idx(ux, uy)];
                        if (cs == 9 || cs >= 10) continue;
                        double d = Math.Sqrt(Math.Pow((ux - cx) / rx, 2) + Math.Pow((uy - cy) / ry, 2));
                        double wob = (Fbm(ux * 1.2, uy * 1.2, seed) - 0.5) * 0.55;
                        if (d + wob <= 1.0)
                        {
                            // Keep 3-tile grass buffer from water & cliffs
                            bool safe = true;
                            for (int dy = -2; dy <= 2 && safe; dy++)
                                for (int dx = -2; dx <= 2; dx++)
                                    if (elev[Idx(ux + dx, uy + dy)] != 2) safe = false;
                            if (safe) surf[Idx(ux, uy)] = 4;
                        }
                    }
                }
            }

            PaintOrganicClearing(298, 124, 9.0, 5.5, 911); // Scenic East Plains sunlit clearing (like Image 3!)
            PaintOrganicClearing(128, 88,  7.5, 4.5, 922); // South-West Meadow clearing
            PaintOrganicClearing(282, 232, 8.0, 5.0, 933); // Northern Pass rest clearing
        }

        // =========================================================================
        // 4. BRIDGES & STAIRS PLACEMENT
        // =========================================================================
        private static List<BridgePlacement> BuildBridgeList(int[] elev)
        {
            return new List<BridgePlacement>
            {
                // Graceful 10-tile Curved Wooden Arch Bridge below the 3-Tier NW Waterfall (like PREVIEW_28!)
                new BridgePlacement { name = "Bridge_01_NW_CascadeArch",   x0 = 97,  y0 = 221, bw = 10, bh = 6,  isArch = true,  isVertical = false },
                // Graceful 10-tile Curved Wooden Arch Bridge across SE River
                new BridgePlacement { name = "Bridge_02_SE_RiverArch",     x0 = 346, y0 = 74,  bw = 10, bh = 6,  isArch = true,  isVertical = false },
                // Grand North-South Wooden Plank Bridge across Main River
                new BridgePlacement { name = "Bridge_03_MainRiver_Vert",   x0 = 249, y0 = 178, bw = 8,  bh = 24, isArch = false, isVertical = true  },
                // West Wooden Plank Bridge into Octagonal World Tree Island (anchors solidly into shore + H1 ring!)
                new BridgePlacement { name = "Bridge_04_WorldTree_West",   x0 = 141, y0 = 114, bw = 19, bh = 6,  isArch = false, isVertical = false },
                // East Wooden Plank Bridge into Octagonal World Tree Island
                new BridgePlacement { name = "Bridge_05_WorldTree_East",   x0 = 196, y0 = 114, bw = 19, bh = 6,  isArch = false, isVertical = false },
                // South Trail Wooden Plank Bridge across Lower Outflow
                new BridgePlacement { name = "Bridge_06_SouthTrail_Plank", x0 = 189, y0 = 42,  bw = 20, bh = 6,  isArch = false, isVertical = false }
            };
        }

        private static int FindSouthCliffEdgeY(int[] elev, int ux, int yMin, int yMax, int highE, int lowE)
        {
            int bestY = -1, midY = (yMin + yMax) / 2, bestDist = int.MaxValue;
            for (int uy = Math.Max(5, yMin); uy <= Math.Min(MapH - 5, yMax); uy++)
            {
                if (elev[Idx(ux, uy)] >= highE && elev[Idx(ux, uy - 1)] <= lowE)
                {
                    int d = Math.Abs(uy - midY);
                    if (d < bestDist) { bestDist = d; bestY = uy; }
                }
            }
            return bestY;
        }

        private static int FindEastClimbEdgeX(int[] elev, int uy, int xMin, int xMax, int lowE, int highE)
        {
            int bestX = -1, midX = (xMin + xMax) / 2, bestDist = int.MaxValue;
            for (int ux = Math.Max(5, xMin); ux <= Math.Min(MapW - 5, xMax); ux++)
            {
                if (elev[Idx(ux, uy)] <= lowE && elev[Idx(ux + 1, uy)] >= highE)
                {
                    int d = Math.Abs(ux - midX);
                    if (d < bestDist) { bestDist = d; bestX = ux; }
                }
            }
            return bestX;
        }

        private static List<StairPlacement> ResolveStairPlacements(int[] elev, TileLibrary lib)
        {
            var list = new List<StairPlacement>();

            // 1. World Tree Island South Stairs (H2 -> H1, low 2-row cliff -> 3-step 96x64!)
            int wtY = FindSouthCliffEdgeY(elev, 178, 100, 118, 2, 1);
            if (wtY > 0)
            {
                list.Add(new StairPlacement
                {
                    name = "Stairs_01_WorldTree_South_2T",
                    ux = 177, uy = wtY - 2, widthTiles = 3, heightTiles = 2,
                    isHorizontal = false, sprite = lib.stairsLow2T != null ? lib.stairsLow2T : lib.stairsSouth3T, pixelOffsetY = 0f
                });
            }

            // 2. NW Highland Trail South Stairs (H3 -> H2, 72px 3-row cliff -> 5-step 96x88 centered on a clean flat terrace!)
            int nwX = 123;
            int nwY = FindSouthCliffEdgeY(elev, nwX, 210, 245, 3, 2);
            if (nwY > 0)
            {
                list.Add(new StairPlacement
                {
                    name = "Stairs_02_NW_Highland_South_3T",
                    ux = nwX - 1, uy = nwY - 3, widthTiles = 3, heightTiles = 3,
                    isHorizontal = false, sprite = lib.stairsSouth3T, pixelOffsetY = 2f
                });
            }

            // 3. NW Inner Glade West->East Stairs (W=H2 -> E=H3 -> East-climbing 5-step 128x96!)
            int gladeUy = 227;
            int gladeX = FindEastClimbEdgeX(elev, gladeUy, 62, 86, 2, 3);
            if (gladeX > 0)
            {
                list.Add(new StairPlacement
                {
                    name = "Stairs_03_NW_Glade_EastClimb_3T",
                    ux = gladeX - 1, uy = gladeUy - 1, widthTiles = 4, heightTiles = 3,
                    isHorizontal = true, sprite = lib.stairsEast3T, pixelOffsetY = 0f
                });
            }

            // 4. NE Highland Climb Stairs (H3 -> H2, 5-step 96x88)
            int neHighX = 332;
            int neHighY = FindSouthCliffEdgeY(elev, neHighX, 240, 290, 3, 2);
            if (neHighY > 0)
            {
                list.Add(new StairPlacement
                {
                    name = "Stairs_04_NE_Highland_South_3T",
                    ux = neHighX - 1, uy = neHighY - 3, widthTiles = 3, heightTiles = 3,
                    isHorizontal = false, sprite = lib.stairsSouth3T, pixelOffsetY = 2f
                });
            }

            // 5. NE Summit Grand Stairs (H4 -> H3, 102px 4-row cliff -> 7-step Grand 96x112!)
            int neSumX = 388;
            int neSumY = FindSouthCliffEdgeY(elev, neSumX, 260, 310, 4, 3);
            if (neSumY > 0)
            {
                list.Add(new StairPlacement
                {
                    name = "Stairs_05_NE_Summit_Grand_4T",
                    ux = neSumX - 1, uy = neSumY - 4, widthTiles = 3, heightTiles = 4,
                    isHorizontal = false, sprite = lib.stairsSouth4T, pixelOffsetY = 4f
                });
            }

            Debug.Log($"[Overworld448] Snapped {list.Count} multi-directional 01A Stone Staircases onto clean architectural terraces.");
            return list;
        }

        private static void MarkBridgeAndStairMasks(
            List<BridgePlacement> bridges, List<StairPlacement> stairs,
            bool[] isBridgeWalkable, bool[] isBridgeRailingBlock, bool[] isStairWalkable)
        {
            foreach (var b in bridges)
            {
                if (!b.isVertical)
                {
                    int midY = b.y0 + b.bh / 2;
                    for (int ux = b.x0 - 1; ux <= b.x0 + b.bw; ux++)
                    {
                        if (ux < 0 || ux >= MapW) continue;
                        for (int dy = -1; dy <= 0; dy++)
                        {
                            int uy = midY + dy;
                            if (uy >= 0 && uy < MapH) isBridgeWalkable[Idx(ux, uy)] = true;
                        }
                        int railN = midY + 1, railS = midY - 2;
                        if (ux >= b.x0 + 1 && ux <= b.x0 + b.bw - 2)
                        {
                            if (railN >= 0 && railN < MapH) isBridgeRailingBlock[Idx(ux, railN)] = true;
                            if (railS >= 0 && railS < MapH) isBridgeRailingBlock[Idx(ux, railS)] = true;
                        }
                    }
                }
                else
                {
                    int midX = b.x0 + b.bw / 2;
                    for (int uy = b.y0 - 1; uy <= b.y0 + b.bh; uy++)
                    {
                        if (uy < 0 || uy >= MapH) continue;
                        for (int dx = -1; dx <= 0; dx++)
                        {
                            int ux = midX + dx;
                            if (ux >= 0 && ux < MapW) isBridgeWalkable[Idx(ux, uy)] = true;
                        }
                        int railW = midX - 2, railE = midX + 1;
                        if (uy >= b.y0 + 1 && uy <= b.y0 + b.bh - 2)
                        {
                            if (railW >= 0 && railW < MapW) isBridgeRailingBlock[Idx(railW, uy)] = true;
                            if (railE >= 0 && railE < MapW) isBridgeRailingBlock[Idx(railE, uy)] = true;
                        }
                    }
                }
            }

            foreach (var st in stairs)
            {
                int padX = st.isHorizontal ? 2 : 0;
                int padY = st.isHorizontal ? 0 : 2;
                for (int uy = st.uy - padY; uy < st.uy + st.heightTiles + padY; uy++)
                    for (int ux = st.ux - padX; ux < st.ux + st.widthTiles + padX; ux++)
                        if (ux >= 0 && ux < MapW && uy >= 0 && uy < MapH)
                            isStairWalkable[Idx(ux, uy)] = true;
            }
        }

        // =========================================================================
        // 5. POPULATE WORLD TERRAIN (DUAL-GRID 3-SHADE GRASS, CLEAN CLIFFS, 45° ISLAND, WATERFALLS!)
        // =========================================================================
        private static int ChunkIndexFor(int ux, int uy) => (uy / ChunkSize) * ChunksX + (ux / ChunkSize);

        private static void PopulateWorldTerrain(
            int[] elev, int[] surf, List<WaterfallSpec> waterfalls, TileLibrary lib,
            Tilemap[] tmWater, Tilemap[] tmWaterBanks, Tilemap[] tmGround,
            Tilemap[] tmGrassMid, Tilemap[] tmGrassDark, Tilemap[] tmDirtCutout, Tilemap[] tmMicroDetails,
            Tilemap[] tmCliffsLow, Tilemap[] tmCliffsH3, Tilemap[] tmCliffsH4, Tilemap[] tmWaterfalls,
            Tilemap[] tmCollision, Tilemap worldFarmMap,
            bool[] isBridgeWalkable, bool[] isBridgeRailingBlock, bool[] isStairWalkable)
        {
            int GetE(int x, int y) => elev[Idx(Mathf.Clamp(x, 0, MapW - 1), Mathf.Clamp(y, 0, MapH - 1))];
            int GetS(int x, int y) => surf[Idx(Mathf.Clamp(x, 0, MapW - 1), Mathf.Clamp(y, 0, MapH - 1))];

            // -----------------------------------------------------------------
            // PRE-COMPUTE STRICTLY NESTED 3-SHADE ORGANIC GRASS FIELD (IMAGE 3!)
            //   Shade 0 = Sunlit Light Meadow (base)
            //   Shade 1 = Mid-Lush Meadow (organic FBM bands & forest borders!)
            //   Shade 2 = Deep Shaded Forest Grass (strictly nested inside Shade 1!)
            // -----------------------------------------------------------------
            bool[] hasMidGrass = new bool[MapW * MapH];
            bool[] hasDarkGrass = new bool[MapW * MapH];

            for (int uy = 0; uy < MapH; uy++)
            {
                for (int ux = 0; ux < MapW; ux++)
                {
                    int i = Idx(ux, uy);
                    int e = elev[i], s = surf[i];
                    if (e <= 0 || e == 4 || s == 7 || s == 8 || s == 9) continue;

                    // Multi-octave organic FBM field biased by forest biome (s == 3) & highlands (e == 3)
                    double n = Fbm(ux, uy, 404);
                    double bias = 0.0;
                    if (s == 3) bias += 0.24;     // Woodland borders & mountain slopes lean lush/deep
                    if (e == 3) bias += 0.14;     // H3 highlands richer green
                    if (s == 5) bias -= 0.12;     // Wildflower meadows lean sunlit light
                    if (ux >= 58 && ux <= 98 && uy >= 92 && uy <= 130) bias -= 0.16; // Keep Starter Farm yard sunny!

                    double val = n + bias;
                    if (val >= 0.515) hasMidGrass[i] = true;
                    if (val >= 0.655) hasDarkGrass[i] = true;
                }
            }

            // Smooth 1-tile noise spikes in Mid & Dark grass masks so every blob is plump & organic (ZERO stray 1px dots!)
            void SmoothBoolMask(bool[] mask, int passes)
            {
                bool[] tmp = new bool[mask.Length];
                for (int p = 0; p < passes; p++)
                {
                    Array.Copy(mask, tmp, mask.Length);
                    for (int uy = 1; uy < MapH - 1; uy++)
                        for (int ux = 1; ux < MapW - 1; ux++)
                        {
                            int cnt = 0;
                            for (int dy = -1; dy <= 1; dy++)
                                for (int dx = -1; dx <= 1; dx++)
                                    if (mask[Idx(ux + dx, uy + dy)]) cnt++;
                            tmp[Idx(ux, uy)] = mask[Idx(ux, uy)] ? (cnt >= 4) : (cnt >= 6);
                        }
                    Array.Copy(tmp, mask, mask.Length);
                }
            }
            SmoothBoolMask(hasMidGrass, 2);
            SmoothBoolMask(hasDarkGrass, 2);

            // Enforce strict nesting: Dark ONLY where Mid covers a 3x3 neighborhood (smooth Light -> Mid -> Dark gradient!)
            // Also keep a 1-tile sunlit buffer right on cliff South lip edges so H3 grass lips blend cleanly!
            for (int uy = 1; uy < MapH - 1; uy++)
            {
                for (int ux = 1; ux < MapW - 1; ux++)
                {
                    int i = Idx(ux, uy);
                    int e = elev[i];
                    if (e <= 0 || e == 4 || surf[i] == 4 || surf[i] == 7 || surf[i] == 8 || surf[i] == 9)
                    {
                        hasMidGrass[i] = false;
                        hasDarkGrass[i] = false;
                        continue;
                    }
                    // Keep cliff rims & water edges clean sunlit so Dual-Grid grass NEVER spills past cliffs/islands into water!
                    if (GetE(ux, uy - 1) != e || GetE(ux, uy + 1) != e || GetE(ux - 1, uy) != e || GetE(ux + 1, uy) != e)
                    {
                        hasDarkGrass[i] = false;
                        if (e == 1 || GetE(ux, uy - 1) == 0 || GetE(ux, uy + 1) == 0 || GetE(ux - 1, uy) == 0 || GetE(ux + 1, uy) == 0)
                            hasMidGrass[i] = false;
                    }

                    if (hasDarkGrass[i])
                    {
                        bool midAround = hasMidGrass[Idx(ux - 1, uy)] && hasMidGrass[Idx(ux + 1, uy)]
                                      && hasMidGrass[Idx(ux, uy - 1)] && hasMidGrass[Idx(ux, uy + 1)];
                        if (!midAround) hasDarkGrass[i] = false;
                    }
                }
            }

            bool[] isCliffSolid = new bool[MapW * MapH];

            // --- PASS A: WATER, 90°+45° ROCKY BANKS, 3-SHADE ORGANIC GRASS, CURVED DIRT CUTOUTS & MICRO-TUFTS ---
            for (int uy = 0; uy < MapH; uy++)
            {
                for (int ux = 0; ux < MapW; ux++)
                {
                    int i = Idx(ux, uy);
                    int e = elev[i], s = surf[i];
                    int cIdx = ChunkIndexFor(ux, uy);
                    var cell = new Vector3Int(ux, uy, 0);

                    // 1. Animated 4-Frame Sapphire Water Fill
                    bool nearWater = (e == 0)
                        || GetE(ux - 1, uy) == 0 || GetE(ux + 1, uy) == 0
                        || GetE(ux, uy - 1) == 0 || GetE(ux, uy + 1) == 0;
                    if (nearWater)
                    {
                        int wc = 2 + (Hash2(ux, uy, 13) & 1);
                        int wr = 2 + (Hash2(ux, uy, 29) & 1);
                        tmWater[cIdx].SetTile(cell, lib.waterAnim[(wc, wr)]);
                    }

                    // 2. Animated 4-Frame Rocky River & Lake Banks (BOTH 90° AND 45° Diagonal Shorelines!)
                    if (e == 0 && s != 13 && s != 14)
                    {
                        bool lN = GetE(ux, uy + 1) >= 2;
                        bool lS = GetE(ux, uy - 1) >= 2;
                        bool lW = GetE(ux - 1, uy) >= 2;
                        bool lE = GetE(ux + 1, uy) >= 2;

                        AnimatedTile bankTile = null;
                        // Use authentic 45° diagonal rocky riverbanks (c=7..13) on curved bends!
                        if (lN && lW)      bankTile = lib.waterAnim[(8, 1)];
                        else if (lN && lE) bankTile = lib.waterAnim[(12, 1)];
                        else if (lS && lW) bankTile = lib.waterAnim[(8, 4)];
                        else if (lS && lE) bankTile = lib.waterAnim[(12, 4)];
                        else if (lN)       bankTile = lib.waterAnim[(2 + (ux & 1), 1)];
                        else if (lS)       bankTile = lib.waterAnim[(2 + (ux & 1), 4)];
                        else if (lW)       bankTile = lib.waterAnim[(1, 2 + (uy & 1))];
                        else if (lE)       bankTile = lib.waterAnim[(4, 2 + (uy & 1))];

                        if (bankTile != null)
                        {
                            tmWaterBanks[cIdx].SetTile(cell, bankTile);

                            if (lN && uy + 1 < MapH && GetE(ux, uy + 1) >= 2)
                            {
                                var topCell = new Vector3Int(ux, uy + 1, 0);
                                int tcIdx = ChunkIndexFor(ux, uy + 1);
                                int lipCol = (lW ? 1 : (lE ? 4 : (2 + (ux & 1))));
                                tmWaterBanks[tcIdx].SetTile(topCell, lib.waterAnim[(lipCol, 0)]);
                            }

                            // Feathered grass blades hugging the outer sandy rim of rocky riverbanks (like PREVIEW_28!)
                            if (!isBridgeWalkable[i])
                            {
                                Tile bankLip = null;
                                if (lN && !lW && !lE)      bankLip = lib.grass[(7 + (ux & 1), 4)];
                                else if (lS && !lW && !lE) bankLip = lib.grass[(7 + (ux & 1), 7)];
                                else if (lW && !lN && !lS) bankLip = lib.grass[(6, 5 + (uy & 1))];
                                else if (lE && !lN && !lS) bankLip = lib.grass[(9, 5 + (uy & 1))];
                                if (bankLip != null) tmMicroDetails[cIdx].SetTile(cell, bankLip);
                            }
                        }
                    }

                    // 3. Base Land Ground (Always sunlit grass underneath dirt paths so Dual-Grid Dirt curves cleanly over grass!)
                    if (e >= 1)
                    {
                        bool isDirt = (s == 4 || isStairWalkable[i]);
                        Tile baseTile;
                        if (s == 7 || s == 8) // H4 Summit Limestone OR World Tree Cobble Sanctuary
                        {
                            baseTile = lib.cliffDirt[(2 + (Hash2(ux, uy, 41) & 1), 2 + (Hash2(ux, uy, 43) & 1))];
                        }
                        else
                        {
                            int h = Hash2(ux, uy, 17) % 28;
                            if (h == 0 && !hasMidGrass[i] && !isDirt)
                                baseTile = lib.grass[(11 + (Hash2(ux, uy, 23) & 1), 1)];
                            else
                                baseTile = lib.grass[(1 + (Hash2(ux, uy, 19) & 1), 1 + (Hash2(ux, uy, 31) & 1))];
                        }
                        tmGround[cIdx].SetTile(cell, baseTile);

                        // MICRO-DETAILS: Grass Tufts, Tiny White/Buttercup Blossoms & Pebbles (LIKE IMAGE 2 & IMAGE 3!)
                        if (isDirt && !isStairWalkable[i])
                        {
                            if (Hash2(ux, uy, 599) % 100 < 5)
                                if (lib.tufts.TryGetValue((4 + (Hash2(ux, uy, 601) % 4), 1), out var peb))
                                    tmMicroDetails[cIdx].SetTile(cell, peb);
                        }
                        else if (s != 7 && s != 8 && s != 9)
                        {
                            int mh = Hash2(ux, uy, 557) % 100;
                            if (s == 5 && mh < 18) // Organic wildflower meadow sprigs
                            {
                                int fRowBase = (Hash2(ux, uy, 563) % 3 == 0) ? 5 : 0;
                                int fc = Hash2(ux, uy, 569) % 8;
                                if (lib.flowers.TryGetValue((fc, fRowBase + 4), out var fl))
                                    tmMicroDetails[cIdx].SetTile(cell, fl);
                            }
                            else if (mh < 14) // Crisp little grass blade tufts (dark/lush like Image 3!)
                            {
                                int tc = (hasMidGrass[i] || hasDarkGrass[i]) ? (4 + (Hash2(ux, uy, 571) % 4)) : (Hash2(ux, uy, 571) % 4);
                                if (lib.tufts.TryGetValue((tc, 0), out var tuft))
                                    tmMicroDetails[cIdx].SetTile(cell, tuft);
                            }
                            else if (mh == 15 || mh == 16) // Delicate tiny white/buttercup ground flowers (Image 2!)
                            {
                                int fc = Hash2(ux, uy, 577) % 4;
                                if (lib.tufts.TryGetValue((fc, 1), out var tinyFl))
                                    tmMicroDetails[cIdx].SetTile(cell, tinyFl);
                            }
                            else if (mh == 17) // Tiny subtle 01A pebble accent
                            {
                                int pc = 4 + (Hash2(ux, uy, 587) % 4);
                                if (lib.tufts.TryGetValue((pc, 1), out var peb))
                                    tmMicroDetails[cIdx].SetTile(cell, peb);
                            }
                        }

                        // Stardew-Valley Seamless Starter Farm Soil (Dry + Wet showcase!)
                        if (s == 9)
                        {
                            bool inPlotA = (ux >= 66 && ux <= 81 && uy >= 105 && uy <= 113);
                            bool inPlotB = (ux >= 66 && ux <= 81 && uy >= 97 && uy <= 102);
                            if (inPlotA || inPlotB)
                            {
                                bool wetDemo = inPlotA && ux >= 78;
                                worldFarmMap.SetTile(cell, wetDemo ? (TileBase)lib.soilWet : lib.soilDry);
                            }
                        }
                    }
                }
            }

            // --- PASS A2: TRUE 16-TILE DUAL-GRID MARCHING SQUARES FOR 3-SHADE ORGANIC GRASS & CURVED DIRT CLEARINGS! ---
            // Local offset (-0.5, -0.5): Dual cell (dx, dy) sits at the corner shared by terrain cells:
            //   NW = (dx - 1, dy), NE = (dx, dy), SW = (dx - 1, dy - 1), SE = (dx, dy - 1)
            // -> MATHEMATICALLY ZERO SQUARE CORNERS, ZERO NOTCHES, 100% ORGANIC CURVES LIKE REFERENCE IMAGE 3!
            bool[] hasDirtGrid = new bool[MapW * MapH];
            for (int uy = 0; uy < MapH; uy++)
                for (int ux = 0; ux < MapW; ux++)
                {
                    int i = Idx(ux, uy);
                    hasDirtGrid[i] = (elev[i] >= 1 && (surf[i] == 4 || isStairWalkable[i]));
                }

            void RenderDualGridLayer(bool[] maskGrid, Tile[] dualTiles, Tilemap[] dstMaps)
            {
                bool Sample(int x, int y)
                {
                    if (x < 0 || x >= MapW || y < 0 || y >= MapH) return false;
                    return maskGrid[Idx(x, y)];
                }

                for (int dy = 0; dy <= MapH; dy++)
                {
                    int cy = Mathf.Clamp(dy / ChunkSize, 0, ChunksY - 1);
                    for (int dx = 0; dx <= MapW; dx++)
                    {
                        int m = 0;
                        if (Sample(dx - 1, dy    )) m |= 1; // NW
                        if (Sample(dx,     dy    )) m |= 2; // NE
                        if (Sample(dx - 1, dy - 1)) m |= 4; // SW
                        if (Sample(dx,     dy - 1)) m |= 8; // SE
                        if (m == 0) continue;

                        int cx = Mathf.Clamp(dx / ChunkSize, 0, ChunksX - 1);
                        int cIdx = cy * ChunksX + cx;
                        if (dualTiles[m] != null)
                            dstMaps[cIdx].SetTile(new Vector3Int(dx, dy, 0), dualTiles[m]);
                    }
                }
            }

            RenderDualGridLayer(hasMidGrass, lib.dualGrassMid, tmGrassMid);
            RenderDualGridLayer(hasDarkGrass, lib.dualGrassDark, tmGrassDark);
            RenderDualGridLayer(hasDirtGrid, lib.dualDirt, tmDirtCutout);

            // --- PASS B: ARCHITECTURAL CLIFFS (45° OCTAGONAL ISLAND + CLEAN 72px H3 & 102px H4 TERRACES!) ---

            // B1. Octagonal 45-degree 2-Row Low Cliff Renderer for World Tree Island (H1 -> H0 & H2 -> H1)!
            void RenderOctagonalLowCliff(int tierElev, Dictionary<(int, int), Tile> sheet, bool onlyWhereBelowPositive)
            {
                bool Has(int x, int y) => GetE(x, y) >= tierElev;

                for (int uy = MapH - 2; uy >= 1; uy--)
                {
                    for (int ux = 1; ux < MapW - 1; ux++)
                    {
                        if (!Has(ux, uy)) continue;
                        bool hN = Has(ux, uy + 1), hS = Has(ux, uy - 1);
                        bool hW = Has(ux - 1, uy), hE = Has(ux + 1, uy);
                        if (hN && hS && hW && hE) continue;

                        int cIdx = ChunkIndexFor(ux, uy);

                        // For H1->H0 water island: clear tmGround under 45° bevel so Sapphire water shows cleanly!
                        // For H2->H1 cobble inner island: put H1 sunlit grass underneath the 45° cobble bevel (ZERO water leak)!
                        void SetBevelBacking(int bx, int by)
                        {
                            int bcIdx = ChunkIndexFor(bx, by);
                            if (onlyWhereBelowPositive)
                                tmGround[bcIdx].SetTile(new Vector3Int(bx, by, 0), lib.grass[(1 + (bx & 1), 1 + (by & 1))]);
                            else
                                tmGround[bcIdx].SetTile(new Vector3Int(bx, by, 0), null);
                        }

                        // North flat rim & 45° NW / NE beveled top edges (zoom_cliff_45_low!)
                        if (!hN && !hW && hS && hE) // 45° NW bevel!
                        {
                            SetBevelBacking(ux, uy);
                            tmCliffsLow[cIdx].SetTile(new Vector3Int(ux, uy, 0), sheet[(8, 1)]);
                        }
                        else if (!hN && !hE && hS && hW) // 45° NE bevel!
                        {
                            SetBevelBacking(ux, uy);
                            tmCliffsLow[cIdx].SetTile(new Vector3Int(ux, uy, 0), sheet[(12, 1)]);
                        }
                        else if (!hN && hW && hE) // Flat N rim
                        {
                            tmCliffsLow[cIdx].SetTile(new Vector3Int(ux, uy, 0), sheet[(1 + (ux % 4), 0)]);
                        }
                        else if (!hW && hN && hS) // Flat W rim
                        {
                            tmCliffsLow[cIdx].SetTile(new Vector3Int(ux, uy, 0), sheet[(0, 1 + (uy % 3))]);
                        }
                        else if (!hE && hN && hS) // Flat E rim
                        {
                            tmCliffsLow[cIdx].SetTile(new Vector3Int(ux, uy, 0), sheet[(5, 1 + (uy % 3))]);
                        }

                        // South flat face & 45° SW / SE beveled 2-row rocky cliff drops!
                        if (!hS)
                        {
                            int belowE = GetE(ux, uy - 1);
                            if (onlyWhereBelowPositive && belowE <= 0) continue;

                            if (!hW && hN && hE) // 45° SW diagonal cliff drop!
                            {
                                SetBevelBacking(ux, uy);
                                tmCliffsLow[cIdx].SetTile(new Vector3Int(ux, uy, 0), sheet[(7, 3)]);
                                if (uy - 1 >= 0 && !isBridgeWalkable[Idx(ux, uy - 1)])
                                {
                                    tmCliffsLow[ChunkIndexFor(ux, uy - 1)].SetTile(new Vector3Int(ux, uy - 1, 0), sheet[(7, 4)]);
                                    isCliffSolid[Idx(ux, uy - 1)] = true;
                                }
                            }
                            else if (!hE && hN && hW) // 45° SE diagonal cliff drop!
                            {
                                SetBevelBacking(ux, uy);
                                tmCliffsLow[cIdx].SetTile(new Vector3Int(ux, uy, 0), sheet[(13, 3)]);
                                if (uy - 1 >= 0 && !isBridgeWalkable[Idx(ux, uy - 1)])
                                {
                                    tmCliffsLow[ChunkIndexFor(ux, uy - 1)].SetTile(new Vector3Int(ux, uy - 1, 0), sheet[(13, 4)]);
                                    isCliffSolid[Idx(ux, uy - 1)] = true;
                                }
                            }
                            else // Clean straight 2-row South rocky cliff face!
                            {
                                int col = !hW ? 0 : (!hE ? 5 : (1 + ((ux + 1) % 4)));
                                for (int i = 0; i < 2; i++)
                                {
                                    int ty = uy - 1 - i;
                                    if (ty < 0 || isBridgeWalkable[Idx(ux, ty)] || GetE(ux, ty) >= tierElev) break;
                                    tmCliffsLow[ChunkIndexFor(ux, ty)].SetTile(new Vector3Int(ux, ty, 0), sheet[(col, 4 + i)]);
                                    isCliffSolid[Idx(ux, ty)] = true;
                                }
                            }
                        }
                    }
                }
            }

            // World Tree Island Outer H1 Ring (45° Octagonal Grass Cliff) & Inner H2 Sanctuary (45° Octagonal Cobble Cliff)!
            RenderOctagonalLowCliff(1, lib.cliffGrass, onlyWhereBelowPositive: false);
            RenderOctagonalLowCliff(2, lib.cliffDirt, onlyWhereBelowPositive: true);

            // B2. Clean Stepped Architectural Tall Cliffs (H3 = 72px 3-row R17+R21+R22; H4 = 102px 4-row R17+R20+R21+R22)!
            void RenderSteppedTallCliff(int tierElev, int[] faceRows, Dictionary<(int, int), Tile> sheet, Tilemap[] dstMaps)
            {
                bool Has(int x, int y) => GetE(x, y) >= tierElev;

                // Iterate TOP-DOWN (North -> South) so upper terrace cliff drops claim tiles cleanly!
                for (int uy = MapH - 2; uy >= 1; uy--)
                {
                    for (int ux = 1; ux < MapW - 1; ux++)
                    {
                        if (!Has(ux, uy)) continue;
                        bool hN = Has(ux, uy + 1), hS = Has(ux, uy - 1);
                        bool hW = Has(ux - 1, uy), hE = Has(ux + 1, uy);
                        int cIdx = ChunkIndexFor(ux, uy);

                        // 1. North Back-Rim
                        if (!hN && !isCliffSolid[Idx(ux, uy)])
                        {
                            int col = !hW ? 0 : (!hE ? 5 : (1 + ((ux + 1) % 4)));
                            if (sheet.TryGetValue((col, 12), out var t))
                                dstMaps[cIdx].SetTile(new Vector3Int(ux, uy, 0), t);
                        }
                        // 2. Clean Vertical West & East Side Walls of Headlands
                        else if ((!hW || !hE) && hS && !isCliffSolid[Idx(ux, uy)])
                        {
                            int col = !hW ? 0 : 5;
                            if (sheet.TryGetValue((col, 13 + (uy % 4)), out var t))
                                dstMaps[cIdx].SetTile(new Vector3Int(ux, uy, 0), t);
                        }

                        // 3. Bold Uninterrupted South Cliff Wall (3 rows = 72px OR 4 rows = 102px!)
                        if (!hS)
                        {
                            if (GetS(ux, uy - 1) == 13 || GetS(ux, uy - 1) == 14) continue;

                            // Exact PREVIEW_28 headland corners: col 0 on West corner, col 5 on East corner, col 1..4 continuous wall!
                            int col = !hW ? 0 : (!hE ? 5 : (1 + ((ux + 1) % 4)));
                            for (int i = 0; i < faceRows.Length; i++)
                            {
                                int ty = uy - 1 - i;
                                if (ty < 0 || isBridgeWalkable[Idx(ux, ty)] || GetE(ux, ty) >= tierElev) break;

                                int fcIdx = ChunkIndexFor(ux, ty);
                                // If another taller headland already placed a solid face here, keep the projecting wall clean!
                                if (dstMaps[fcIdx].HasTile(new Vector3Int(ux, ty, 0)) && (col == 0 || col == 5)) continue;

                                if (sheet.TryGetValue((col, faceRows[i]), out var ft))
                                {
                                    dstMaps[fcIdx].SetTile(new Vector3Int(ux, ty, 0), ft);
                                    isCliffSolid[Idx(ux, ty)] = true;
                                }
                            }
                        }
                    }
                }
            }

            RenderSteppedTallCliff(3, new[] { 17, 21, 22 }, lib.cliffGrass, tmCliffsH3);
            RenderSteppedTallCliff(4, new[] { 17, 20, 21, 22 }, lib.cliffDirt, tmCliffsH4);

            // --- PASS C: PICTURESQUE 3-TILE-WIDE ANIMATED 4-FRAME WATERFALLS (EXACT PREVIEW_28 PROPORTION!) ---
            foreach (var wf in waterfalls)
            {
                int x0 = wf.cx - wf.width / 2;
                int x1 = x0 + wf.width - 1;
                int uyBot = wf.uyTop - (wf.height - 1);

                for (int uy = uyBot; uy <= wf.uyTop; uy++)
                {
                    for (int ux = x0; ux <= x1; ux++)
                    {
                        if (ux < 0 || ux >= MapW || uy < 0 || uy >= MapH) continue;
                        int fcIdx = ChunkIndexFor(ux, uy);
                        var cell = new Vector3Int(ux, uy, 0);

                        if (wf.isLowWeir)
                        {
                            if (uy == wf.uyTop)
                            {
                                int wc = (ux == x0) ? 3 : ((ux == x1) ? 5 : 4);
                                tmWaterfalls[fcIdx].SetTile(cell, lib.waterAnim[(wc, 6)]);
                            }
                            else
                            {
                                int wc = (ux == x0) ? 0 : ((ux == x1) ? 2 : 1);
                                tmWaterfalls[fcIdx].SetTile(cell, lib.waterAnim[(wc, 8)]);
                            }
                        }
                        else
                        {
                            // Exact 3-tile waterfall (col 0 = Left rock cheek + splash, col 1 = cascading center, col 2 = Right rock cheek!)
                            // Plus row 6 crest on top, row 7 middle cascade, row 8 whitewater plunge pool!
                            int wc = (ux == x0) ? 0 : ((ux == x1) ? 2 : 1);
                            int wr = (uy == wf.uyTop) ? 6 : ((uy == uyBot) ? 8 : 7);
                            tmWaterfalls[fcIdx].SetTile(cell, lib.waterAnim[(wc, wr)]);
                        }
                    }
                }

                // Add crisp upper crest ripple row right above tall waterfall lip (matching PREVIEW_28!)
                if (!wf.isLowWeir && wf.uyTop + 1 < MapH)
                {
                    int uyCrest = wf.uyTop + 1;
                    for (int ux = x0; ux <= x1; ux++)
                    {
                        int wc = (ux == x0) ? 3 : ((ux == x1) ? 5 : 4);
                        tmWaterfalls[ChunkIndexFor(ux, uyCrest)].SetTile(new Vector3Int(ux, uyCrest, 0), lib.waterAnim[(wc, 6)]);
                    }
                }
            }

            // --- PASS D: WALKABILITY & COMPOSITE COLLIDER 2D PER CHUNK ---
            for (int uy = 0; uy < MapH; uy++)
            {
                for (int ux = 0; ux < MapW; ux++)
                {
                    int i = Idx(ux, uy);
                    if (isBridgeWalkable[i] || isStairWalkable[i]) continue;

                    int e = elev[i];
                    bool block = false;

                    if (e == 0 || isBridgeRailingBlock[i] || isCliffSolid[i]) block = true;
                    else if (GetE(ux, uy + 1) < e || GetE(ux - 1, uy) < e || GetE(ux + 1, uy) < e) block = true;
                    if (ux == 0 || ux == MapW - 1 || uy == 0 || uy == MapH - 1) block = true;

                    if (block)
                        tmCollision[ChunkIndexFor(ux, uy)].SetTile(new Vector3Int(ux, uy, 0), lib.colliderTile);
                }
            }
        }

        // =========================================================================
        // 7. PLACE MULTI-DIRECTIONAL STAIRS & GRACEFUL MODULAR BRIDGES
        // =========================================================================
        private static void PlaceStaircases(List<StairPlacement> stairs, Transform[] chunkPropsRoot, Material mat)
        {
            foreach (var st in stairs)
            {
                if (st.sprite == null) continue;
                int cIdx = ChunkIndexFor(Mathf.Clamp(st.ux, 0, MapW - 1), Mathf.Clamp(st.uy, 0, MapH - 1));
                var go = new GameObject(st.name);
                go.transform.SetParent(chunkPropsRoot[cIdx], false);
                go.transform.position = new Vector3(st.ux, st.uy + st.pixelOffsetY / PPU, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = st.sprite;
                sr.sortingLayerName = "Cliffs";
                sr.sortingOrder = 40;
                if (mat != null) sr.sharedMaterial = mat;
            }
        }

        private static void PlaceBridges(List<BridgePlacement> bridges, TileLibrary lib, Transform[] chunkPropsRoot, Material mat)
        {
            void SpawnPart(Transform parent, string partName, Sprite sp, float x, float y, string sortLayer, int sortOrder)
            {
                if (sp == null) return;
                var go = new GameObject(partName);
                go.transform.SetParent(parent, false);
                go.transform.position = new Vector3(x, y, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sp;
                sr.sortingLayerName = sortLayer;
                sr.sortingOrder = sortOrder;
                if (mat != null) sr.sharedMaterial = mat;
            }

            foreach (var b in bridges)
            {
                int midX = Mathf.Clamp(b.x0 + b.bw / 2, 0, MapW - 1);
                int midY = Mathf.Clamp(b.y0 + b.bh / 2, 0, MapH - 1);
                int cIdx = ChunkIndexFor(midX, midY);

                var bRoot = new GameObject(b.name);
                bRoot.transform.SetParent(chunkPropsRoot[cIdx], false);

                if (b.isArch && !b.isVertical)
                {
                    float yBase = midY - 2f;
                    int midCount = Math.Max(0, b.bw - 4);

                    SpawnPart(bRoot.transform, "Arch_W_Base", lib.archHorWBase, b.x0, yBase, "Bridges", 0);
                    SpawnPart(bRoot.transform, "Arch_W_Above", lib.archHorWAbove, b.x0, yBase, "Overhead", 0);

                    for (int i = 0; i < midCount; i++)
                    {
                        bool pillar = (midCount >= 4 && i == midCount / 2);
                        Sprite baseSp = pillar ? lib.archHorMidPillarBase : lib.archHorMidBase;
                        SpawnPart(bRoot.transform, $"Arch_Mid_{i}_Base", baseSp, b.x0 + 2 + i, yBase, "Bridges", 0);
                        SpawnPart(bRoot.transform, $"Arch_Mid_{i}_Above", lib.archHorMidAbove, b.x0 + 2 + i, yBase, "Overhead", 0);
                    }

                    SpawnPart(bRoot.transform, "Arch_E_Base", lib.archHorEBase, b.x0 + 2 + midCount, yBase, "Bridges", 0);
                    SpawnPart(bRoot.transform, "Arch_E_Above", lib.archHorEAbove, b.x0 + 2 + midCount, yBase, "Overhead", 0);
                }
                else if (!b.isVertical)
                {
                    float yMid = midY - 2f;
                    float yEnd = yMid - 1f;
                    int midCount = Math.Max(0, b.bw - 4);

                    SpawnPart(bRoot.transform, "Plank_W", lib.plankHorW, b.x0, yEnd, "Bridges", 0);
                    SpawnPart(bRoot.transform, "PlankRail_W", lib.plankRailHorW, b.x0, yMid, "Overhead", 0);

                    for (int i = 0; i < midCount; i++)
                    {
                        int v = i % 6;
                        SpawnPart(bRoot.transform, $"Plank_Mid_{i}", lib.plankHorMid[v], b.x0 + 2 + i, yMid, "Bridges", 0);
                        SpawnPart(bRoot.transform, $"PlankRail_Mid_{i}", lib.plankRailHorMid[v], b.x0 + 2 + i, yMid, "Overhead", 0);
                    }

                    SpawnPart(bRoot.transform, "Plank_E", lib.plankHorE, b.x0 + 2 + midCount, yEnd, "Bridges", 0);
                    SpawnPart(bRoot.transform, "PlankRail_E", lib.plankRailHorE, b.x0 + 2 + midCount, yMid, "Overhead", 0);
                }
                else
                {
                    float xLeft = midX - 2f;
                    int midCount = Math.Max(0, b.bh - 4);

                    SpawnPart(bRoot.transform, "Vert_Bot", lib.plankVertBot, xLeft, b.y0, "Bridges", 0);
                    for (int i = 0; i < midCount; i++)
                        SpawnPart(bRoot.transform, $"Vert_Mid_{i}", lib.plankVertMid[i % 6], xLeft, b.y0 + 2 + i, "Bridges", 0);
                    SpawnPart(bRoot.transform, "Vert_Top", lib.plankVertTop, xLeft, b.y0 + 2 + midCount, "Bridges", 0);
                }
            }
        }

        // =========================================================================
        // 8. PLAYER SPAWN & HELPERS
        // =========================================================================
        private static GameObject SpawnChiTham(
            Vector3 spawnPos, Material mat, Tilemap worldFarmMap, TileLibrary lib, Texture2D maskTex)
        {
            var go = new GameObject("Player_ChiTham");
            go.transform.position = spawnPos;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = "Objects";
            sr.sortingOrder = 10;
            if (mat != null) sr.sharedMaterial = mat;

            Sprite[] walkSprites = AssetDatabase.LoadAllAssetsAtPath(CharPath)
                .OfType<Sprite>()
                .OrderByDescending(s => Mathf.RoundToInt(s.rect.y))
                .ThenBy(s => Mathf.RoundToInt(s.rect.x))
                .ToArray();
            if (walkSprites.Length > 0) sr.sprite = walkSprites[0];

            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.55f, 0.35f);
            col.offset = new Vector2(0f, 0.18f);

            var ctrl = go.AddComponent<PlayerController2D>();
            ctrl.SetupReferences(sr, walkSprites, null, null, null);

            var farmInteractor = go.AddComponent<ChunkedFarmSoilInteractor>();
            farmInteractor.Configure(worldFarmMap, lib.soilDry, lib.soilWet, maskTex);

            return go;
        }

        private static Tilemap CreateTilemapChild(Transform parent, string name, string sortingLayer, int sortingOrder, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tm = go.AddComponent<Tilemap>();
            var tr = go.AddComponent<TilemapRenderer>();
            tr.sortingLayerName = sortingLayer;
            tr.sortingOrder = sortingOrder;
            tr.mode = TilemapRenderer.Mode.Chunk;
            if (mat != null) tr.sharedMaterial = mat;
            return tm;
        }

        private static Tilemap CreateCollisionTilemapChild(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tm = go.AddComponent<Tilemap>();
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;
            var tc = go.AddComponent<TilemapCollider2D>();
            tc.compositeOperation = Collider2D.CompositeOperation.Merge;
            var cc = go.AddComponent<CompositeCollider2D>();
            cc.geometryType = CompositeCollider2D.GeometryType.Polygons;
            cc.generationType = CompositeCollider2D.GenerationType.Manual;
            return tm;
        }

        private static Material FindDefaultSpriteLitMaterial()
        {
            var guid = AssetDatabase.FindAssets("Sprite-Lit-Default t:Material").FirstOrDefault();
            if (!string.IsNullOrEmpty(guid))
                return AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
            if (sh != null)
            {
                string matPath = "Assets/_Project/Data/Overworld_448x320/MAT_Overworld_SpriteLit2D.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, matPath); }
                return mat;
            }
            return null;
        }

        private static void EnsureFolders()
        {
            foreach (var f in new[] { "Assets/_Project/Data/Overworld_448x320", GeneratedTileDir, PaletteDir, "Assets/_Project/Scenes" })
                if (!Directory.Exists(f)) Directory.CreateDirectory(f);
            AssetDatabase.Refresh();
        }

        // =========================================================================
        // 9. CLI VERIFICATION SCREENSHOTS (6 FOCUSED SHOTS FOR STRICT ART REVIEW!)
        // =========================================================================
        private static void CaptureVerificationShots(
            Camera cam, PixelPerfectCamera ppCam, ChunkStreamingController streamer, GameObject player, string outDir)
        {
            bool prevPP = ppCam.enabled;
            ppCam.enabled = false;
            Vector3 origCamPos = cam.transform.position;
            float origOrtho = cam.orthographicSize;
            Vector3 origPlayerPos = player.transform.position;

            void Snap(string fileName, float x, float y, float ortho, int resW, int resH, bool movePlayer)
            {
                if (movePlayer) player.transform.position = new Vector3(x, y - 0.5f, 0f);
                cam.transform.position = new Vector3(x, y, -10f);
                cam.orthographicSize = ortho;
                streamer.RefreshActiveChunks(force: true);

                var rt = new RenderTexture(resW, resH, 24, RenderTextureFormat.ARGB32);
                rt.filterMode = FilterMode.Point;
                cam.targetTexture = rt;
                cam.Render();

                RenderTexture.active = rt;
                var tex = new Texture2D(resW, resH, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, resW, resH), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(outDir, fileName), tex.EncodeToPNG());

                cam.targetTexture = null;
                RenderTexture.active = null;
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
                Debug.Log("[Overworld448] Captured " + Path.Combine(outDir, fileName));
            }

            // 1. Starter Farm + Seamless Stardew Soil (Dry+Wet) + 3-Shade Grass + Chi Tham!
            Snap("UNITY_SHOT_01_StarterFarm_SeamlessSoil.png", 78f, 111f, 8.5f, 1280, 720, movePlayer: true);

            // 2. Octagonal 45° World Tree 2-Tier Island + Plank Bridges + South Stairs!
            Snap("UNITY_SHOT_02_WorldTreeIsland_Bridges.png", 178f, 117f, 17f, 1280, 720, movePlayer: false);

            // 3. NW 3-Tile Waterfall + Graceful 10-Tile Wooden Arch Bridge + Stepped 72px H3 Cliff + 5-step Stairs!
            Snap("UNITY_SHOT_03_NW_Waterfall_ArchBridge_72pxCliff.png", 112f, 230f, 13f, 1280, 720, movePlayer: false);

            // 4. Organic 3-Shade Layered Meadow + Sunlit Sand Clearing + Micro-Tufts (Direct Reference Image 3 Comparison!)
            Snap("UNITY_SHOT_04_Organic3ShadeGrass_Clearing.png", 298f, 124f, 13f, 1280, 720, movePlayer: false);

            // 5. NW Stepped 102px H4 Cliff + Inner Glade East-Climbing Stairs!
            Snap("UNITY_SHOT_05_NW_Glade_EastStairs_102pxCliff.png", 78f, 232f, 13f, 1280, 720, movePlayer: false);

            // 6. Full 448 x 320 World Overview!
            Snap("UNITY_SHOT_06_FullMap_448x320_Overview.png", MapW * 0.5f, MapH * 0.5f, MapH * 0.5f, 1792, 1280, movePlayer: false);

            player.transform.position = origPlayerPos;
            cam.transform.position = origCamPos;
            cam.orthographicSize = origOrtho;
            ppCam.enabled = prevPP;
            streamer.RefreshActiveChunks(force: true);
        }
    }
}
