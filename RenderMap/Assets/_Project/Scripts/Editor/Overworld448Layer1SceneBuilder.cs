#pragma warning disable 0618
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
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
    /// Official Unity 6 URP 2D Scene Builder for the Approved Overworld 448 x 320 Layer-1 Base (Plains) Map.
    /// Reads the exact compiled Layer-1 binary bundle (Layer1_448x320_UnityBundle.bytes) & water SDF map
    /// (TEX_Layer1_WaterData_1792x1280.png), assembling 7 x 5 = 35 streamed 64x64 chunks with:
    ///   - V1 Sunlit Valley Earth (#C28E44) via world-space non-repeating SH_Layer1EarthV1_URP shader
    ///   - W-B Crystal Turquoise animated water via world-space SH_Layer1WaterWB_URP + 4-frame AnimatedTiles
    ///   - User's 100% original untouched grass pack + Valley Grass-Lip shores/islets + subtle 1-2px edge shadow
    ///   - Bridge-abutment bevel masking (granite rocks & water always crisp above 45° grass bevels)
    ///   - 10 modular wooden bridges with soft cast shadows on water & Overhead southern railings
    ///   - Animated 4-frame W-B WaterRocks, paired Granite boulders + shadows, set-pieces, flora & playable Chi Tham!
    /// </summary>
    public static class Overworld448Layer1SceneBuilder
    {
        private const int PPU = 32;
        private const int MapW = 448;
        private const int MapH = 320;
        private const int ChunkSize = 64;
        private const int ChunksX = MapW / ChunkSize; // 7
        private const int ChunksY = MapH / ChunkSize; // 5

        private const string PackRoot = "Assets/_Project/Art/Tilesets/Overworld_01A_32px";
        private const string TilesRoot = PackRoot + "/01_Tiles";
        private const string BridgesRoot = PackRoot + "/03_Bridges";
        private const string RocksRoot = PackRoot + "/04_Rocks_And_Cliffs";
        private const string PlantsRoot = PackRoot + "/05_Plants_Flowers_Mushrooms";
        private const string SetPiecesRoot = PackRoot + "/06_SetPieces_Campsite_CaveEntrance";
        private const string CharPath = "Assets/_Project/Art/Characters/chitham_8dir_walk_32x64_PPU32.png";

        private const string DataRoot = "Assets/_Project/Data/Overworld_448x320_Layer1";
        private const string BundlePath = DataRoot + "/Layer1_448x320_UnityBundle.bytes";
        private const string WaterDataTexPath = DataRoot + "/TEX_Layer1_WaterData_1792x1280.png";
        private const string MasterMaskPath = DataRoot + "/WorldData_448x320_Layer1_MasterMask.png";
        private const string GeneratedTileDir = DataRoot + "/Tiles";
        private const string MaterialDir = DataRoot + "/Materials";
        private const string PaletteDir = DataRoot + "/TilePalettes";
        private const string ScenePath = "Assets/_Project/Scenes/01_Overworld_448x320_Layer1.unity";

        // Tile sheet paths
        private const string CliffsDirtTexPath = TilesRoot + "/wildernessTilesCliffs.png";
        private const string CliffsGrassValleyLipTexPath = TilesRoot + "/wildernessTilesCliffsGrass_ValleyLip.png";
        private const string WaterTexPath = TilesRoot + "/wildernessTilesCliffsWater.png";
        private const string WaterNoDirtTexPath = TilesRoot + "/wildernessTilesCliffsWater_NoDirt.png";
        private const string WaterGrassTexPath = TilesRoot + "/wildernessTilesCliffsWaterGrass.png";
        private const string GrassTexPath = TilesRoot + "/wildernessTilesGrass.png";
        private const string GrassEdgeShadowTexPath = TilesRoot + "/wildernessTilesGrass_EdgeShadow.png";
        private const string GrassTuftsTexPath = TilesRoot + "/wildernessTilesGrass_Tufts01A.png";
        private const string FlowersTexPath = TilesRoot + "/wildernessTilesFlowers.png";
        private const string DirtDetailsTexPath = TilesRoot + "/valleyEarthDetails_Transparent.png";
        private const string SoilDryTexPath = TilesRoot + "/FARM_Soil_01A_Dry_16tile.png";
        private const string SoilWetTexPath = TilesRoot + "/FARM_Soil_01A_Wet_16tile.png";

        // Sheet IDs matching build_overworld448_layer1_base.swift
        private const byte SH_CLIFFS = 1;
        private const byte SH_WATER = 2;
        private const byte SH_GRASS = 3;
        private const byte SH_TUFTS = 4;
        private const byte SH_FLOWERS = 5;
        private const byte SH_DIRT_DETAILS = 8;
        private const byte SH_WATER_GRASS = 9;

        // Layer IDs matching build_overworld448_layer1_base.swift
        private const int L00_UNDER_BRIDGE = 0;
        private const int L01_GROUND0 = 1;
        private const int L02_WATER0 = 2;
        private const int L03_GRASS_LIGHT0 = 3;
        private const int L04_GRASS_SHAD0 = 4;
        private const int L05_GROUND_STK0 = 5;
        private const int L06_FLOWERS0 = 6;

        [MenuItem("RenderMap/1. Build 448x320 Layer-1 Plains Map (Approved V1 + W-B)")]
        public static void BuildSceneMenu()
        {
            BuildScene(captureScreenshots: false, screenshotOutDir: null);
            Debug.Log("[Overworld448_Layer1] Built Approved Layer-1 Plains Scene at " + ScenePath);
        }

        [MenuItem("RenderMap/1B. Build 448x320 Layer-1 Plains Map + Export 9 Unity 1:1 Shots")]
        public static void BuildSceneAndCaptureMenu()
        {
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Overworld448_Layer1_UnityShots"));
            BuildScene(captureScreenshots: true, screenshotOutDir: outDir);
            Debug.Log("[Overworld448_Layer1] Built Layer-1 Scene + Exported 9 Unity Shots -> " + outDir);
        }

        public static void BuildAndCaptureCLI()
        {
            string outDir = Environment.GetEnvironmentVariable("LAYER1_SHOT_DIR");
            if (string.IsNullOrEmpty(outDir))
                outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Overworld448_Layer1_UnityShots"));
            BuildScene(captureScreenshots: true, screenshotOutDir: outDir);
            Debug.Log("[Overworld448_Layer1] CLI Build + Verification + 9 Unity Shots complete -> " + outDir);
        }

        private sealed class BundleData
        {
            public int mw, mh, layerCount;
            public byte[] elev;
            public byte[] surf;
            public byte[] flags;
            public uint[][] layers;
            public List<BridgeEntry> bridges = new List<BridgeEntry>();
            public List<PropEntry> props = new List<PropEntry>();
        }

        private struct BridgeEntry
        {
            public string name;
            public int x0, y0, bw, bh;
            public bool isArch, isVertical;
        }

        private struct PropEntry
        {
            public string relPath;
            public float ux, uy;
            public string sortLayer;
            public int sortOrder;
            public bool flipX;
        }

        private sealed class TileLib
        {
            public Dictionary<(int, int), Tile> cliffsDirt = new Dictionary<(int, int), Tile>();
            public Dictionary<(int, int), Tile> cliffsValleyLip = new Dictionary<(int, int), Tile>();
            public Dictionary<(int, int), Tile> grass = new Dictionary<(int, int), Tile>();
            public Dictionary<(int, int), Tile> grassEdgeShadow = new Dictionary<(int, int), Tile>();
            public Dictionary<(int, int), Tile> tufts = new Dictionary<(int, int), Tile>();
            public Dictionary<(int, int), Tile> flowers = new Dictionary<(int, int), Tile>();
            public Dictionary<(int, int), Tile> dirtDetails = new Dictionary<(int, int), Tile>();

            public Dictionary<(int, int), AnimatedTile> waterAnim = new Dictionary<(int, int), AnimatedTile>();
            public Dictionary<(int, int), AnimatedTile> waterGrassAnim = new Dictionary<(int, int), AnimatedTile>();
            public Dictionary<(int, int), AnimatedTile> waterNoDirtAnim = new Dictionary<(int, int), AnimatedTile>();

            public FarmSoilRuleTile soilDry;
            public FarmSoilRuleTile soilWet;
            public Tile colliderTile;
        }

        public static void BuildScene(bool captureScreenshots, string screenshotOutDir)
        {
            EnsureFolders();

            QualitySettings.antiAliasing = 0;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;

            // 1. Load compiled Layer-1 binary world bundle
            BundleData bundle = LoadBundle(BundlePath);
            Debug.Log($"[Overworld448_Layer1] Loaded bundle {bundle.mw}x{bundle.mh}, layers={bundle.layerCount}, bridges={bundle.bridges.Count}, props={bundle.props.Count}");

            // 2. Configure all pixel-perfect importers (32x32 sheets, prop pivots, water SDF, master mask)
            ConfigureAllImporters();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 3. Create fresh empty scene FIRST before wiring assets
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 4. Build Tiles, 4-frame AnimatedTiles, FarmSoilRuleTiles & Official Tile Palette
            TileLib lib = BuildTileLibraryAndPalette();

            // 5. Build URP 2D Lit Materials (World-Space V1 Earth + World-Space W-B Open/Bank Water)
            Material spriteLitMat = FindDefaultSpriteLitMaterial();
            Texture2D waterDataTex = AssetDatabase.LoadAssetAtPath<Texture2D>(WaterDataTexPath);
            Texture2D masterMaskTex = AssetDatabase.LoadAssetAtPath<Texture2D>(MasterMaskPath);
            Material earthV1Mat = CreateOrUpdateEarthV1Material();
            Material waterOpenMat = CreateOrUpdateWaterWBMaterial("MAT_Layer1_WaterWB_Open", bankMode: 0f, waterDataTex);
            Material waterBankMat = CreateOrUpdateWaterWBMaterial("MAT_Layer1_WaterWB_Bank", bankMode: 1f, waterDataTex);

            // 6. Setup Main PixelPerfectCamera (640x360, PPU 32, orthoSize = 5.625)
            Vector3 chiThamSpawn = new Vector3(130.3f, 169.0f, 0f);
            foreach (var p in bundle.props)
            {
                if (p.relPath == "__CHITHAM__")
                {
                    chiThamSpawn = new Vector3(p.ux + 0.5f, p.uy, 0f);
                    break;
                }
            }

            var mainCamGo = new GameObject("Main Camera");
            mainCamGo.tag = "MainCamera";
            mainCamGo.transform.position = new Vector3(chiThamSpawn.x, chiThamSpawn.y + 0.5f, -10f);
            var mainCam = mainCamGo.AddComponent<Camera>();
            mainCam.orthographic = true;
            mainCam.orthographicSize = (360f * 0.5f) / PPU; // 5.625f
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = new Color(24f / 255f, 140f / 255f, 152f / 255f, 1f); // W-B Deep Turquoise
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

            // 7. Neutral Daylight URP 2D Global Light (preserves 100% exact approved V1/W-B/Grass colors!)
            var lightRoot = new GameObject("Lighting_URP2D");
            var globalLightGo = new GameObject("GlobalLight2D");
            globalLightGo.transform.SetParent(lightRoot.transform);
            var globalLight = globalLightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.color = Color.white;
            globalLight.intensity = 1.0f;

            // 8. Build Master Grid + Seamless World Farm Soil Layer (empty on start!) + 7x5 = 35 Chunks
            var worldRoot = new GameObject("World_448x320_Layer1_Grid");
            var grid = worldRoot.AddComponent<Grid>();
            grid.cellLayout = GridLayout.CellLayout.Rectangle;
            grid.cellSize = new Vector3(1f, 1f, 0f);
            grid.cellGap = Vector3.zero;

            var streamer = worldRoot.AddComponent<ChunkStreamingController>();
            var worldFarmMap = CreateTilemapChild(worldRoot.transform, "TM_WorldFarmSoil", "Island", 40, spriteLitMat);

            int totalChunks = ChunksX * ChunksY;
            var chunkEntries = new ChunkStreamingController.ChunkEntry[totalChunks];
            var tmGround = new Tilemap[totalChunks];
            var tmWaterOpen = new Tilemap[totalChunks];
            var tmWaterBanks = new Tilemap[totalChunks];
            var tmGrassShadow = new Tilemap[totalChunks];
            var tmGrassLight = new Tilemap[totalChunks];
            var tmShoreRocksTop = new Tilemap[totalChunks];
            var tmGrassDark = new Tilemap[totalChunks];
            var tmGroundDetails = new Tilemap[totalChunks];
            var tmFlowers = new Tilemap[totalChunks];
            var tmCollision = new Tilemap[totalChunks];

            var waterRocksRoot = new Transform[totalChunks];
            var rockShadowsRoot = new Transform[totalChunks];
            var bridgesRoot = new Transform[totalChunks];
            var propsRoot = new Transform[totalChunks];

            for (int cy = 0; cy < ChunksY; cy++)
            {
                for (int cx = 0; cx < ChunksX; cx++)
                {
                    int cIdx = cy * ChunksX + cx;
                    var cGo = new GameObject($"Chunk_{cx}_{cy}");
                    cGo.transform.SetParent(worldRoot.transform, false);
                    chunkEntries[cIdx] = new ChunkStreamingController.ChunkEntry { cx = cx, cy = cy, root = cGo };

                    tmGround[cIdx]        = CreateTilemapChild(cGo.transform, "TM_Ground_V1Earth",      "Ground", 0,  earthV1Mat);
                    tmWaterOpen[cIdx]     = CreateTilemapChild(cGo.transform, "TM_Water_OpenWB",        "Water",  0,  waterOpenMat);
                    tmWaterBanks[cIdx]    = CreateTilemapChild(cGo.transform, "TM_Water_Banks4f",       "Water",  10, waterBankMat);
                    tmGrassShadow[cIdx]   = CreateTilemapChild(cGo.transform, "TM_Grass_EdgeShadow",    "Island", -2, spriteLitMat);
                    tmGrassLight[cIdx]    = CreateTilemapChild(cGo.transform, "TM_Grass_Light",         "Island", 0,  spriteLitMat);
                    tmShoreRocksTop[cIdx] = CreateTilemapChild(cGo.transform, "TM_Water_ShoreRocksTop", "Island", 5,  waterBankMat);
                    tmGrassDark[cIdx]     = CreateTilemapChild(cGo.transform, "TM_Grass_Shaded",        "Island", 10, spriteLitMat);
                    tmGroundDetails[cIdx] = CreateTilemapChild(cGo.transform, "TM_Ground_Details",      "Island", 20, spriteLitMat);
                    tmFlowers[cIdx]       = CreateTilemapChild(cGo.transform, "TM_Flowers",             "Island", 30, spriteLitMat);
                    tmCollision[cIdx]     = CreateCollisionTilemapChild(cGo.transform, "TM_Collision");

                    waterRocksRoot[cIdx]  = CreateEmptyChild(cGo.transform, "WaterRocks_4f");
                    rockShadowsRoot[cIdx] = CreateEmptyChild(cGo.transform, "RockShadows");
                    bridgesRoot[cIdx]     = CreateEmptyChild(cGo.transform, "Bridges");
                    propsRoot[cIdx]       = CreateEmptyChild(cGo.transform, "Props_Objects");
                }
            }

            // 9. Populate ALL 143,360 cells across 35 Chunks from the exact compiled Layer-1 bundle!
            PopulateTilemapsAndCollision(
                bundle, lib,
                tmGround, tmWaterOpen, tmWaterBanks, tmGrassShadow, tmGrassLight,
                tmShoreRocksTop, tmGrassDark, tmGroundDetails, tmFlowers, tmCollision);

            // 10. Place ALL Bridges, Animated 4f WaterRocks, Paired Granite Boulders + Shadows, Set-Pieces & Flora!
            PlaceAllProps(bundle, waterRocksRoot, rockShadowsRoot, bridgesRoot, propsRoot, spriteLitMat);

            // 11. Compress tilemap bounds & bake CompositeCollider2D per chunk
            for (int cIdx = 0; cIdx < totalChunks; cIdx++)
            {
                tmGround[cIdx].CompressBounds();
                tmWaterOpen[cIdx].CompressBounds();
                tmWaterBanks[cIdx].CompressBounds();
                tmGrassShadow[cIdx].CompressBounds();
                tmGrassLight[cIdx].CompressBounds();
                tmShoreRocksTop[cIdx].CompressBounds();
                tmGrassDark[cIdx].CompressBounds();
                tmGroundDetails[cIdx].CompressBounds();
                tmFlowers[cIdx].CompressBounds();
                tmCollision[cIdx].CompressBounds();
                var comp = tmCollision[cIdx].GetComponent<CompositeCollider2D>();
                if (comp != null) comp.GenerateGeometry();
            }
            worldFarmMap.CompressBounds();

            // 12. Spawn playable Chi Tham at Starter Farm Yard (live Y-sorted on Objects layer!)
            var playerGo = SpawnChiTham(chiThamSpawn, spriteLitMat, worldFarmMap, lib, masterMaskTex);
            camFollow.Configure(playerGo.transform, new Rect(0f, 0f, MapW, MapH));
            streamer.Configure(playerGo.transform, ChunksX, ChunksY, ChunkSize, chunkEntries);

            // Save Scene & Assets
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();

            // 13. Run automated FarmSoilRuleTile + ChunkStreaming no-pop-in checks + capture 11 real Unity URP 2D Camera screenshots!
            VerifyFarmSoilRuleTile(lib);
            VerifyChunkStreamingNoPopIn(streamer, playerGo, mainCam, chunkEntries);

            if (captureScreenshots && !string.IsNullOrEmpty(screenshotOutDir))
            {
                Directory.CreateDirectory(screenshotOutDir);
                CaptureVerificationShots(mainCam, ppCam, streamer, playerGo, screenshotOutDir);
            }
        }

        // =========================================================================
        // 1. BINARY BUNDLE LOADER ("L1U1")
        // =========================================================================
        private static BundleData LoadBundle(string assetPath)
        {
            string diskPath = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), assetPath));
            if (!File.Exists(diskPath))
                throw new FileNotFoundException("Missing Layer-1 Unity bundle: " + diskPath);

            var data = new BundleData();
            using (var fs = File.OpenRead(diskPath))
            using (var br = new BinaryReader(fs, Encoding.UTF8))
            {
                string magic = Encoding.ASCII.GetString(br.ReadBytes(4));
                if (magic != "L1U1")
                    throw new InvalidDataException($"Unexpected Layer-1 bundle magic '{magic}', expected 'L1U1'");

                data.mw = br.ReadInt32();
                data.mh = br.ReadInt32();
                data.layerCount = br.ReadInt32();
                int count = data.mw * data.mh;

                data.elev = br.ReadBytes(count);
                data.surf = br.ReadBytes(count);
                data.flags = br.ReadBytes(count);

                data.layers = new uint[data.layerCount][];
                for (int l = 0; l < data.layerCount; l++)
                {
                    var arr = new uint[count];
                    byte[] raw = br.ReadBytes(count * 4);
                    Buffer.BlockCopy(raw, 0, arr, 0, raw.Length);
                    data.layers[l] = arr;
                }

                string ReadStr()
                {
                    ushort len = br.ReadUInt16();
                    return Encoding.UTF8.GetString(br.ReadBytes(len));
                }

                int bCount = br.ReadInt32();
                for (int i = 0; i < bCount; i++)
                {
                    data.bridges.Add(new BridgeEntry
                    {
                        name = ReadStr(),
                        x0 = br.ReadInt32(),
                        y0 = br.ReadInt32(),
                        bw = br.ReadInt32(),
                        bh = br.ReadInt32(),
                        isArch = br.ReadByte() != 0,
                        isVertical = br.ReadByte() != 0
                    });
                }

                int pCount = br.ReadInt32();
                for (int i = 0; i < pCount; i++)
                {
                    data.props.Add(new PropEntry
                    {
                        relPath = ReadStr(),
                        ux = br.ReadSingle(),
                        uy = br.ReadSingle(),
                        sortLayer = ReadStr(),
                        sortOrder = br.ReadInt32(),
                        flipX = br.ReadByte() != 0
                    });
                }
            }
            return data;
        }

        // =========================================================================
        // 2. IMPORTERS & STABLE 32x32 SLICING
        // =========================================================================
        private static void ConfigureAllImporters()
        {
            ConfigureTileSheet32(CliffsDirtTexPath);
            ConfigureTileSheet32(CliffsGrassValleyLipTexPath);
            ConfigureTileSheet32(WaterTexPath);
            ConfigureTileSheet32(WaterNoDirtTexPath);
            ConfigureTileSheet32(WaterGrassTexPath);
            ConfigureTileSheet32(GrassTexPath);
            ConfigureTileSheet32(GrassEdgeShadowTexPath);
            ConfigureTileSheet32(GrassTuftsTexPath);
            ConfigureTileSheet32(FlowersTexPath);
            ConfigureTileSheet32(DirtDetailsTexPath);
            ConfigureTileSheet32(SoilDryTexPath);
            ConfigureTileSheet32(SoilWetTexPath);

            // Bridges -> BottomLeft pivot (0, 0) matching exact Swift layout
            ConfigureFolderSprites(BridgesRoot, Vector2.zero);

            // Rocks, Shadows, WaterRocks, Plants, Set-Pieces -> BottomCenter pivot (0.5, 0) for flipX invariance & Y-sorting!
            ConfigureFolderSprites(RocksRoot, new Vector2(0.5f, 0f));
            ConfigureFolderSprites(PlantsRoot, new Vector2(0.5f, 0f));
            ConfigureFolderSprites(SetPiecesRoot, new Vector2(0.5f, 0f));

            // Water SDF + Bridge Shadow data texture (Linear, Bilinear, Clamp, Uncompressed)
            var waterImp = AssetImporter.GetAtPath(WaterDataTexPath) as TextureImporter;
            if (waterImp != null)
            {
                waterImp.textureType = TextureImporterType.Default;
                waterImp.sRGBTexture = false;
                waterImp.mipmapEnabled = false;
                waterImp.filterMode = FilterMode.Bilinear;
                waterImp.wrapMode = TextureWrapMode.Clamp;
                waterImp.textureCompression = TextureImporterCompression.Uncompressed;
                waterImp.npotScale = TextureImporterNPOTScale.None;
                waterImp.maxTextureSize = 2048;
                waterImp.SaveAndReimport();
            }

            // Master Mask for ChunkedFarmSoilInteractor (Readable, Point, Uncompressed, Linear)
            var maskImp = AssetImporter.GetAtPath(MasterMaskPath) as TextureImporter;
            if (maskImp != null)
            {
                maskImp.textureType = TextureImporterType.Default;
                maskImp.isReadable = true;
                maskImp.sRGBTexture = false;
                maskImp.mipmapEnabled = false;
                maskImp.filterMode = FilterMode.Point;
                maskImp.wrapMode = TextureWrapMode.Clamp;
                maskImp.textureCompression = TextureImporterCompression.Uncompressed;
                maskImp.npotScale = TextureImporterNPOTScale.None;
                maskImp.SaveAndReimport();
            }
        }

        private static void ConfigureFolderSprites(string folderAssetPath, Vector2 pivot)
        {
            string diskDir = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), folderAssetPath));
            if (!Directory.Exists(diskDir)) return;

            foreach (string file in Directory.GetFiles(diskDir, "*.png"))
            {
                string assetPath = folderAssetPath + "/" + Path.GetFileName(file);
                var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (imp == null) continue;

                var settings = new TextureImporterSettings();
                imp.ReadTextureSettings(settings);

                bool needsChange = imp.textureType != TextureImporterType.Sprite
                    || imp.spriteImportMode != SpriteImportMode.Single
                    || settings.spriteMode != (int)SpriteImportMode.Single
                    || Mathf.Abs(imp.spritePixelsPerUnit - PPU) > 0.01f
                    || Mathf.Abs(settings.spritePixelsPerUnit - PPU) > 0.01f
                    || imp.filterMode != FilterMode.Point
                    || imp.mipmapEnabled
                    || imp.textureCompression != TextureImporterCompression.Uncompressed
                    || settings.spriteMeshType != SpriteMeshType.FullRect
                    || settings.spriteAlignment != (int)SpriteAlignment.Custom
                    || Vector2.Distance(settings.spritePivot, pivot) > 0.001f;

                if (!needsChange) continue;

                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = PPU;
                imp.filterMode = FilterMode.Point;
                imp.mipmapEnabled = false;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.maxTextureSize = 4096;
                imp.alphaIsTransparency = true;

                // Re-read after setting TextureType, then explicitly enforce PPU & Single mode on settings
                // so SetTextureSettings NEVER reverts spritePixelsPerUnit back to 100!
                imp.ReadTextureSettings(settings);
                settings.spriteMode = (int)SpriteImportMode.Single;
                settings.spritePixelsPerUnit = PPU;
                settings.filterMode = FilterMode.Point;
                settings.mipmapEnabled = false;
                settings.alphaIsTransparency = true;
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = pivot;
                imp.SetTextureSettings(settings);
                imp.SaveAndReimport();
            }
        }

        private static void ConfigureTileSheet32(string assetPath)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) throw new InvalidOperationException("Missing tileset texture: " + assetPath);

            string diskPath = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), assetPath));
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

            dataProvider.SetSpriteRects(rects.ToArray());
            dataProvider.Apply();
            imp.SaveAndReimport();
        }

        // =========================================================================
        // 3. TILE LIBRARY, ANIMATED TILES & OFFICIAL TILE PALETTE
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

        private static TileLib BuildTileLibraryAndPalette()
        {
            var lib = new TileLib();

            void PopulateTiles(string prefix, string texPath, Dictionary<(int, int), Tile> dst)
            {
                var src = LoadSpriteMap(texPath);
                foreach (var kv in src)
                {
                    if (!kv.Key.StartsWith("t_")) continue;
                    var parts = kv.Key.Split('_');
                    int c = int.Parse(parts[1]), r = int.Parse(parts[2]);
                    dst[(c, r)] = GetOrCreateTile($"{prefix}_{c}_{r}", kv.Value);
                }
            }

            void PopulateWater4f(string prefix, string texPath, Dictionary<(int, int), AnimatedTile> dst)
            {
                var spMap = LoadSpriteMap(texPath);
                int[] fColOff = { 0, 21, 0, 21 };
                int[] fRowOff = { 0, 0, 9, 9 };
                for (int r = 0; r < 9; r++)
                {
                    for (int c = 0; c < 21; c++)
                    {
                        if (!spMap.TryGetValue($"t_{c}_{r}", out var sp0)) continue;
                        var frames = new Sprite[4];
                        for (int f = 0; f < 4; f++)
                        {
                            spMap.TryGetValue($"t_{c + fColOff[f]}_{r + fRowOff[f]}", out var spf);
                            frames[f] = spf != null ? spf : sp0;
                        }
                        dst[(c, r)] = GetOrCreateAnimatedTile($"{prefix}_{c}_{r}", frames, 4.5f);
                    }
                }
            }

            PopulateTiles("CD", CliffsDirtTexPath, lib.cliffsDirt);
            PopulateTiles("CVL", CliffsGrassValleyLipTexPath, lib.cliffsValleyLip);
            PopulateTiles("G", GrassTexPath, lib.grass);
            PopulateTiles("GS", GrassEdgeShadowTexPath, lib.grassEdgeShadow);
            PopulateTiles("GT", GrassTuftsTexPath, lib.tufts);
            PopulateTiles("FL", FlowersTexPath, lib.flowers);
            PopulateTiles("DD", DirtDetailsTexPath, lib.dirtDetails);

            PopulateWater4f("WA", WaterTexPath, lib.waterAnim);
            PopulateWater4f("WAG", WaterGrassTexPath, lib.waterGrassAnim);
            PopulateWater4f("WAND", WaterNoDirtTexPath, lib.waterNoDirtAnim);

            lib.soilDry = BuildFarmSoilRuleTileAsset("RT_Layer1_FarmSoil_Dry", SoilDryTexPath, isWatered: false);
            lib.soilWet = BuildFarmSoilRuleTileAsset("RT_Layer1_FarmSoil_Wet", SoilWetTexPath, isWatered: true);
            lib.colliderTile = GetOrCreateTile("SYS_Layer1_GridCollider", lib.grass[(1, 1)].sprite, Tile.ColliderType.Grid);

            BuildOfficialTilePalette(lib);
            AssetDatabase.SaveAssets();
            return lib;
        }

        private static void BuildOfficialTilePalette(TileLib lib)
        {
            string palPath = PaletteDir + "/Overworld_Layer1_Approved_Palette.prefab";
            if (File.Exists(palPath))
                AssetDatabase.DeleteAsset(palPath);

            var paletteGo = GridPaletteUtility.CreateNewPalette(
                PaletteDir,
                "Overworld_Layer1_Approved_Palette",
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
                    tm.SetTile(new Vector3Int(1, 0, 0), lib.grass[(17, 1)]);
                    tm.SetTile(new Vector3Int(2, 0, 0), lib.cliffsDirt[(2, 2)]);
                    tm.SetTile(new Vector3Int(3, 0, 0), lib.dirtDetails[(0, 0)]);
                    tm.SetTile(new Vector3Int(4, 0, 0), lib.waterAnim[(2, 2)]);
                    tm.SetTile(new Vector3Int(5, 0, 0), lib.waterGrassAnim[(2, 0)]);
                    tm.SetTile(new Vector3Int(6, 0, 0), lib.cliffsValleyLip[(2, 2)]);
                    tm.SetTile(new Vector3Int(7, 0, 0), lib.flowers[(1, 1)]);
                    tm.SetTile(new Vector3Int(8, 0, 0), lib.soilDry);
                    tm.SetTile(new Vector3Int(9, 0, 0), lib.soilWet);
                    EditorUtility.SetDirty(tm);
                }
                PrefabUtility.SavePrefabAsset(paletteGo);
            }

            bool hasGridPalette = AssetDatabase.LoadAllAssetsAtPath(palPath).Any(a => a is GridPalette);
            if (!hasGridPalette)
                Debug.LogError("[Overworld448_Layer1] Tile Palette verification failed: missing GridPalette sub-asset!");
            else
                Debug.Log("[Overworld448_Layer1] Verified Tile Palette prefab + GridPalette at " + palPath);
        }

        // =========================================================================
        // 4. POPULATE ALL 35 CHUNKS (143,360 TILES) & COLLISION
        // =========================================================================
        private static int ChunkIndexFor(int ux, int uy)
        {
            int cx = Mathf.Clamp(ux / ChunkSize, 0, ChunksX - 1);
            int cy = Mathf.Clamp(uy / ChunkSize, 0, ChunksY - 1);
            return cy * ChunksX + cx;
        }

        private static bool IsPureOpenWaterTile(int c, int r)
        {
            return (c == 10 && r == 3) || ((c == 2 || c == 3) && (r == 2 || r == 3));
        }

        private static bool IsFullInteriorGrassTile(int c, int r)
        {
            return (c == 1 || c == 2) && (r == 1 || r == 2);
        }

        private static void PopulateTilemapsAndCollision(
            BundleData b, TileLib lib,
            Tilemap[] tmGround, Tilemap[] tmWaterOpen, Tilemap[] tmWaterBanks,
            Tilemap[] tmGrassShadow, Tilemap[] tmGrassLight, Tilemap[] tmShoreRocksTop,
            Tilemap[] tmGrassDark, Tilemap[] tmGroundDetails, Tilemap[] tmFlowers,
            Tilemap[] tmCollision)
        {
            // Mark bridge handrail cells so player cannot walk off the sides of bridge abutments
            bool[] bridgeRailBlock = new bool[MapW * MapH];
            foreach (var br in b.bridges)
            {
                if (!br.isVertical)
                {
                    int midY = br.y0 + br.bh / 2;
                    for (int ux = br.x0; ux < br.x0 + br.bw; ux++)
                    {
                        if (ux < 0 || ux >= MapW) continue;
                        int yTop = midY + 1;
                        int yBot = midY - 2;
                        if (yTop >= 0 && yTop < MapH) bridgeRailBlock[yTop * MapW + ux] = true;
                        if (yBot >= 0 && yBot < MapH) bridgeRailBlock[yBot * MapW + ux] = true;
                    }
                }
                else
                {
                    int midX = br.x0 + br.bw / 2;
                    for (int uy = br.y0; uy < br.y0 + br.bh; uy++)
                    {
                        if (uy < 0 || uy >= MapH) continue;
                        int xL = midX - 2;
                        int xR = midX + 1;
                        if (xL >= 0 && xL < MapW) bridgeRailBlock[uy * MapW + xL] = true;
                        if (xR >= 0 && xR < MapW) bridgeRailBlock[uy * MapW + xR] = true;
                    }
                }
            }

            int maskedBevelCount = 0;
            for (int uy = 0; uy < MapH; uy++)
            {
                for (int ux = 0; ux < MapW; ux++)
                {
                    int i = uy * MapW + ux;
                    int cIdx = ChunkIndexFor(ux, uy);
                    var cell = new Vector3Int(ux, uy, 0);

                    // L00 + L01: Base Ground (V1 Earth)
                    uint v0 = b.layers[L00_UNDER_BRIDGE][i];
                    uint v1 = b.layers[L01_GROUND0][i];
                    uint vGround = v1 != 0 ? v1 : v0;
                    if (vGround != 0)
                    {
                        byte sh = (byte)((vGround >> 16) & 0xFF);
                        int tc = (int)((vGround >> 8) & 0xFF);
                        int tr = (int)(vGround & 0xFF);
                        if (sh == SH_CLIFFS && lib.cliffsDirt.TryGetValue((tc, tr), out var gt))
                            tmGround[cIdx].SetTile(cell, gt);
                        else if (sh == SH_WATER && lib.waterAnim.TryGetValue((tc, tr), out var wt))
                            tmWaterOpen[cIdx].SetTile(cell, wt);
                    }

                    // L02: Water (split pure open water vs banks/islets/rapids)
                    uint vW = b.layers[L02_WATER0][i];
                    bool hasDirtWaterBank = false;
                    int wbCol = 0, wbRow = 0;
                    if (vW != 0)
                    {
                        byte sh = (byte)((vW >> 16) & 0xFF);
                        int tc = (int)((vW >> 8) & 0xFF);
                        int tr = (int)(vW & 0xFF);
                        if (IsPureOpenWaterTile(tc, tr))
                        {
                            if (lib.waterAnim.TryGetValue((tc, tr), out var ow))
                                tmWaterOpen[cIdx].SetTile(cell, ow);
                        }
                        else if (sh == SH_WATER_GRASS)
                        {
                            if (lib.waterGrassAnim.TryGetValue((tc, tr), out var wga))
                                tmWaterBanks[cIdx].SetTile(cell, wga);
                        }
                        else if (sh == SH_WATER)
                        {
                            if (lib.waterAnim.TryGetValue((tc, tr), out var wa))
                                tmWaterBanks[cIdx].SetTile(cell, wa);
                            // All bank/corner/islet tiles carry V1 dirt that may need 45° grass bevels; exclude only waterfalls/rapids (c=0..5, r=6..8)!
                            if (!(tc <= 5 && tr >= 6))
                            {
                                hasDirtWaterBank = true;
                                wbCol = tc; wbRow = tr;
                            }
                        }
                    }

                    // L03: User's Original Light Grass (+ subtle 1-2px edge shadow on partial edge tiles + rock-top mask on bridge abutments!)
                    // NEVER emit grass on pure open water, grass-covered shores, or rapids — ONLY on land (elev >= 1) or dirt-bearing bank tiles!
                    uint vGL = b.layers[L03_GRASS_LIGHT0][i];
                    if (vGL != 0 && (b.elev[i] >= 1 || hasDirtWaterBank))
                    {
                        byte sh = (byte)((vGL >> 16) & 0xFF);
                        int tc = (int)((vGL >> 8) & 0xFF);
                        int tr = (int)(vGL & 0xFF);
                        if (sh == SH_GRASS && lib.grass.TryGetValue((tc, tr), out var glt))
                        {
                            tmGrassLight[cIdx].SetTile(cell, glt);
                            if (!IsFullInteriorGrassTile(tc, tr) && lib.grassEdgeShadow.TryGetValue((tc, tr), out var gst))
                            {
                                tmGrassShadow[cIdx].SetTile(cell, gst);
                            }
                            if (hasDirtWaterBank && lib.waterNoDirtAnim.TryGetValue((wbCol, wbRow), out var rockTop))
                            {
                                tmShoreRocksTop[cIdx].SetTile(cell, rockTop);
                                maskedBevelCount++;
                            }
                        }
                    }

                    // L04: User's Original Shaded Grass
                    uint vGS = b.layers[L04_GRASS_SHAD0][i];
                    if (vGS != 0)
                    {
                        byte sh = (byte)((vGS >> 16) & 0xFF);
                        int tc = (int)((vGS >> 8) & 0xFF);
                        int tr = (int)(vGS & 0xFF);
                        if (sh == SH_GRASS && lib.grass.TryGetValue((tc, tr), out var gst))
                            tmGrassDark[cIdx].SetTile(cell, gst);
                    }

                    // L05: Ground Details (Valley Pits/Pebbles/Gravel, Grass Tufts, Grass Clumps)
                    uint vD = b.layers[L05_GROUND_STK0][i];
                    if (vD != 0)
                    {
                        byte sh = (byte)((vD >> 16) & 0xFF);
                        int tc = (int)((vD >> 8) & 0xFF);
                        int tr = (int)(vD & 0xFF);
                        if (sh == SH_DIRT_DETAILS && lib.dirtDetails.TryGetValue((tc, tr), out var ddt))
                            tmGroundDetails[cIdx].SetTile(cell, ddt);
                        else if (sh == SH_TUFTS && lib.tufts.TryGetValue((tc, tr), out var tt))
                            tmGroundDetails[cIdx].SetTile(cell, tt);
                        else if (sh == SH_GRASS && lib.grass.TryGetValue((tc, tr), out var ct))
                            tmGroundDetails[cIdx].SetTile(cell, ct);
                    }

                    // L06: Rounded Flower Meadows & Perimeter Sprigs
                    uint vF = b.layers[L06_FLOWERS0][i];
                    if (vF != 0)
                    {
                        byte sh = (byte)((vF >> 16) & 0xFF);
                        int tc = (int)((vF >> 8) & 0xFF);
                        int tr = (int)(vF & 0xFF);
                        if (sh == SH_FLOWERS && lib.flowers.TryGetValue((tc, tr), out var flt))
                            tmFlowers[cIdx].SetTile(cell, flt);
                    }

                    // Collision: water (except walkable bridge deck), bridge handrails & map border
                    bool isBridgeWalk = (b.flags[i] & 1) != 0;
                    bool isWater = b.elev[i] == 0;
                    bool isBorder = (ux == 0 || ux == MapW - 1 || uy == 0 || uy == MapH - 1);
                    if (!isBridgeWalk && (isWater || bridgeRailBlock[i] || isBorder))
                    {
                        tmCollision[cIdx].SetTile(cell, lib.colliderTile);
                    }
                }
            }
            Debug.Log($"[Overworld448_Layer1] Populated 143,360 tiles across 35 chunks (bridge-abutment rock-masked bevels={maskedBevelCount})");
        }

        // =========================================================================
        // 5. PLACE ALL BRIDGES, WATER ROCKS, BOULDERS + SHADOWS, SET-PIECES & FLORA
        // =========================================================================
        private static void PlaceAllProps(
            BundleData b,
            Transform[] waterRocksRoot,
            Transform[] rockShadowsRoot,
            Transform[] bridgesRoot,
            Transform[] propsRoot,
            Material spriteLitMat)
        {
            var spriteCache = new Dictionary<string, Sprite>();
            var waterRockAnimCache = new Dictionary<string, Sprite[]>();

            Sprite GetPropSprite(string relPath)
            {
                if (spriteCache.TryGetValue(relPath, out var cached)) return cached;
                string assetPath = PackRoot + "/" + relPath;
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (sp == null)
                    Debug.LogWarning("[Overworld448_Layer1] Missing prop sprite: " + assetPath);
                spriteCache[relPath] = sp;
                return sp;
            }

            Sprite[] GetWaterRockFrames(string relPathA)
            {
                if (waterRockAnimCache.TryGetValue(relPathA, out var cached)) return cached;
                string prefix = relPathA.Substring(0, relPathA.Length - 5); // strip "a.png"
                string[] suf = { "a.png", "b.png", "c.png", "d.png" };
                var frames = new Sprite[4];
                Sprite fallback = GetPropSprite(relPathA);
                for (int i = 0; i < 4; i++)
                    frames[i] = GetPropSprite(prefix + suf[i]) ?? fallback;
                waterRockAnimCache[relPathA] = frames;
                return frames;
            }

            int placed = 0;
            for (int idxP = 0; idxP < b.props.Count; idxP++)
            {
                var p = b.props[idxP];
                if (p.relPath == "__CHITHAM__") continue;

                Sprite sp = GetPropSprite(p.relPath);
                if (sp == null) continue;

                int cIdx = ChunkIndexFor(Mathf.Clamp(Mathf.FloorToInt(p.ux), 0, MapW - 1), Mathf.Clamp(Mathf.FloorToInt(p.uy), 0, MapH - 1));
                bool isBridgePart = p.sortLayer == "Bridges" || p.sortLayer == "Overhead";

                // Bridges use BottomLeft pivot (0,0); all other props use BottomCenter pivot (0.5, 0) -> offset X by half width!
                float posX = isBridgePart ? p.ux : (p.ux + sp.rect.width / (2f * PPU));
                float posY = p.uy;

                var go = new GameObject(Path.GetFileNameWithoutExtension(p.relPath));
                Transform parent = propsRoot[cIdx];
                string sortLayer = "Objects";
                int sortOrder = 0;

                if (p.sortLayer == "WaterRock")
                {
                    parent = waterRocksRoot[cIdx];
                    sortLayer = "Water";
                    sortOrder = 20;
                }
                else if (p.sortLayer == "RockShadow")
                {
                    parent = rockShadowsRoot[cIdx];
                    sortLayer = "Island";
                    sortOrder = 45;
                }
                else if (p.sortLayer == "Bridges")
                {
                    parent = bridgesRoot[cIdx];
                    sortLayer = "Bridges";
                    sortOrder = 0;
                }
                else if (p.sortLayer == "Overhead")
                {
                    parent = bridgesRoot[cIdx];
                    sortLayer = "Overhead";
                    sortOrder = 0;
                }

                go.transform.SetParent(parent, false);
                go.transform.position = new Vector3(posX, posY, 0f);

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sp;
                sr.flipX = p.flipX;
                sr.sortingLayerName = sortLayer;
                sr.sortingOrder = sortOrder;
                sr.spriteSortPoint = SpriteSortPoint.Pivot;
                if (spriteLitMat != null) sr.sharedMaterial = spriteLitMat;

                if (p.sortLayer == "WaterRock")
                {
                    var anim = go.AddComponent<SpriteFrameAnimator2D>();
                    anim.Configure(GetWaterRockFrames(p.relPath), 4.5f);
                }
                else if (p.sortLayer == "Objects")
                {
                    // Add tight foot-level static collider ONLY on solid boulders & wooden set-pieces (NOT flowers/ferns/mushrooms!)
                    bool isSolid = p.relPath.StartsWith("04_Rocks_And_Cliffs/")
                                || p.relPath.StartsWith("06_SetPieces_Campsite_CaveEntrance/");
                    if (isSolid)
                    {
                        float wUnits = sp.rect.width / PPU;
                        float hUnits = sp.rect.height / PPU;
                        var col = go.AddComponent<BoxCollider2D>();
                        col.size = new Vector2(Mathf.Max(0.45f, wUnits * 0.68f), Mathf.Max(0.32f, hUnits * 0.34f));
                        col.offset = new Vector2(0f, col.size.y * 0.5f + 0.08f);
                    }
                }
                placed++;
            }
            Debug.Log($"[Overworld448_Layer1] Placed {placed} props & bridge parts across 35 chunks.");
        }

        // =========================================================================
        // 6. MATERIALS, PLAYER SPAWN & HELPERS
        // =========================================================================
        private static Material CreateOrUpdateEarthV1Material()
        {
            string matPath = MaterialDir + "/MAT_Layer1_EarthV1.mat";
            Shader sh = Shader.Find("RenderMap/2D/Layer1EarthV1Lit");
            if (sh == null) throw new InvalidOperationException("Missing shader RenderMap/2D/Layer1EarthV1Lit!");

            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = sh;
            }
            mat.SetColor("_V1Base", new Color(0xC2 / 255f, 0x8E / 255f, 0x44 / 255f, 1f));
            mat.SetColor("_V1Light", new Color(0xCA / 255f, 0x97 / 255f, 0x4C / 255f, 1f));
            mat.SetColor("_V1Warm", new Color(0xB8 / 255f, 0x84 / 255f, 0x3C / 255f, 1f));
            mat.SetFloat("_PPU", PPU);
            mat.SetColor("_Color", Color.white);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateWaterWBMaterial(string name, float bankMode, Texture2D waterDataTex)
        {
            string matPath = MaterialDir + "/" + name + ".mat";
            Shader sh = Shader.Find("RenderMap/2D/Layer1WaterWBLit");
            if (sh == null) throw new InvalidOperationException("Missing shader RenderMap/2D/Layer1WaterWBLit!");

            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = sh;
            }
            mat.SetTexture("_WaterDataTex", waterDataTex);
            mat.SetVector("_MapSize", new Vector4(MapW, MapH, 0f, 0f));
            mat.SetFloat("_BankMode", bankMode);
            mat.SetFloat("_WaveSpeed", 5.0f);
            mat.SetFloat("_PPU", PPU);
            mat.SetColor("_ShallowColor", new Color(0x36 / 255f, 0xBC / 255f, 0xC2 / 255f, 1f));
            mat.SetColor("_MidColor", new Color(0x20 / 255f, 0xA2 / 255f, 0xAA / 255f, 1f));
            mat.SetColor("_DeepColor", new Color(0x18 / 255f, 0x8C / 255f, 0x98 / 255f, 1f));
            mat.SetColor("_FoamColor", new Color(0xEC / 255f, 0xFC / 255f, 0xFF / 255f, 1f));
            mat.SetColor("_ShimmerColor", new Color(0x9C / 255f, 0xF0 / 255f, 0xF4 / 255f, 1f));
            mat.SetColor("_BridgeShadowColor", new Color(0x13 / 255f, 0x6E / 255f, 0x7A / 255f, 1f));
            mat.SetColor("_V1Base", new Color(0xC2 / 255f, 0x8E / 255f, 0x44 / 255f, 1f));
            mat.SetColor("_V1Light", new Color(0xCA / 255f, 0x97 / 255f, 0x4C / 255f, 1f));
            mat.SetColor("_V1Warm", new Color(0xB8 / 255f, 0x84 / 255f, 0x3C / 255f, 1f));
            mat.SetColor("_Color", Color.white);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject SpawnChiTham(
            Vector3 spawnPos, Material mat, Tilemap worldFarmMap, TileLib lib, Texture2D maskTex)
        {
            var go = new GameObject("Player_ChiTham");
            go.transform.position = spawnPos;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = "Objects";
            sr.sortingOrder = 0; // Same sortingOrder as Objects props -> automatic CustomAxis (0,1,0) Y-sorting!
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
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

        private static Transform CreateEmptyChild(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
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
                string matPath = MaterialDir + "/MAT_Layer1_SpriteLitDefault.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, matPath); }
                return mat;
            }
            return null;
        }

        private static void EnsureFolders()
        {
            foreach (var f in new[] { DataRoot, GeneratedTileDir, MaterialDir, PaletteDir, "Assets/_Project/Scenes" })
                if (!Directory.Exists(f)) Directory.CreateDirectory(f);
            AssetDatabase.Refresh();
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            int existing = scenes.FindIndex(s => s.path == scenePath);
            if (existing >= 0)
            {
                scenes[existing].enabled = true;
            }
            else
            {
                scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void VerifyFarmSoilRuleTile(TileLib lib)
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
                if (centerSp == null || centerSp.name != "t_3_3")
                    throw new InvalidOperationException("[Overworld448_Layer1] FarmSoilRuleTile check FAILED!");
                Debug.Log("[Overworld448_Layer1] FarmSoilRuleTile 3x3 check PASS (center=" + centerSp.name + ")");
            }
            finally
            {
                EditorSceneManager.CloseScene(testScene, true);
            }
        }

        private static void VerifyChunkStreamingNoPopIn(
            ChunkStreamingController streamer, GameObject player, Camera cam, ChunkStreamingController.ChunkEntry[] entries)
        {
            var so = new SerializedObject(streamer);
            var showAllProp = so.FindProperty("showAllChunksInEditMode");
            Vector3 origPlayerPos = player.transform.position;
            Vector3 origCamPos = cam.transform.position;
            try
            {
                showAllProp.boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();

                // Start in center of Chunk (2, 2) [x:128..192, y:128..192]
                player.transform.position = new Vector3(160f, 160f, 0f);
                cam.transform.position = new Vector3(160f, 160f, -10f);
                streamer.RefreshActiveChunks(force: true);

                // Walk north inside Chunk (2, 2) up to y=191.5 (0.5 tiles before Chunk (2, 3) border) WITHOUT calling force=true!
                player.transform.position = new Vector3(160f, 191.5f, 0f);
                cam.transform.position = new Vector3(160f, 191.5f, -10f);
                streamer.RefreshActiveChunks(force: false);

                bool CheckActive(int cx, int cy) => entries[cy * ChunksX + cx].root.activeSelf;
                if (!CheckActive(2, 3) || !CheckActive(3, 2) || !CheckActive(2, 1) || !CheckActive(1, 2))
                    throw new InvalidOperationException("[Overworld448_Layer1] ChunkStreaming no-pop-in check FAILED! Adjacent chunk was NOT preloaded!");

                Debug.Log($"[Overworld448_Layer1] ChunkStreaming BUG_01 regression check PASS (activeChunks={streamer.ActiveChunkCount}, all 4 border neighbors preloaded BEFORE crossing!)");
            }
            finally
            {
                player.transform.position = origPlayerPos;
                cam.transform.position = origCamPos;
                showAllProp.boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
                streamer.RefreshActiveChunks(force: true);
            }
        }

        // =========================================================================
        // 7. REAL UNITY URP 2D CAMERA VERIFICATION SCREENSHOTS (EXACT 1:1 C01..C10 + OVERVIEW!)
        // =========================================================================
        private static void CaptureVerificationShots(
            Camera cam, PixelPerfectCamera ppCam, ChunkStreamingController streamer, GameObject player, string outDir)
        {
            bool prevPP = ppCam.enabled;
            ppCam.enabled = false;
            Vector3 origCamPos = cam.transform.position;
            float origOrtho = cam.orthographicSize;

            void Snap(string fileName, float cx, float cy, float ortho, int resW, int resH)
            {
                cam.transform.position = new Vector3(cx, cy, -10f);
                cam.orthographicSize = ortho;
                streamer.RefreshActiveChunks(force: true);

                var rt = new RenderTexture(resW, resH, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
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
                Debug.Log("[Overworld448_Layer1] Captured " + Path.Combine(outDir, fileName));
            }

            // Exact 1:1 pixel match to our 8 approved C01..C08 close-ups + 2 dedicated BUG_02 winding-river corner audits!
            Snap("UNITY_C01_StarterFarm_ChiTham.png",       112f + 18f, 155f + 12f, 12f, 1152, 768);
            Snap("UNITY_C02_CentralIsland_Arch.png",        182f + 18f, 154f + 12f, 12f, 1152, 768);
            Snap("UNITY_C03_EastIsland_Plank.png",          244f + 18f, 154f + 12f, 12f, 1152, 768);
            Snap("UNITY_C04_FarmSouth_VertBridge.png",      128f + 18f, 118f + 12f, 12f, 1152, 768);
            Snap("UNITY_C05_NorthRapids_Arch.png",          184f + 18f, 234f + 12f, 12f, 1152, 768);
            Snap("UNITY_C06_WestLake_Islets.png",            74f + 18f, 138f + 12f, 12f, 1152, 768);
            Snap("UNITY_C07_EastStrait_VertBridge.png",     284f + 18f, 127f + 12f, 12f, 1152, 768);
            Snap("UNITY_C08_SouthRapids_Arch.png",          208f + 18f,  39f + 12f, 12f, 1152, 768);
            Snap("UNITY_C09_WestRiver_RoundedCorners.png",   62f + 18f, 210f + 12f, 12f, 1152, 768);
            Snap("UNITY_C10_SouthRiver_RoundedCorners.png", 212f + 18f,  85f + 12f, 12f, 1152, 768);

            // Full 448 x 320 World Overview!
            Snap("UNITY_00_FullMap_448x320_Overview.png", MapW * 0.5f, MapH * 0.5f, MapH * 0.5f, 1792, 1280);

            cam.transform.position = origCamPos;
            cam.orthographicSize = origOrtho;
            ppCam.enabled = prevPP;
            streamer.RefreshActiveChunks(force: true);
        }
    }
}
