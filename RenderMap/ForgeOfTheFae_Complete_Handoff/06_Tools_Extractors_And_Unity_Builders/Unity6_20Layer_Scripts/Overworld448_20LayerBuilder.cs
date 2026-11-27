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
    /// Overworld 448 x 320 (7 x 5 = 35 Chunks of 64 x 64) — Authentic 20-Layer Forge of the Fae Architecture Builder (Unity 6 URP 2D).
    /// Consumes WorldData_448x320_20Layer.bin (RM20 v2 with tile flipFlags + propFlipX):
    ///   - Seamlessly merges WestEntrance + Lakeside + ShadyGlen at strict 2-level elevation (1 Ground + 1 Mountain Tier)
    ///   - Valley V2 Pebble Trail dirt + Natural Granite Grey grass-topped cliffs & boulders + Valley 4x4 Rounded Dry/Wet FarmSoilRuleTile
    ///   - 20 Tilemap layers per chunk (Cliffs + NorthCliffs separated, 2-tone Grass Light/Shadow, 4-frame Animated Water/Waterfalls, Bridges)
    ///   - Lush wildflowers, mushrooms, ferns, bushes, paired boulders + RockShadows, 4f WaterRockAnimator2D, 8 wooden bridges, signposts & playable Chi Tham!
    /// </summary>
    public static class Overworld448_20LayerBuilder
    {
        private const int PPU = 32;
        private const int MapW = 448;
        private const int MapH = 320;
        private const int ChunkSize = 64;
        private const int ChunksX = MapW / ChunkSize; // 7
        private const int ChunksY = MapH / ChunkSize; // 5

        private const string PackRoot = "Assets/_Project/Art/Tilesets/Overworld_01A_32px";
        private const string TilesRoot = PackRoot + "/01_Tiles";
        private const string CharPath = "Assets/_Project/Art/Characters/chitham_8dir_walk_32x64_PPU32.png";
        private const string DataRoot = "Assets/_Project/Data/Overworld_448x320";
        private const string BinPath = DataRoot + "/WorldData_448x320_20Layer.bin";
        private const string MaskPath = DataRoot + "/WorldData_448x320_MasterMask.png";
        private const string GeneratedTileDir = DataRoot + "/Tiles_20Layer";
        private const string PaletteDir = DataRoot + "/TilePalettes";
        private const string ScenePath = "Assets/_Project/Scenes/01_Overworld_448x320_20Layer.unity";

        private const byte SH_CLIFFS = 1;
        private const byte SH_CLIFFS_GRASS = 2;
        private const byte SH_WATER = 3;
        private const byte SH_GRASS = 4;
        private const byte SH_GRASS_MID = 5;
        private const byte SH_TUFTS = 6;
        private const byte SH_FLOWERS = 7;
        private const byte SH_BRIDGE = 8;

        private static readonly Dictionary<byte, string> SheetAssetPaths = new Dictionary<byte, string>
        {
            { SH_CLIFFS,       TilesRoot + "/wildernessTilesCliffs.png" },
            { SH_CLIFFS_GRASS, TilesRoot + "/wildernessTilesCliffsGrass.png" },
            { SH_WATER,        TilesRoot + "/wildernessTilesCliffsWater.png" },
            { SH_GRASS,        TilesRoot + "/wildernessTilesGrass.png" },
            { SH_GRASS_MID,    TilesRoot + "/wildernessTilesGrass_MidTone01A.png" },
            { SH_TUFTS,        TilesRoot + "/wildernessTilesGrass_Tufts01A.png" },
            { SH_FLOWERS,      TilesRoot + "/wildernessTilesFlowers.png" },
            { SH_BRIDGE,       TilesRoot + "/wildernessTilesBridge.png" }
        };

        private const string SoilDryTexPath = TilesRoot + "/FARM_Soil_01A_Dry_16tile.png";
        private const string SoilWetTexPath = TilesRoot + "/FARM_Soil_01A_Wet_16tile.png";

        [MenuItem("RenderMap/3. Build 448x320 Overworld 20-Layer (35 Chunks, Valley V2)")]
        public static void BuildMenu()
        {
            BuildScene(captureScreenshots: false, screenshotOutDir: null);
            Debug.Log("[Overworld448_20L] Built 20-Layer 448x320 Overworld (35 Chunks, Valley V2) at " + ScenePath);
        }

        [MenuItem("RenderMap/3B. Build 448x320 20-Layer + Export 6 Unity Preview PNGs")]
        public static void BuildAndCaptureMenu()
        {
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Overworld448_20Layer_Shots"));
            BuildScene(captureScreenshots: true, screenshotOutDir: outDir);
            Debug.Log("[Overworld448_20L] Built + Captured 6 Unity Preview PNGs -> " + outDir);
        }

        public static void BuildAndCaptureCLI()
        {
            string outDir = Environment.GetEnvironmentVariable("OVERWORLD_SHOT_DIR");
            if (string.IsNullOrEmpty(outDir))
                outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Overworld448_20Layer_Shots"));
            BuildScene(captureScreenshots: true, screenshotOutDir: outDir);
            Debug.Log("[Overworld448_20L] CLI Build + Verification + Capture COMPLETE -> " + outDir);
        }

        private sealed class CompiledProp
        {
            public string relPath;
            public float ux, uy;
            public string sortLayer;
            public int sortOrder;
            public bool anim4f;
            public bool flipX;
        }

        private sealed class CompiledLayer
        {
            public string name;
            public int sortOrder;
            public List<(ushort ux, ushort uy, byte sh, byte c, byte r, byte flip)> tiles = new List<(ushort, ushort, byte, byte, byte, byte)>();
        }

        private sealed class CompiledWorld
        {
            public int w, h;
            public List<CompiledLayer> layers = new List<CompiledLayer>();
            public byte[] cellFlags;
            public List<CompiledProp> props = new List<CompiledProp>();
        }

        private static CompiledWorld LoadBinary(string diskPath)
        {
            if (!File.Exists(diskPath))
                throw new FileNotFoundException("Missing compiled 20-layer map binary: " + diskPath);

            var cw = new CompiledWorld();
            using (var br = new BinaryReader(File.OpenRead(diskPath)))
            {
                int magic = br.ReadInt32();
                if (magic != 0x30324D52) throw new InvalidDataException("Invalid RM20 binary magic!");
                int ver = br.ReadInt32();
                cw.w = br.ReadInt32();
                cw.h = br.ReadInt32();
                int layerCount = br.ReadInt32();
                for (int l = 0; l < layerCount; l++)
                {
                    var cl = new CompiledLayer
                    {
                        name = br.ReadString(),
                        sortOrder = br.ReadInt32()
                    };
                    int count = br.ReadInt32();
                    cl.tiles.Capacity = count;
                    for (int i = 0; i < count; i++)
                    {
                        ushort ux = br.ReadUInt16();
                        ushort uy = br.ReadUInt16();
                        byte sh = br.ReadByte();
                        byte c = br.ReadByte();
                        byte r = br.ReadByte();
                        byte fl = ver >= 2 ? br.ReadByte() : (byte)0;
                        cl.tiles.Add((ux, uy, sh, c, r, fl));
                    }
                    cw.layers.Add(cl);
                }
                int cellCount = br.ReadInt32();
                cw.cellFlags = br.ReadBytes(cellCount);
                int propCount = br.ReadInt32();
                cw.props.Capacity = propCount;
                for (int i = 0; i < propCount; i++)
                {
                    cw.props.Add(new CompiledProp
                    {
                        relPath = br.ReadString().Replace('\\', '/'),
                        ux = br.ReadSingle(),
                        uy = br.ReadSingle(),
                        sortLayer = br.ReadString(),
                        sortOrder = br.ReadInt32(),
                        anim4f = br.ReadBoolean(),
                        flipX = ver >= 2 && br.ReadBoolean()
                    });
                }
            }
            return cw;
        }

        public static void BuildScene(bool captureScreenshots, string screenshotOutDir)
        {
            EnsureFolders();
            QualitySettings.antiAliasing = 0;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;

            string binDiskPath = Path.Combine(Directory.GetCurrentDirectory(), BinPath);
            var world = LoadBinary(binDiskPath);
            Debug.Log($"[Overworld448_20L] Loaded RM20 binary: {world.w}x{world.h}, {world.layers.Count} layers, {world.props.Count} props.");

            // 1. Configure PPU 32 Pixel-Perfect Sprite Importers (Sheets, Props, Character, MasterMask)
            ConfigureAllImporters(world);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 2. Create fresh Scene
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 3. Build Tile, AnimatedTile (4f Water), Valley FarmSoilRuleTile, and Official Tile Palette assets
            var tileLookup = BuildTileAssets(out FarmSoilRuleTile soilDry, out FarmSoilRuleTile soilWet, out Tile colliderTile);
            BuildOfficialTilePalette(tileLookup, soilDry, soilWet);
            AssetDatabase.SaveAssets();

            // 4. Setup Main PixelPerfectCamera (640x360, PPU 32, orthoSize = 5.625) centered on Starter Farm!
            var mainCamGo = new GameObject("Main Camera");
            mainCamGo.tag = "MainCamera";
            mainCamGo.transform.position = new Vector3(131.5f, 165.5f, -10f);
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

            // 5. Neutral Daylight URP 2D Global Light (preserves 100% locked Valley V2 + Granite Grey colors!)
            var lightRoot = new GameObject("Lighting_URP2D");
            var globalLightGo = new GameObject("GlobalLight2D");
            globalLightGo.transform.SetParent(lightRoot.transform);
            var globalLight = globalLightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.color = Color.white;
            globalLight.intensity = 1.0f;

            Material spriteLitMat = FindDefaultSpriteLitMaterial();

            // 6. Build Master Grid + Global Farm Soil Layer + 7x5 = 35 Chunks x 20 Authentic Layers!
            var worldRoot = new GameObject("World_448x320_20Layer_Grid");
            var grid = worldRoot.AddComponent<Grid>();
            grid.cellLayout = GridLayout.CellLayout.Rectangle;
            grid.cellSize = new Vector3(1f, 1f, 0f);
            grid.cellGap = Vector3.zero;

            var streamer = worldRoot.AddComponent<ChunkStreamingController>();
            var worldFarmMap = CreateTilemapChild(worldRoot.transform, "TM_WorldFarmSoil", "Default", 11, spriteLitMat);

            int numChunks = ChunksX * ChunksY;
            int numLayers = world.layers.Count;
            var chunkEntries = new ChunkStreamingController.ChunkEntry[numChunks];
            var chunkTilemaps = new Tilemap[numChunks, numLayers];
            var chunkColMaps = new Tilemap[numChunks];
            var chunkPropsRoots = new Transform[numChunks];

            for (int cy = 0; cy < ChunksY; cy++)
            {
                for (int cx = 0; cx < ChunksX; cx++)
                {
                    int cIdx = cy * ChunksX + cx;
                    var cGo = new GameObject($"Chunk_{cx}_{cy}");
                    cGo.transform.SetParent(worldRoot.transform, false);
                    chunkEntries[cIdx] = new ChunkStreamingController.ChunkEntry { cx = cx, cy = cy, root = cGo };

                    for (int l = 0; l < numLayers; l++)
                    {
                        var cl = world.layers[l];
                        string sLayer = cl.name.IndexOf("Bridge1", StringComparison.OrdinalIgnoreCase) >= 0 ? "Bridges" : "Default";
                        chunkTilemaps[cIdx, l] = CreateTilemapChild(cGo.transform, cl.name, sLayer, cl.sortOrder, spriteLitMat);
                    }
                    chunkColMaps[cIdx] = CreateCollisionTilemapChild(cGo.transform, "TM_Collision");

                    var pGo = new GameObject("Props_Rocks_Flora_Bridges");
                    pGo.transform.SetParent(cGo.transform, false);
                    chunkPropsRoots[cIdx] = pGo.transform;
                }
            }

            // 7. Batch-Populate ALL 20 Tilemap Layers across 35 Chunks using SetTiles + RM20 v2 flip transforms!
            for (int l = 0; l < numLayers; l++)
            {
                var cl = world.layers[l];
                var perChunkPos = new List<Vector3Int>[numChunks];
                var perChunkTiles = new List<TileBase>[numChunks];
                var perChunkFlips = new List<(Vector3Int pos, byte fl)>[numChunks];
                for (int c = 0; c < numChunks; c++)
                {
                    perChunkPos[c] = new List<Vector3Int>();
                    perChunkTiles[c] = new List<TileBase>();
                    perChunkFlips[c] = new List<(Vector3Int, byte)>();
                }

                foreach (var t in cl.tiles)
                {
                    if (!tileLookup.TryGetValue((t.sh, t.c, t.r), out var tb) || tb == null) continue;
                    int cIdx = (t.uy / ChunkSize) * ChunksX + (t.ux / ChunkSize);
                    var pos = new Vector3Int(t.ux, t.uy, 0);
                    perChunkPos[cIdx].Add(pos);
                    perChunkTiles[cIdx].Add(tb);
                    if (t.flip != 0) perChunkFlips[cIdx].Add((pos, t.flip));
                }

                for (int c = 0; c < numChunks; c++)
                {
                    if (perChunkPos[c].Count > 0)
                    {
                        var tm = chunkTilemaps[c, l];
                        tm.SetTiles(perChunkPos[c].ToArray(), perChunkTiles[c].ToArray());
                        foreach (var fl in perChunkFlips[c])
                        {
                            var mat = Matrix4x4.TRS(Vector3.zero, Quaternion.identity,
                                new Vector3((fl.fl & 1) != 0 ? -1f : 1f, (fl.fl & 2) != 0 ? -1f : 1f, 1f));
                            tm.SetTransformMatrix(fl.pos, mat);
                        }
                    }
                }
            }

            // 8. Populate Collision Tilemaps + Starter Farm Valley Dry/Wet Demo Plots!
            var colPosPerChunk = new List<Vector3Int>[numChunks];
            for (int c = 0; c < numChunks; c++) colPosPerChunk[c] = new List<Vector3Int>();

            for (int uy = 0; uy < MapH; uy++)
            {
                for (int ux = 0; ux < MapW; ux++)
                {
                    byte flags = world.cellFlags[uy * MapW + ux];
                    int cIdx = (uy / ChunkSize) * ChunksX + (ux / ChunkSize);
                    if ((flags & 1) != 0)
                        colPosPerChunk[cIdx].Add(new Vector3Int(ux, uy, 0));
                }
            }
            // Valley-style Starter Farm plots (ux=124..138, uy=160..164): 5x5 Dry + Solo 1x1 Dry/Wet + 5x5 Watered!
            for (int uy = 160; uy <= 164; uy++)
                for (int ux = 124; ux <= 128; ux++)
                    worldFarmMap.SetTile(new Vector3Int(ux, uy, 0), soilDry);
            worldFarmMap.SetTile(new Vector3Int(131, 163, 0), soilDry);
            worldFarmMap.SetTile(new Vector3Int(131, 161, 0), soilWet);
            for (int uy = 160; uy <= 164; uy++)
                for (int ux = 134; ux <= 138; ux++)
                    worldFarmMap.SetTile(new Vector3Int(ux, uy, 0), soilWet);

            for (int c = 0; c < numChunks; c++)
            {
                if (colPosPerChunk[c].Count > 0)
                {
                    var colTiles = new TileBase[colPosPerChunk[c].Count];
                    for (int i = 0; i < colTiles.Length; i++) colTiles[i] = colliderTile;
                    chunkColMaps[c].SetTiles(colPosPerChunk[c].ToArray(), colTiles);
                }
            }

            // 9. Place ALL Props (Bridges Base/Overhead, Paired Rocks + RockShadows, 4f Water Rocks, Wildflowers, Mushrooms, Campsites, Signposts!)
            var spriteCache = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
            Sprite LoadPropSprite(string rel)
            {
                if (spriteCache.TryGetValue(rel, out var sp)) return sp;
                sp = AssetDatabase.LoadAssetAtPath<Sprite>(PackRoot + "/" + rel);
                spriteCache[rel] = sp;
                return sp;
            }

            int propIdx = 0;
            foreach (var p in world.props)
            {
                var sp = LoadPropSprite(p.relPath);
                if (sp == null) continue;
                int cx = Mathf.Clamp(Mathf.FloorToInt(p.ux) / ChunkSize, 0, ChunksX - 1);
                int cy = Mathf.Clamp(Mathf.FloorToInt(p.uy) / ChunkSize, 0, ChunksY - 1);
                int cIdx = cy * ChunksX + cx;

                var go = new GameObject($"{Path.GetFileNameWithoutExtension(p.relPath)}_{propIdx++}");
                go.transform.SetParent(chunkPropsRoots[cIdx], false);
                go.transform.position = new Vector3(p.ux, p.uy, 0f);

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sp;
                sr.sortingLayerName = p.sortLayer;
                sr.sortingOrder = p.sortOrder;
                sr.flipX = p.flipX;
                if (spriteLitMat != null) sr.sharedMaterial = spriteLitMat;

                if (p.anim4f && p.relPath.EndsWith("a.png", StringComparison.OrdinalIgnoreCase))
                {
                    string prefix = p.relPath.Substring(0, p.relPath.Length - 5);
                    var frames = new Sprite[4];
                    string[] suf = { "a.png", "b.png", "c.png", "d.png" };
                    for (int f = 0; f < 4; f++)
                        frames[f] = LoadPropSprite(prefix + suf[f]) ?? sp;
                    var anim = go.AddComponent<WaterRockAnimator2D>();
                    anim.Configure(frames, 4.5f);
                }
            }

            // 10. Compress bounds & generate CompositeCollider2D per chunk
            for (int c = 0; c < numChunks; c++)
            {
                for (int l = 0; l < numLayers; l++)
                    chunkTilemaps[c, l].CompressBounds();
                chunkColMaps[c].CompressBounds();
                var comp = chunkColMaps[c].GetComponent<CompositeCollider2D>();
                if (comp != null) comp.GenerateGeometry();
            }
            worldFarmMap.CompressBounds();
            worldFarmMap.RefreshAllTiles();

            // 11. Spawn playable Chi Tham at Starter Homestead
            var maskTex = AssetDatabase.LoadAssetAtPath<Texture2D>(MaskPath);
            var playerGo = SpawnChiTham(new Vector3(131.5f, 166.5f, 0f), spriteLitMat, worldFarmMap, soilDry, soilWet, maskTex);
            camFollow.Configure(playerGo.transform, new Rect(0f, 0f, MapW, MapH));
            streamer.Configure(playerGo.transform, ChunksX, ChunksY, ChunkSize, chunkEntries);

            // Save Scene, Register Build Settings & Verify FarmSoilRuleTile 3x3
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterSceneInBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            VerifyFarmSoilRuleTile(soilDry, soilWet);

            // 12. Capture 6 Live Unity URP 2D Camera Verification Shots!
            if (captureScreenshots && !string.IsNullOrEmpty(screenshotOutDir))
            {
                Directory.CreateDirectory(screenshotOutDir);
                CaptureVerificationShots(mainCam, ppCam, streamer, playerGo, screenshotOutDir);
            }
        }

        private static void RegisterSceneInBuildSettings(string scenePath)
        {
            var list = EditorBuildSettings.scenes.ToList();
            if (!list.Any(s => string.Equals(s.path, scenePath, StringComparison.OrdinalIgnoreCase)))
            {
                list.Insert(0, new EditorBuildSettingsScene(scenePath, true));
                EditorBuildSettings.scenes = list.ToArray();
            }
        }

        // =====================================================================
        // IMPORTERS
        // =====================================================================
        private static void ConfigureAllImporters(CompiledWorld world)
        {
            foreach (var kv in SheetAssetPaths)
                if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), kv.Value)))
                    ConfigureTileSheet32(kv.Value);
            ConfigureTileSheet32(SoilDryTexPath);
            ConfigureTileSheet32(SoilWetTexPath);

            var propSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in world.props)
            {
                propSet.Add(p.relPath);
                if (p.anim4f && p.relPath.EndsWith("a.png", StringComparison.OrdinalIgnoreCase))
                {
                    string prefix = p.relPath.Substring(0, p.relPath.Length - 5);
                    propSet.Add(prefix + "b.png");
                    propSet.Add(prefix + "c.png");
                    propSet.Add(prefix + "d.png");
                }
            }
            foreach (var rel in propSet)
                ConfigureSingleSprite(PackRoot + "/" + rel, Vector2.zero);

            ConfigureChiThamImporter();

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

        private static void ConfigureChiThamImporter()
        {
            var imp = AssetImporter.GetAtPath(CharPath) as TextureImporter;
            if (imp == null) return;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Multiple;
            imp.spritePixelsPerUnit = PPU;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.alphaIsTransparency = true;

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dp = factory.GetSpriteEditorDataProviderFromObject(imp);
            dp.InitSpriteEditorDataProvider();
            var existing = dp.GetSpriteRects();
            if (existing == null || existing.Length < 32)
            {
                string diskPath = Path.Combine(Directory.GetCurrentDirectory(), CharPath);
                var tmp = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tmp.LoadImage(File.ReadAllBytes(diskPath));
                int w = tmp.width, h = tmp.height;
                UnityEngine.Object.DestroyImmediate(tmp);

                int cols = Mathf.Max(1, w / 32), rows = Mathf.Max(1, h / 64);
                var rects = new List<SpriteRect>();
                for (int r = 0; r < rows; r++)
                    for (int c = 0; c < cols; c++)
                        rects.Add(new SpriteRect
                        {
                            name = $"chitham_{r}_{c}",
                            spriteID = GUID.Generate(),
                            rect = new Rect(c * 32, h - (r + 1) * 64, 32, 64),
                            alignment = SpriteAlignment.BottomCenter,
                            pivot = new Vector2(0.5f, 0f)
                        });
                dp.SetSpriteRects(rects.ToArray());
                dp.Apply();
            }
            imp.SaveAndReimport();
        }

        private static void ConfigureSingleSprite(string assetPath, Vector2 pivot)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = PPU;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.maxTextureSize = 4096;
            imp.alphaIsTransparency = true;
            var s = new TextureImporterSettings();
            imp.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            s.spritePivot = pivot;
            imp.SetTextureSettings(s);
            imp.SaveAndReimport();
        }

        private static void ConfigureTileSheet32(string assetPath)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) throw new InvalidOperationException("Missing tileset texture: " + assetPath);

            string diskPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
            var tmp = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tmp.LoadImage(File.ReadAllBytes(diskPath));
            int w = tmp.width, h = tmp.height;
            Color32[] pixels = tmp.GetPixels32();
            UnityEngine.Object.DestroyImmediate(tmp);

            int cols = w / 32, rows = h / 32;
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
            var dp = factory.GetSpriteEditorDataProviderFromObject(imp);
            dp.InitSpriteEditorDataProvider();

            var existingIds = new Dictionary<string, GUID>();
            var existingRects = dp.GetSpriteRects();
            if (existingRects != null)
                foreach (var er in existingRects)
                    if (!string.IsNullOrEmpty(er.name)) existingIds[er.name] = er.spriteID;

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
                        int rb = (unityY + dy) * w + unityX;
                        for (int dx = 0; dx < 32; dx++)
                            if (pixels[rb + dx].a > 0) { hasOpaque = true; break; }
                    }
                    if (!hasOpaque) continue;
                    string spName = $"t_{c}_{r}";
                    rects.Add(new SpriteRect
                    {
                        name = spName,
                        spriteID = existingIds.TryGetValue(spName, out var id) ? id : GUID.Generate(),
                        rect = new Rect(unityX, unityY, 32, 32),
                        alignment = SpriteAlignment.Center,
                        pivot = new Vector2(0.5f, 0.5f)
                    });
                }
            }
            dp.SetSpriteRects(rects.ToArray());
            dp.Apply();
            imp.SaveAndReimport();
        }

        // =====================================================================
        // TILE & ANIMATED TILE ASSETS
        // =====================================================================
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

        private static Dictionary<(byte, byte, byte), TileBase> BuildTileAssets(
            out FarmSoilRuleTile soilDry, out FarmSoilRuleTile soilWet, out Tile colliderTile)
        {
            var dict = new Dictionary<(byte, byte, byte), TileBase>();
            var prefixes = new Dictionary<byte, string> {
                { SH_CLIFFS, "CD" }, { SH_CLIFFS_GRASS, "CG" }, { SH_GRASS, "GL" },
                { SH_GRASS_MID, "GM" }, { SH_TUFTS, "GT" }, { SH_FLOWERS, "FL" }, { SH_BRIDGE, "BR" }
            };

            Sprite colliderSp = null;
            foreach (var kv in SheetAssetPaths)
            {
                if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), kv.Value))) continue;
                var spMap = LoadSpriteMap(kv.Value);
                if (kv.Key == SH_WATER)
                {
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
                            dict[(SH_WATER, (byte)c, (byte)r)] = GetOrCreateAnimatedTile($"WA_{c}_{r}", frames, 4.5f);
                        }
                    }
                }
                else
                {
                    string pref = prefixes[kv.Key];
                    foreach (var spKv in spMap)
                    {
                        if (!spKv.Key.StartsWith("t_")) continue;
                        var parts = spKv.Key.Split('_');
                        byte c = byte.Parse(parts[1]), r = byte.Parse(parts[2]);
                        dict[(kv.Key, c, r)] = GetOrCreateTile($"{pref}_{c}_{r}", spKv.Value);
                        if (kv.Key == SH_GRASS && c == 1 && r == 1) colliderSp = spKv.Value;
                    }
                }
            }

            soilDry = BuildFarmSoilRuleTile("RT_FarmSoil_01A_Dry", SoilDryTexPath, false);
            soilWet = BuildFarmSoilRuleTile("RT_FarmSoil_01A_Wet", SoilWetTexPath, true);
            colliderTile = GetOrCreateTile("SYS_GridCollider", colliderSp, Tile.ColliderType.Grid);
            return dict;
        }

        private static FarmSoilRuleTile BuildFarmSoilRuleTile(string assetName, string texPath, bool isWatered)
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
                bool hasN = (mask & 1) != 0, hasE = (mask & 2) != 0, hasS = (mask & 4) != 0, hasW = (mask & 8) != 0;
                Sprite sp = spMap[$"t_{mask % 4}_{mask / 4}"];
                rt.m_TilingRules.Add(new RuleTile.TilingRule
                {
                    m_Sprites = new[] { sp },
                    m_Output = RuleTile.TilingRuleOutput.OutputSprite.Single,
                    m_RuleTransform = RuleTile.TilingRuleOutput.Transform.Fixed,
                    m_ColliderType = Tile.ColliderType.None,
                    m_NeighborPositions = new List<Vector3Int> { new Vector3Int(0, 1, 0), new Vector3Int(1, 0, 0), new Vector3Int(0, -1, 0), new Vector3Int(-1, 0, 0) },
                    m_Neighbors = new List<int> {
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

        private static void BuildOfficialTilePalette(Dictionary<(byte, byte, byte), TileBase> tiles, FarmSoilRuleTile soilDry, FarmSoilRuleTile soilWet)
        {
            string palPath = PaletteDir + "/Overworld_01A_20Layer_Palette.prefab";
            if (File.Exists(palPath)) AssetDatabase.DeleteAsset(palPath);
            var palGo = GridPaletteUtility.CreateNewPalette(PaletteDir, "Overworld_01A_20Layer_Palette",
                GridLayout.CellLayout.Rectangle, GridPalette.CellSizing.Automatic, new Vector3(1f, 1f, 0f), GridLayout.CellSwizzle.XYZ);
            if (palGo != null)
            {
                var tm = palGo.GetComponentInChildren<Tilemap>();
                if (tm != null)
                {
                    TileBase Get(byte s, byte c, byte r) => tiles.TryGetValue((s, c, r), out var t) ? t : null;
                    tm.SetTile(new Vector3Int(0, 0, 0), Get(SH_GRASS, 1, 1));
                    tm.SetTile(new Vector3Int(1, 0, 0), Get(SH_GRASS, 17, 1));
                    tm.SetTile(new Vector3Int(2, 0, 0), Get(SH_CLIFFS, 2, 2));
                    tm.SetTile(new Vector3Int(3, 0, 0), Get(SH_WATER, 2, 2));
                    tm.SetTile(new Vector3Int(4, 0, 0), soilDry);
                    tm.SetTile(new Vector3Int(5, 0, 0), soilWet);
                    tm.SetTile(new Vector3Int(6, 0, 0), Get(SH_CLIFFS_GRASS, 2, 4));
                    tm.SetTile(new Vector3Int(7, 0, 0), Get(SH_CLIFFS_GRASS, 2, 0));
                    tm.SetTile(new Vector3Int(8, 0, 0), Get(SH_CLIFFS, 1, 7));
                    EditorUtility.SetDirty(tm);
                }
                PrefabUtility.SavePrefabAsset(palGo);
            }
        }

        private static void VerifyFarmSoilRuleTile(FarmSoilRuleTile dry, FarmSoilRuleTile wet)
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
                        tm.SetTile(new Vector3Int(x, y, 0), x == 2 ? (TileBase)wet : dry);
                tm.RefreshAllTiles();
                Sprite centerSp = tm.GetSprite(new Vector3Int(1, 1, 0));
                if (centerSp == null || centerSp.name != "t_3_3")
                    throw new InvalidOperationException("[Overworld448_20L] FarmSoilRuleTile 3x3 check FAILED!");
                Debug.Log("[Overworld448_20L] Verified FarmSoilRuleTile 3x3 Dry+Wet seamless merge PASS!");
            }
            finally { EditorSceneManager.CloseScene(testScene, true); }
        }

        private static GameObject SpawnChiTham(Vector3 pos, Material mat, Tilemap farmMap, FarmSoilRuleTile dry, FarmSoilRuleTile wet, Texture2D maskTex)
        {
            var go = new GameObject("Player_ChiTham");
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = "Objects";
            sr.sortingOrder = 0;
            if (mat != null) sr.sharedMaterial = mat;

            Sprite[] walkSprites = AssetDatabase.LoadAllAssetsAtPath(CharPath)
                .OfType<Sprite>().OrderByDescending(s => Mathf.RoundToInt(s.rect.y)).ThenBy(s => Mathf.RoundToInt(s.rect.x)).ToArray();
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
            var farmInt = go.AddComponent<ChunkedFarmSoilInteractor>();
            farmInt.Configure(farmMap, dry, wet, maskTex);
            return go;
        }

        private static Tilemap CreateTilemapChild(Transform parent, string name, string sortLayer, int sortOrder, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tm = go.AddComponent<Tilemap>();
            var tr = go.AddComponent<TilemapRenderer>();
            tr.sortingLayerName = sortLayer;
            tr.sortingOrder = sortOrder;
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
                string matPath = DataRoot + "/MAT_Overworld_SpriteLit2D.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, matPath); }
                return mat;
            }
            return null;
        }

        private static void EnsureFolders()
        {
            foreach (var f in new[] { DataRoot, GeneratedTileDir, PaletteDir, "Assets/_Project/Scenes" })
                if (!Directory.Exists(f)) Directory.CreateDirectory(f);
            AssetDatabase.Refresh();
        }

        private static void CaptureVerificationShots(Camera cam, PixelPerfectCamera ppCam, ChunkStreamingController streamer, GameObject player, string outDir)
        {
            bool prevPP = ppCam.enabled;
            ppCam.enabled = false;
            Vector3 origCamPos = cam.transform.position;
            float origOrtho = cam.orthographicSize;
            Vector3 origPlayerPos = player.transform.position;

            void Snap(string fileName, float x, float y, float ortho, int resW, int resH, bool movePlayer, float px = 0f, float py = 0f)
            {
                player.SetActive(movePlayer);
                if (movePlayer) player.transform.position = new Vector3(px, py, 0f);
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
                Debug.Log("[Overworld448_20L] Captured " + Path.Combine(outDir, fileName));
            }

            // 1. Starter Farm (Valley V2 Dirt + Valley Dry/Wet FarmSoil + Crates/Signpost + Chi Tham!)
            Snap("UNITY_FINAL_01_StarterFarm_ChiTham.png",   131.5f, 164f,  7.5f,  1280, 720, true,  131.5f, 166.2f);
            // 2. WestEntrance 5-Tier Waterfalls + Strict 2-Level Grass-Cliffs + Wildflowers!
            Snap("UNITY_FINAL_02_WestEntrance_Cascade.png",  216f,   232f,  10.5f, 1280, 720, true,  218.5f, 232.0f);
            // 3. Lakeside SE Cove + Mini Waterfall + Valley V2 Pebble Trail + Chi Tham!
            Snap("UNITY_FINAL_03_Lakeside_Cove_Play.png",    243f,   141f,  6.75f, 1280, 720, true,  243.5f, 140.2f);
            // 4. ShadyGlen Suspension Bridge + Wildflower Canyon + Granite Grey Cliffs + Chi Tham!
            Snap("UNITY_FINAL_04_ShadyGlen_Bridge.png",      234f,   80f,   8.5f,  1280, 720, true,  234.5f, 76.5f);
            // 5. East Bridge + Lush Wildflower/Mushroom Meadow + Grass-Topped Grey Hills + Signpost!
            Snap("UNITY_FINAL_05_EastBridge_LushMeadow.png", 290f,   152f,  10.0f, 1280, 720, true,  291.5f, 146.0f);
            // 6. Full 448 x 320 World Overview (all 35 chunks active!)
            foreach (Transform child in streamer.transform) child.gameObject.SetActive(true);
            Snap("UNITY_FINAL_06_FullMap_448x320.png",       MapW * 0.5f, MapH * 0.5f, MapH * 0.5f, 1792, 1280, false);

            player.SetActive(true);
            player.transform.position = origPlayerPos;
            cam.transform.position = origCamPos;
            cam.orthographicSize = origOrtho;
            ppCam.enabled = prevPP;
            streamer.RefreshActiveChunks(force: true);
        }
    }
}
