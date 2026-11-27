using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using AssetStudio;

public class ConsoleLogger : ILogger { public void Log(LoggerEvent e, string m, bool i) { } }

class Program
{
    static readonly string GameDataDir = @"C:\Program Files (x86)\Steam\steamapps\common\Forge of the Fae Demo\Forge of the Fae_Data";
    static readonly string Pack01ADir = @"C:\Users\JARVIS\.gemini\antigravity\scratch\RenderMap\RenderMap\ArtSource\CleanSlate_V2\Pack_Overworld_01A_32px\01_Tiles";
    static readonly string OutDir = @"C:\Users\JARVIS\.gemini\antigravity\brain\4ead2f35-c5c4-490e-80e9-ad3b6391e4d3\scratch\grammar";

    static readonly string[] TargetMaps = {
        "forestPathRiverBend",
        "forestPathShadyGlen",
        "forestPathLakeside",
        "forestPathWestEntrance",
        "forestPathRiverCrossing",
        "forestPathCaveEntrance"
    };

    static Dictionary<long, AssetStudio.Object> byId;

    class TileEntry { public int x, y; public uint spriteIdx, matrixIdx; public Sprite animFrame0; }
    class LayerData
    {
        public string path, name;
        public int sortingLayer, sortingOrder;
        public float offX, offY, tileAnchorX, tileAnchorY;
        public List<TileEntry> tiles = new List<TileEntry>();
        public List<Sprite> sprites = new List<Sprite>();
        public List<float[]> matrices = new List<float[]>();
    }

    static bool TryParseTilemap(AssetStudio.Object tmObj, LayerData layer)
    {
        var r = tmObj.reader;
        long endPos = r.byteStart + tmObj.byteSize;
        int[] tailSizes = { 12, 8, 16 };
        foreach (int animTail in tailSizes)
        {
            try
            {
                r.Reset();
                r.ReadInt32(); r.ReadInt64();
                r.ReadByte(); r.AlignStream();
                int tc = r.ReadInt32();
                if (tc < 0 || tc > 500000) return false;
                var tiles = new List<TileEntry>(tc);
                var byCoord = new Dictionary<long, TileEntry>();
                for (int i = 0; i < tc; i++)
                {
                    int x = r.ReadInt32(), y = r.ReadInt32(), z = r.ReadInt32();
                    uint ti = r.ReadUInt32(), si = r.ReadUInt32(), mi = r.ReadUInt32();
                    r.ReadUInt16(); r.ReadUInt16(); r.ReadUInt32();
                    var te = new TileEntry { x = x, y = y, spriteIdx = si, matrixIdx = mi };
                    tiles.Add(te);
                    byCoord[(((long)x) << 32) ^ ((uint)y)] = te;
                }
                int animCount = r.ReadInt32();
                if (animCount < 0 || animCount > 100000) continue;
                bool ok = true;
                for (int i = 0; i < animCount; i++)
                {
                    int ax = r.ReadInt32(), ay = r.ReadInt32(), az = r.ReadInt32();
                    int sc = r.ReadInt32();
                    if (sc < 0 || sc > 512 || r.Position + sc * 12 + animTail > endPos) { ok = false; break; }
                    Sprite firstSp = null;
                    for (int s = 0; s < sc; s++)
                    {
                        r.ReadInt32(); long pid = r.ReadInt64();
                        AssetStudio.Object o;
                        if (s == 0 && byId.TryGetValue(pid, out o)) firstSp = o as Sprite;
                    }
                    r.Position += animTail;
                    if (firstSp != null)
                    {
                        TileEntry te;
                        if (byCoord.TryGetValue((((long)ax) << 32) ^ ((uint)ay), out te)) te.animFrame0 = firstSp;
                    }
                }
                if (!ok) continue;
                int assetCount = r.ReadInt32();
                if (assetCount < 0 || assetCount > 50000 || r.Position + assetCount * 16 > endPos) continue;
                r.Position += assetCount * 16;
                int sprCount = r.ReadInt32();
                if (sprCount < 0 || sprCount > 50000 || r.Position + sprCount * 16 > endPos) continue;
                var sprites = new List<Sprite>(sprCount);
                for (int i = 0; i < sprCount; i++)
                {
                    r.ReadUInt32(); r.ReadInt32(); long pid = r.ReadInt64();
                    AssetStudio.Object o;
                    sprites.Add((pid != 0 && byId.TryGetValue(pid, out o)) ? (o as Sprite) : null);
                }
                int matCount = r.ReadInt32();
                if (matCount < 0 || matCount > 50000 || r.Position + matCount * 68 > endPos) continue;
                var matrices = new List<float[]>(matCount);
                for (int i = 0; i < matCount; i++)
                {
                    r.ReadUInt32();
                    float[] m = new float[16];
                    for (int j = 0; j < 16; j++) m[j] = r.ReadSingle();
                    matrices.Add(m);
                }
                int colCount = r.ReadInt32();
                if (colCount < 0 || colCount > 50000 || r.Position + colCount * 20 > endPos) continue;
                r.Position += colCount * 20;
                int goArrCount = r.ReadInt32();
                if (goArrCount < 0 || goArrCount > 50000 || r.Position + goArrCount * 16 > endPos) continue;
                r.Position += goArrCount * 16;
                float anchorX = 0f, anchorY = 0f;
                if (r.Position + 56 <= endPos)
                {
                    r.Position += 4 + 16 + 12 + 12;
                    anchorX = r.ReadSingle();
                    anchorY = r.ReadSingle();
                }
                layer.tiles = tiles;
                layer.sprites = sprites;
                layer.matrices = matrices;
                layer.tileAnchorX = anchorX;
                layer.tileAnchorY = anchorY;
                return true;
            }
            catch { }
        }
        return false;
    }

    static void CollectLayers(GameObject go, string parentPath, float px, float py, List<LayerData> layers)
    {
        string curPath = string.IsNullOrEmpty(parentPath) ? go.m_Name : (parentPath + "/" + go.m_Name);
        Transform tr = null;
        AssetStudio.Object tmObj = null, tmrObj = null;
        foreach (var pptr in go.m_Components)
        {
            AssetStudio.Object c;
            if (byId.TryGetValue(pptr.m_PathID, out c))
            {
                if (c.type == ClassIDType.Transform) tr = c as Transform;
                else if (c.type == ClassIDType.Tilemap) tmObj = c;
                else if (c.type == ClassIDType.TilemapRenderer) tmrObj = c;
            }
        }
        float nx = px + (tr != null ? tr.m_LocalPosition.X : 0);
        float ny = py + (tr != null ? tr.m_LocalPosition.Y : 0);

        if (tmObj != null && tmrObj != null)
        {
            if (curPath.IndexOf("FakeBoundary", StringComparison.OrdinalIgnoreCase) < 0 &&
                curPath.IndexOf("Collision", StringComparison.OrdinalIgnoreCase) < 0 &&
                curPath.IndexOf("Generated_Reflection", StringComparison.OrdinalIgnoreCase) < 0)
            {
                var ld = new LayerData { path = curPath, name = go.m_Name, offX = nx, offY = ny };
                tmrObj.reader.Reset();
                byte[] tb = tmrObj.reader.ReadBytes((int)tmrObj.byteSize);
                if (tb.Length >= 132)
                {
                    ld.sortingLayer = BitConverter.ToInt16(tb, 128);
                    ld.sortingOrder = BitConverter.ToInt16(tb, 130);
                }
                if (TryParseTilemap(tmObj, ld) && ld.tiles.Count > 0)
                    layers.Add(ld);
            }
        }

        if (tr != null && tr.m_Children != null)
        {
            foreach (var chPtr in tr.m_Children)
            {
                AssetStudio.Object chTrObj;
                if (byId.TryGetValue(chPtr.m_PathID, out chTrObj) && chTrObj is Transform)
                {
                    var chTr = (Transform)chTrObj;
                    AssetStudio.Object chGoObj;
                    if (byId.TryGetValue(chTr.m_GameObject.m_PathID, out chGoObj) && chGoObj is GameObject)
                        CollectLayers((GameObject)chGoObj, curPath, nx, ny, layers);
                }
            }
        }
    }

    static string ClassifyRole(string path)
    {
        string p = path.ToLowerInvariant();
        if (p.Contains("northcliff")) return "NorthCliffs";
        if (p.Contains("cliffgrasshack")) return "CliffGrassHack";
        if (p.Contains("cliff")) return "Cliffs";
        if (p.Contains("water") || p.Contains("underbridge")) return "Water";
        if (p.Contains("grassshadow")) return "GrassShadow";
        if (p.Contains("grass")) return "GrassLight";
        if (p.Contains("groundstack")) return "GroundStack";
        if (p.Contains("ground")) return "Ground";
        if (p.Contains("bridge")) return "Bridge";
        if (p.Contains("shadow")) return "RockShadows";
        if (p.Contains("decor")) return "Decor";
        return "Other";
    }

    static bool TryParseSpriteCoord(string sname, Dictionary<string, int> sheetCols, out string sheet, out int col, out int row)
    {
        sheet = null; col = 0; row = 0;
        if (string.IsNullOrEmpty(sname) || !sname.StartsWith("Sprite_")) return false;
        int lastUs = sname.LastIndexOf('_');
        if (lastUs <= 7) return false;
        string body = sname.Substring(7, lastUs - 7);
        int idx;
        if (!int.TryParse(sname.Substring(lastUs + 1), out idx) || idx < 1) return false;
        int cols;
        if (!sheetCols.TryGetValue(body, out cols)) return false;
        sheet = body;
        col = (idx - 1) % cols;
        row = (idx - 1) / cols;
        return true;
    }

    static void Main()
    {
        Directory.CreateDirectory(OutDir);
        Logger.Default = new ConsoleLogger();
        var am = new AssetsManager();
        am.LoadFilesAndFolders(new string[] { Path.Combine(GameDataDir, "resources.assets") });
        var af = am.AssetsFileList[0];
        byId = new Dictionary<long, AssetStudio.Object>();
        var gameObjects = new List<GameObject>();
        foreach (var o in af.Objects)
        {
            byId[o.m_PathID] = o;
            var go = o as GameObject;
            if (go != null) gameObjects.Add(go);
        }

        var sheetCols = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var sheetPaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var sheetBmps = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
        foreach (var fn in new[] { "wildernessTilesCliffs", "wildernessTilesCliffsGrass", "wildernessTilesCliffsWater", "wildernessTilesGrass", "wildernessTilesBridge" })
        {
            string p = Path.Combine(Pack01ADir, fn + ".png");
            if (File.Exists(p))
            {
                var bmp = new Bitmap(p);
                sheetBmps[fn] = bmp;
                sheetCols[fn] = bmp.Width / 32;
                sheetPaths[fn] = p;
                Console.WriteLine("Sheet " + fn + ": " + bmp.Width + "x" + bmp.Height + " (" + (bmp.Width / 32) + "x" + (bmp.Height / 32) + " tiles)");
            }
        }

        var roleTileCounts = new Dictionary<string, Dictionary<string, Dictionary<string, int>>>();
        var mapLayerDump = new List<string>();
        var shadyGlenLayers = new List<LayerData>();

        foreach (var mapName in TargetMaps)
        {
            var rootGo = gameObjects.FirstOrDefault(g => g.m_Name == mapName);
            if (rootGo == null) { Console.WriteLine("Missing: " + mapName); continue; }

            var layers = new List<LayerData>();
            CollectLayers(rootGo, "", 0, 0, layers);
            layers = layers.OrderBy(l => l.sortingLayer).ThenBy(l => l.sortingOrder).ToList();
            if (mapName == "forestPathShadyGlen") shadyGlenLayers = layers;

            mapLayerDump.Add("=== MAP: " + mapName + " (" + layers.Count + " layers) ===");
            foreach (var l in layers)
            {
                string role = ClassifyRole(l.path);
                var perSheet = new Dictionary<string, int>();
                foreach (var t in l.tiles)
                {
                    Sprite sp = t.animFrame0 ?? (t.spriteIdx < l.sprites.Count ? l.sprites[(int)t.spriteIdx] : null);
                    if (sp == null) continue;
                    string sh; int c, r;
                    if (TryParseSpriteCoord(sp.m_Name, sheetCols, out sh, out c, out r))
                    {
                        if (!perSheet.ContainsKey(sh)) perSheet[sh] = 0;
                        perSheet[sh]++;
                        if (!roleTileCounts.ContainsKey(role)) roleTileCounts[role] = new Dictionary<string, Dictionary<string, int>>();
                        if (!roleTileCounts[role].ContainsKey(sh)) roleTileCounts[role][sh] = new Dictionary<string, int>();
                        string key = c + "," + r;
                        if (!roleTileCounts[role][sh].ContainsKey(key)) roleTileCounts[role][sh][key] = 0;
                        roleTileCounts[role][sh][key]++;
                    }
                }
                string shSum = string.Join(", ", perSheet.Select(kv => kv.Key + ":" + kv.Value));
                mapLayerDump.Add(string.Format("  L({0},{1,3}) [{2,-15}] {3,-44} tiles={4,5} | {5}", l.sortingLayer, l.sortingOrder, role, l.path, l.tiles.Count, shSum));
            }
        }

        File.WriteAllLines(Path.Combine(OutDir, "all_6_maps_layers.txt"), mapLayerDump);

        var summaryLines = new List<string>();
        foreach (var roleKv in roleTileCounts.OrderBy(k => k.Key))
        {
            summaryLines.Add("========================================");
            summaryLines.Add("ROLE: " + roleKv.Key);
            foreach (var shKv in roleKv.Value.OrderBy(k => k.Key))
            {
                var coords = shKv.Value.OrderByDescending(x => x.Value).Select(x => "(" + x.Key + ")x" + x.Value);
                summaryLines.Add("  " + shKv.Key + " [" + shKv.Value.Count + " unique]: " + string.Join(" ", coords));
            }
        }
        File.WriteAllLines(Path.Combine(OutDir, "role_tile_usage.txt"), summaryLines);

        // Render annotated 01A atlases so we can read every single real tile coordinate!
        RenderAnnotatedAtlas("wildernessTilesCliffs", sheetPaths["wildernessTilesCliffs"], roleTileCounts, Path.Combine(OutDir, "ATLAS_Cliffs_Annotated.png"));
        RenderAnnotatedAtlas("wildernessTilesCliffsGrass", sheetPaths["wildernessTilesCliffsGrass"], roleTileCounts, Path.Combine(OutDir, "ATLAS_CliffsGrass_Annotated.png"));
        RenderAnnotatedAtlas("wildernessTilesCliffsWater", sheetPaths["wildernessTilesCliffsWater"], roleTileCounts, Path.Combine(OutDir, "ATLAS_CliffsWater_Annotated.png"));
        RenderAnnotatedAtlas("wildernessTilesGrass", sheetPaths["wildernessTilesGrass"], roleTileCounts, Path.Combine(OutDir, "ATLAS_Grass_Annotated.png"));

        // Also render forestPathShadyGlen terrain-only (NO trees!) in 01A so we can inspect real tall curved cliff usage!
        if (shadyGlenLayers.Count > 0)
            RenderTerrainOnly01A(shadyGlenLayers, sheetCols, sheetBmps, Path.Combine(OutDir, "ShadyGlen_TerrainOnly_01A.png"));

        Console.WriteLine("DONE_GRAMMAR_DECODE");
    }

    static void RenderTerrainOnly01A(List<LayerData> layers, Dictionary<string, int> sheetCols, Dictionary<string, Bitmap> sheetBmps, string outPath)
    {
        int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
        foreach (var l in layers)
            foreach (var t in l.tiles)
            {
                if (t.x < minX) minX = t.x; if (t.x > maxX) maxX = t.x;
                if (t.y < minY) minY = t.y; if (t.y > maxY) maxY = t.y;
            }
        int w = (maxX - minX + 1) * 32, h = (maxY - minY + 1) * 32;
        using (var dst = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(dst))
        {
            g.Clear(System.Drawing.Color.FromArgb(18, 14, 26));
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            foreach (var l in layers)
            {
                if (l.sortingLayer >= 3) continue;
                string role = ClassifyRole(l.path);
                if (role == "Decor" || role == "Other") continue;
                foreach (var t in l.tiles)
                {
                    Sprite sp = t.animFrame0 ?? (t.spriteIdx < l.sprites.Count ? l.sprites[(int)t.spriteIdx] : null);
                    if (sp == null) continue;
                    string sh; int c, r;
                    if (!TryParseSpriteCoord(sp.m_Name, sheetCols, out sh, out c, out r)) continue;
                    int px = (t.x - minX) * 32;
                    int py = (maxY - t.y) * 32;
                    g.DrawImage(sheetBmps[sh], new Rectangle(px, py, 32, 32), new Rectangle(c * 32, r * 32, 32, 32), GraphicsUnit.Pixel);
                }
            }
            dst.Save(outPath, System.Drawing.Imaging.ImageFormat.Png);
        }
    }

    static void RenderAnnotatedAtlas(string sheetName, string pngPath,
        Dictionary<string, Dictionary<string, Dictionary<string, int>>> roleCounts, string outPath)
    {
        using (var src = new Bitmap(pngPath))
        {
            int cols = src.Width / 32;
            int rows = src.Height / 32;
            int scale = 2;
            int padL = 36, padT = 36;
            using (var dst = new Bitmap(padL + cols * 32 * scale, padT + rows * 32 * scale, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(dst))
            {
                g.Clear(System.Drawing.Color.FromArgb(24, 28, 38));
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;

                for (int r = 0; r < rows; r++)
                    for (int c = 0; c < cols; c++)
                        using (var br = new SolidBrush(((c + r) & 1) == 0 ? System.Drawing.Color.FromArgb(38, 42, 54) : System.Drawing.Color.FromArgb(48, 52, 66)))
                            g.FillRectangle(br, padL + c * 64, padT + r * 64, 64, 64);

                g.DrawImage(src, new Rectangle(padL, padT, src.Width * scale, src.Height * scale),
                    new Rectangle(0, 0, src.Width, src.Height), GraphicsUnit.Pixel);

                using (var font = new System.Drawing.Font("Consolas", 8f, FontStyle.Bold))
                using (var smallFont = new System.Drawing.Font("Consolas", 7f, FontStyle.Bold))
                using (var gridPen = new Pen(System.Drawing.Color.FromArgb(90, 255, 255, 255), 1f))
                {
                    for (int c = 0; c < cols; c++)
                        g.DrawString("C" + c, font, Brushes.White, padL + c * 64 + 18, 10);
                    for (int r = 0; r < rows; r++)
                        g.DrawString("R" + r, font, Brushes.White, 4, padT + r * 64 + 24);

                    var roleColors = new Dictionary<string, System.Drawing.Color> {
                        { "NorthCliffs", System.Drawing.Color.FromArgb(255, 0, 235, 255) },
                        { "Cliffs", System.Drawing.Color.FromArgb(255, 255, 90, 90) },
                        { "CliffGrassHack", System.Drawing.Color.FromArgb(255, 255, 220, 0) },
                        { "Water", System.Drawing.Color.FromArgb(255, 80, 170, 255) },
                        { "GrassLight", System.Drawing.Color.FromArgb(255, 110, 255, 110) },
                        { "GrassShadow", System.Drawing.Color.FromArgb(255, 220, 110, 255) },
                        { "GroundStack", System.Drawing.Color.FromArgb(255, 255, 165, 60) },
                        { "Ground", System.Drawing.Color.FromArgb(255, 200, 180, 140) }
                    };

                    for (int r = 0; r < rows; r++)
                    {
                        for (int c = 0; c < cols; c++)
                        {
                            int x = padL + c * 64, y = padT + r * 64;
                            g.DrawRectangle(gridPen, x, y, 64, 64);

                            string key = c + "," + r;
                            var matched = new List<Tuple<string, int>>();
                            foreach (var rc in roleCounts)
                            {
                                Dictionary<string, int> dict; int cnt;
                                if (rc.Value.TryGetValue(sheetName, out dict) && dict.TryGetValue(key, out cnt))
                                    matched.Add(Tuple.Create(rc.Key, cnt));
                            }
                            if (matched.Count > 0)
                            {
                                var top = matched.OrderByDescending(m => m.Item2).First();
                                var col = roleColors.ContainsKey(top.Item1) ? roleColors[top.Item1] : System.Drawing.Color.White;
                                using (var p = new Pen(col, 2.5f)) g.DrawRectangle(p, x + 2, y + 2, 60, 60);
                                string tag = string.Join("+", matched.Select(m => ShortRole(m.Item1)));
                                using (var bg = new SolidBrush(System.Drawing.Color.FromArgb(190, 0, 0, 0))) g.FillRectangle(bg, x + 2, y + 48, 60, 14);
                                using (var br = new SolidBrush(col)) g.DrawString(c + "," + r + " " + tag, smallFont, br, x + 3, y + 49);
                            }
                        }
                    }
                }
                dst.Save(outPath, System.Drawing.Imaging.ImageFormat.Png);
            }
        }
    }

    static string ShortRole(string r)
    {
        switch (r)
        {
            case "NorthCliffs": return "NC";
            case "Cliffs": return "CL";
            case "CliffGrassHack": return "GH";
            case "Water": return "W";
            case "GrassLight": return "GL";
            case "GrassShadow": return "GS";
            case "GroundStack": return "ST";
            case "Ground": return "GR";
            default: return "O";
        }
    }
}
