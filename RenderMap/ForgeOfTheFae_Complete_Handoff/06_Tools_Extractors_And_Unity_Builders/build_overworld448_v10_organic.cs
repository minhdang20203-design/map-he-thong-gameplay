using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using AssetStudio;

public class ConsoleLogger : ILogger { public void Log(LoggerEvent e, string m, bool i) { } }

// =============================================================================
// OVERWORLD 448 x 320 (V10 AUTHENTIC ORGANIC MULTI-ANGLE MASTER)
// - Multi-angle sinuous Forge of the Fae cliffs (SW->NE, NW->SE with promontories,
//   N->S East-facing cascading headlands, N->S West-facing cascading headlands,
//   NE->SW peninsulas, Horseshoe canyons & border-framing alpine ranges!)
// - 100% Authentic Flush-Bevel Grass Engine (Cols 6..9, 4..7 + Cols 10..11, 7..8)
// - Cast Cliff Shadows + Remapped Granite CliffOutcroppings + Paired Boulder Clearings
// - Strict 2-Level (H0 + H1, 160px tall > 2.5x Chi Tham) Closed Topology (0 leaks)
// =============================================================================
public static class Program
{
    public const int MW = 448;
    public const int MH = 320;

    static readonly string GameDataDir     = @"C:\Program Files (x86)\Steam\steamapps\common\Forge of the Fae Demo\Forge of the Fae_Data";
    static readonly string Pack01ADir      = @"C:\Users\JARVIS\.gemini\antigravity\brain\4ead2f35-c5c4-490e-80e9-ad3b6391e4d3\scratch\backup_original_01A";
    static readonly string Fallback01ADir  = @"C:\Users\JARVIS\.gemini\antigravity\scratch\RenderMap_Unity6\Assets\_Project\Art\Tilesets\Overworld_01A_32px";
    static readonly string ArtDir          = @"C:\Users\JARVIS\.gemini\antigravity\brain\4ead2f35-c5c4-490e-80e9-ad3b6391e4d3";
    static readonly string OutDir          = @"C:\Users\JARVIS\.gemini\antigravity\brain\4ead2f35-c5c4-490e-80e9-ad3b6391e4d3\scratch\compiled_448_v10_organic";

    static string GetSrc01AFile(string rel)
    {
        string p1 = Path.Combine(Pack01ADir, rel);
        return File.Exists(p1) ? p1 : Path.Combine(Fallback01ADir, rel);
    }

    public const byte SH_NONE = 0;
    public const byte SH_CLIFFS = 1;
    public const byte SH_CLIFFS_GRASS = 2;
    public const byte SH_WATER = 3;
    public const byte SH_GRASS = 4;
    public const byte SH_GRASS_MID = 5;
    public const byte SH_TUFTS = 6;
    public const byte SH_FLOWERS = 7;
    public const byte SH_BRIDGE = 8;

    public const int LAYER_COUNT = 20;
    public const int L00_UNDER_BRIDGE  = 0;
    public const int L01_GROUND0       = 1;
    public const int L02_WATER0        = 2;
    public const int L03_GRASS_LIGHT0  = 3;
    public const int L04_GRASS_SHADOW0 = 4;
    public const int L05_GROUND_STACK0 = 5;
    public const int L06_FLOWERS0      = 6;
    public const int L07_CLIFFS0       = 7;
    public const int L08_CLIFF_HACK0   = 8;
    public const int L09_NORTH_CLIFFS0 = 9;
    public const int L10_WATER1        = 10;
    public const int L11_GRASS_LIGHT1  = 11;
    public const int L12_GRASS_SHADOW1 = 12;
    public const int L13_GROUND_STACK1 = 13;
    public const int L14_BRIDGE1       = 14;
    public const int L15_CLIFFS1       = 15;
    public const int L16_NORTH_CLIFFS1 = 16;
    public const int L17_UPPER_GRASS_L = 17;
    public const int L18_UPPER_GRASS_S = 18;
    public const int L19_UPPER_CLIFFS  = 19;

    public static readonly string[] LayerNames = {
        "L01_UnderBridge", "L02_Ground0", "L03_Water0_Anim4f", "L04_GrassLight0",
        "L05_GrassShadow0", "L06_GroundStack0", "L07_Flowers0", "L08_Cliffs0",
        "L09_CliffGrassHack0", "L10_NorthCliffs0", "L11_Water1_Anim4f", "L12_Mountain_GrassLight1",
        "L13_Mountain_GrassShadow1", "L14_Mountain_GroundStack1", "L15_Bridge1", "L16_Cliffs1_Accent",
        "L17_NorthCliffs1_Accent", "L18_Upper_GrassLight", "L19_Upper_GrassShadow", "L20_Upper_Cliffs"
    };
    public static readonly int[] LayerOrders = {
        -5, 0, 1, 2, 3, 4, 5, 7, 8, 10, 11, 12, 13, 14, 16, 18, 20, 21, 22, 25
    };

    static uint Pack(byte sheet, int col, int row, byte flip = 0)
    {
        return ((uint)(flip & 3) << 24) | ((uint)sheet << 16) | ((uint)(col & 0xFF) << 8) | (uint)(row & 0xFF);
    }
    static byte UnpackFlip(uint v)  { return (byte)((v >> 24) & 3); }
    static byte UnpackSheet(uint v) { return (byte)((v >> 16) & 0xFF); }
    static int  UnpackCol(uint v)   { return (int)((v >> 8) & 0xFF); }
    static int  UnpackRow(uint v)   { return (int)(v & 0xFF); }

    struct Pt { public double x, y; public Pt(double x, double y) { this.x = x; this.y = y; } }
    class PropItem { public string relPath; public float ux, uy; public string sortLayer; public int sortOrder; public bool anim4f, flipX; }
    class BridgeSpec { public int x0, y0, bw, bh; public bool isArch, isVertical; }
    class TallStairSpec { public int sx, yLip; }

    static uint[][] layers = new uint[LAYER_COUNT][];
    static byte[] elev = new byte[MW * MH];
    static byte[] surf = new byte[MW * MH];
    static bool[,] h1Sculpt = new bool[MW, MH];
    static bool[] cliffWallZone = new bool[MW * MH];
    static bool[] gLight0Mask = new bool[MW * MH];
    static bool[] gShadow0Mask = new bool[MW * MH];
    static bool[] gLight1Mask = new bool[MW * MH];
    static bool[] gShadow1Mask = new bool[MW * MH];

    static byte[] embMapId = new byte[MW * MH];
    static byte[] embDistEdge = new byte[MW * MH];
    static byte[] embElev = new byte[MW * MH];
    static bool[] embHasGrassL0 = new bool[MW * MH];
    static bool[] embHasGrassS0 = new bool[MW * MH];
    static bool[] embHasGrassL1 = new bool[MW * MH];
    static bool[] embHasGrassS1 = new bool[MW * MH];
    static bool[] embHasCliff   = new bool[MW * MH];
    static bool[] embHasWater   = new bool[MW * MH];
    static bool[] embHasWaterfall = new bool[MW * MH];
    static bool[] embSolid      = new bool[MW * MH];

    static bool[] solidCliff = new bool[MW * MH];
    static bool[] bridgeWalk = new bool[MW * MH];
    static bool[] bridgeRail = new bool[MW * MH];
    static bool[] stairWalk  = new bool[MW * MH];
    static bool[] collision  = new bool[MW * MH];
    static bool[] tillable   = new bool[MW * MH];

    static List<PropItem> props = new List<PropItem>();
    static List<BridgeSpec> bridges = new List<BridgeSpec>();
    static List<TallStairSpec> tallStairs = new List<TallStairSpec>();

    static Dictionary<long, AssetStudio.Object> byId = new Dictionary<long, AssetStudio.Object>();
    static Dictionary<string, GameObject> rootByName = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
    static Dictionary<long, Bitmap> rawTexCache = new Dictionary<long, Bitmap>();
    static Dictionary<long, Bitmap> spriteRawCache = new Dictionary<long, Bitmap>();
    static Dictionary<long, string> spriteTo01ARel = new Dictionary<long, string>();
    static Dictionary<string, int> sheetCols = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    static List<Tuple<string, Bitmap>> propMatcher = new List<Tuple<string, Bitmap>>();
    static Dictionary<string, string> pack01AByFileName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    static int Idx(int x, int y) { return y * MW + x; }
    static bool InBounds(int x, int y) { return x >= 0 && x < MW && y >= 0 && y < MH; }
    static int Clamp(int v, int lo, int hi) { return v < lo ? lo : (v > hi ? hi : v); }
    static byte GetE(int x, int y) { return elev[Idx(Clamp(x, 0, MW - 1), Clamp(y, 0, MH - 1))]; }
    static void SetTile(int layer, int x, int y, byte sheet, int col, int row, byte flip = 0)
    {
        if (x < 0 || x >= MW || y < 0 || y >= MH) return;
        layers[layer][y * MW + x] = Pack(sheet, col, row, flip);
    }
    static uint GetTile(int layer, int x, int y) { return InBounds(x, y) ? layers[layer][y * MW + x] : 0; }

    static int Hash2(int x, int y, int seed)
    {
        unchecked
        {
            int n = x * 374761393 + y * 668265263 + seed * 1442695041;
            n = (n ^ (n >> 13)) * 1274126177;
            return Math.Abs(n ^ (n >> 16));
        }
    }
    static double SNoise(double x, double y, int seed)
    {
        int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
        double fx = x - xi, fy = y - yi;
        double ux = fx * fx * (3.0 - 2.0 * fx), uy = fy * fy * (3.0 - 2.0 * fy);
        double H00 = (Hash2(xi, yi, seed) & 0xFFFF) / 65535.0;
        double H10 = (Hash2(xi + 1, yi, seed) & 0xFFFF) / 65535.0;
        double H01 = (Hash2(xi, yi + 1, seed) & 0xFFFF) / 65535.0;
        double H11 = (Hash2(xi + 1, yi + 1, seed) & 0xFFFF) / 65535.0;
        return (H00 * (1 - ux) + H10 * ux) * (1 - uy) + (H01 * (1 - ux) + H11 * ux) * uy;
    }
    static double Fbm(double x, double y, int seed)
    {
        return SNoise(x * 0.065, y * 0.065, seed) * 0.50
             + SNoise(x * 0.135, y * 0.135, seed + 29) * 0.33
             + SNoise(x * 0.250, y * 0.250, seed + 67) * 0.17;
    }
    static List<Pt> SampleSpline(Pt[] ctrl, int segs)
    {
        var res = new List<Pt>();
        int n = ctrl.Length;
        for (int i = 0; i < n - 1; i++)
        {
            Pt p0 = ctrl[Math.Max(0, i - 1)], p1 = ctrl[i], p2 = ctrl[i + 1], p3 = ctrl[Math.Min(n - 1, i + 2)];
            for (int s = 0; s < segs; s++)
            {
                double t = (double)s / segs, t2 = t * t, t3 = t2 * t;
                double x = 0.5 * ((2 * p1.x) + (-p0.x + p2.x) * t + (2 * p0.x - 5 * p1.x + 4 * p2.x - p3.x) * t2 + (-p0.x + 3 * p1.x - 3 * p2.x + p3.x) * t3);
                double y = 0.5 * ((2 * p1.y) + (-p0.y + p2.y) * t + (2 * p0.y - 5 * p1.y + 4 * p2.y - p3.y) * t2 + (-p0.y + 3 * p1.y - 3 * p2.y + p3.y) * t3);
                res.Add(new Pt(x, y));
            }
        }
        res.Add(ctrl[n - 1]);
        return res;
    }

    // =========================================================================
    // PART 1: EXTRACT THE 3 CORE MAPS WITH ORGANIC FEATHERED BOUNDARIES!
    // =========================================================================
    class RawTile { public int x, y; public uint spriteIdx, matrixIdx; public Sprite animFrame0; }
    class RawLayer
    {
        public string path, name;
        public int sortingLayer, sortingOrder;
        public float offX, offY, tileAnchorX, tileAnchorY, cellW = 2f, cellH = 2f;
        public List<RawTile> tiles = new List<RawTile>();
        public List<Sprite> sprites = new List<Sprite>();
        public List<float[]> matrices = new List<float[]>();
    }
    class RawObjSprite { public string path; public float wx, wy, sx, sy; public int sortingLayer, sortingOrder; public Sprite sprite; }
    class ExtractedMap
    {
        public byte id; public string mapName; public int ox, oy, srcW, srcH, minTX, minTY;
        public bool[,] hasArt; public uint[][,] tileBuf; public List<PropItem> localProps = new List<PropItem>();
    }
    static List<ExtractedMap> extractedMaps = new List<ExtractedMap>();

    static Bitmap GetRawTexture(Texture2D tex)
    {
        if (tex == null) return null;
        Bitmap bmp; if (rawTexCache.TryGetValue(tex.m_PathID, out bmp)) return bmp;
        try { using (var ms = tex.ConvertToStream(AssetStudio.ImageFormat.Png, true)) { if (ms != null) { ms.Position = 0; using (var tmp = new Bitmap(ms)) bmp = new Bitmap(tmp); } } }
        catch { bmp = null; }
        rawTexCache[tex.m_PathID] = bmp; return bmp;
    }

    static Bitmap ExtractRawSpriteBitmap(Sprite sp)
    {
        if (sp == null) return null;
        Bitmap cached; if (spriteRawCache.TryGetValue(sp.m_PathID, out cached)) return cached;
        int fullW = (int)Math.Round(sp.m_Rect.width), fullH = (int)Math.Round(sp.m_Rect.height);
        if (fullW <= 0 || fullH <= 0 || fullW > 2048 || fullH > 2048) { spriteRawCache[sp.m_PathID] = null; return null; }
        var bmp = new Bitmap(fullW, fullH, PixelFormat.Format32bppArgb);
        AssetStudio.Object to;
        if (byId.TryGetValue(sp.m_RD.texture.m_PathID, out to) && to is Texture2D)
        {
            var tbmp = GetRawTexture((Texture2D)to);
            if (tbmp != null)
            {
                var tr = sp.m_RD.textureRect;
                int sx = (int)Math.Round(tr.x), sw = (int)Math.Round(tr.width), sh = (int)Math.Round(tr.height);
                int sy = tbmp.Height - (int)Math.Round(tr.y) - sh;
                int dx = (int)Math.Round(sp.m_RD.textureRectOffset.X), dy = fullH - (int)Math.Round(sp.m_RD.textureRectOffset.Y) - sh;
                using (var g = Graphics.FromImage(bmp)) { g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(tbmp, new Rectangle(dx, dy, sw, sh), new Rectangle(sx, sy, sw, sh), GraphicsUnit.Pixel); }
            }
        }
        spriteRawCache[sp.m_PathID] = bmp; return bmp;
    }

    static bool IsTreeOrSkipSprite(Sprite sp)
    {
        if (sp == null) return true;
        string sn = (sp.m_Name ?? "").ToLowerInvariant();
        AssetStudio.Object to;
        string tn = (byId.TryGetValue(sp.m_RD.texture.m_PathID, out to) && to is Texture2D) ? (((Texture2D)to).m_Name ?? "").ToLowerInvariant() : "";
        if (sn.Contains("collision") || sn.Contains("collider") || sn.Contains("boundary") || sn.Contains("debug") || sn.Contains("trigger")) return true;
        if (sn.Contains("overlayclouds") || sn.Contains("extraclouds") || tn.Contains("overlayclouds") || tn.Contains("extraclouds")) return true;
        if (sn.Contains("glint") || sn.Contains("jumppoint") || sn.Contains("reflection") || sn.EndsWith("lighting")) return true;
        if (sn.Contains("tree") || tn.Contains("tree")) return true;
        if (tn.Contains("flora") || sn.Contains("flora"))
            if (sp.m_Rect.height > 44 || (sp.m_Rect.width >= 64 && sp.m_Rect.height >= 48)) return true;
        return false;
    }

    static bool TryMapCoreTile(Sprite sp, out byte sheetId, out int col, out int row)
    {
        sheetId = 0; col = 0; row = 0;
        if (sp == null || string.IsNullOrEmpty(sp.m_Name)) return false;
        Tuple<string, byte>[] map = {
            Tuple.Create("wildernessTilesCliffsGrass", SH_CLIFFS_GRASS),
            Tuple.Create("wildernessTilesCliffsWater", SH_WATER),
            Tuple.Create("wildernessTilesCliffs",      SH_CLIFFS),
            Tuple.Create("wildernessTilesGrass",       SH_GRASS),
            Tuple.Create("wildernessTilesFlowers",     SH_FLOWERS),
            Tuple.Create("wildernessTilesBridge",      SH_BRIDGE)
        };
        foreach (var kv in map)
        {
            string prefix = "Sprite_" + kv.Item1 + "_";
            if (sp.m_Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                int idx, cols;
                if (int.TryParse(sp.m_Name.Substring(prefix.Length), out idx) && idx >= 1 && sheetCols.TryGetValue(kv.Item1, out cols))
                {
                    sheetId = kv.Item2; col = (idx - 1) % cols; row = (idx - 1) / cols;
                    if (sheetId == SH_WATER) { col %= 21; row %= 9; }
                    return true;
                }
            }
        }
        return false;
    }

    static string ResolveProp01ARelPath(Sprite sp)
    {
        if (sp == null) return null;
        string cached; if (spriteTo01ARel.TryGetValue(sp.m_PathID, out cached)) return cached;
        string rel;
        if (pack01AByFileName.TryGetValue(sp.m_Name + ".png", out rel)) { spriteTo01ARel[sp.m_PathID] = rel; return rel; }
        Bitmap rawSp = ExtractRawSpriteBitmap(sp);
        if (rawSp != null)
        {
            AssetStudio.Object to;
            string tn = (byId.TryGetValue(sp.m_RD.texture.m_PathID, out to) && to is Texture2D) ? ((Texture2D)to).m_Name : "";
            bool isShadow = tn.IndexOf("Shadow", StringComparison.OrdinalIgnoreCase) >= 0 || sp.m_Name.IndexOf("Shadow", StringComparison.OrdinalIgnoreCase) >= 0;
            string bestRel = null; long bestDiff = long.MaxValue;
            foreach (var pm in propMatcher)
            {
                if (pm.Item2.Width == rawSp.Width && pm.Item2.Height == rawSp.Height)
                {
                    long diff = 0; int step = Math.Max(1, Math.Min(rawSp.Width, rawSp.Height) / 10);
                    for (int py = 0; py < rawSp.Height; py += step)
                        for (int px = 0; px < rawSp.Width; px += step)
                        {
                            var p1 = rawSp.GetPixel(px, py); var p2 = pm.Item2.GetPixel(px, py);
                            diff += Math.Abs(p1.A - p2.A) + Math.Abs(p1.R - p2.R) + Math.Abs(p1.G - p2.G) + Math.Abs(p1.B - p2.B);
                            if (diff >= bestDiff) break;
                        }
                    if (diff < bestDiff) { bestDiff = diff; bestRel = pm.Item1; }
                }
            }
            if (bestRel != null && bestDiff < (isShadow ? 2500 : 1800)) { spriteTo01ARel[sp.m_PathID] = bestRel; return bestRel; }
            string safe = string.Concat(sp.m_Name.Select(ch => char.IsLetterOrDigit(ch) || ch == '_' ? ch : '_'));
            string subRel = @"07_ExtractedOriginalProps\" + safe + ".png";
            string dst1 = Path.Combine(OutDir, "Pack_ValleyV2_GreyRock", subRel);
            Directory.CreateDirectory(Path.GetDirectoryName(dst1));
            if (!File.Exists(dst1))
            {
                bool remap = tn.IndexOf("Rock", StringComparison.OrdinalIgnoreCase) >= 0
                          || tn.IndexOf("Cliff", StringComparison.OrdinalIgnoreCase) >= 0
                          || tn.IndexOf("Outcrop", StringComparison.OrdinalIgnoreCase) >= 0
                          || tn.IndexOf("Geolog", StringComparison.OrdinalIgnoreCase) >= 0;
                if (remap && !isShadow) { using (var gr = RemapBitmapPalette(rawSp, true, false, false)) gr.Save(dst1, System.Drawing.Imaging.ImageFormat.Png); }
                else rawSp.Save(dst1, System.Drawing.Imaging.ImageFormat.Png);
            }
            spriteTo01ARel[sp.m_PathID] = subRel;
            return subRel;
        }
        spriteTo01ARel[sp.m_PathID] = null; return null;
    }

    static bool TryParseTilemap(AssetStudio.Object tmObj, RawLayer layer)
    {
        var r = tmObj.reader; long endPos = r.byteStart + tmObj.byteSize;
        foreach (int animTail in new[] { 12, 8, 16 })
        {
            try
            {
                r.Reset(); r.ReadInt32(); r.ReadInt64(); r.ReadByte(); r.AlignStream();
                int tc = r.ReadInt32(); if (tc < 0 || tc > 500000) return false;
                var tiles = new List<RawTile>(tc);
                var byCoord = new Dictionary<long, RawTile>();
                for (int i = 0; i < tc; i++)
                {
                    int x = r.ReadInt32(), y = r.ReadInt32(); r.ReadInt32();
                    r.ReadUInt32(); uint si = r.ReadUInt32(), mi = r.ReadUInt32();
                    r.ReadUInt16(); r.ReadUInt16(); r.ReadUInt32();
                    var te = new RawTile { x = x, y = y, spriteIdx = si, matrixIdx = mi };
                    tiles.Add(te); byCoord[(((long)x) << 32) ^ ((uint)y)] = te;
                }
                int animCount = r.ReadInt32(); if (animCount < 0 || animCount > 100000) continue;
                bool ok = true;
                for (int i = 0; i < animCount; i++)
                {
                    int ax = r.ReadInt32(), ay = r.ReadInt32(); r.ReadInt32(); int sc = r.ReadInt32();
                    if (sc < 0 || sc > 512 || r.Position + sc * 12 + animTail > endPos) { ok = false; break; }
                    Sprite firstSp = null;
                    for (int s = 0; s < sc; s++) { r.ReadInt32(); long pid = r.ReadInt64(); AssetStudio.Object o; if (s == 0 && byId.TryGetValue(pid, out o)) firstSp = o as Sprite; }
                    r.Position += animTail;
                    if (firstSp != null) { RawTile te; if (byCoord.TryGetValue((((long)ax) << 32) ^ ((uint)ay), out te)) te.animFrame0 = firstSp; }
                }
                if (!ok) continue;
                int assetCount = r.ReadInt32(); if (assetCount < 0 || assetCount > 50000 || r.Position + assetCount * 16 > endPos) continue; r.Position += assetCount * 16;
                int sprCount = r.ReadInt32(); if (sprCount < 0 || sprCount > 50000 || r.Position + sprCount * 16 > endPos) continue;
                var sprites = new List<Sprite>(sprCount);
                for (int i = 0; i < sprCount; i++) { r.ReadUInt32(); r.ReadInt32(); long pid = r.ReadInt64(); AssetStudio.Object o; sprites.Add((pid != 0 && byId.TryGetValue(pid, out o)) ? o as Sprite : null); }
                int matCount = r.ReadInt32(); if (matCount < 0 || matCount > 50000 || r.Position + matCount * 68 > endPos) continue;
                var matrices = new List<float[]>(matCount);
                for (int i = 0; i < matCount; i++) { r.ReadUInt32(); float[] m = new float[16]; for (int j = 0; j < 16; j++) m[j] = r.ReadSingle(); matrices.Add(m); }
                int colCount = r.ReadInt32(); if (colCount < 0 || colCount > 50000 || r.Position + colCount * 20 > endPos) continue; r.Position += colCount * 20;
                int goArrCount = r.ReadInt32(); if (goArrCount < 0 || goArrCount > 50000 || r.Position + goArrCount * 16 > endPos) continue; r.Position += goArrCount * 16;
                float ax0 = 0f, ay0 = 0f;
                if (r.Position + 56 <= endPos) { r.Position += 4 + 16 + 12 + 12; ax0 = r.ReadSingle(); ay0 = r.ReadSingle(); }
                layer.tiles = tiles; layer.sprites = sprites; layer.matrices = matrices; layer.tileAnchorX = ax0; layer.tileAnchorY = ay0;
                return true;
            }
            catch { }
        }
        return false;
    }

    static bool ShouldSkipPath(string path, bool isSprite)
    {
        string p = path.ToLowerInvariant();
        if (p.Contains("/height2/") || p.Contains("/height3/") || p.Contains("/b0/")) return true;
        if (p.Contains("/height1/cliffs1") || p.Contains("/height1/northcliffs1") || p.Contains("/height1/shadowhack1")) return true;
        if (p.Contains("forestpathshadyglen") && p.Contains("/height1/water")) return true;

        // KEEP CliffOutcroppings! Only skip invisible/debug/lighting/cloud/NPC objects!
        string[] bad = isSprite
            ? new[] { "/reflection", "/glint", "jumppoint", "/npcs/", "/item_", "/armor_", "extraclouds", "overlayclouds", "/enemy", "collider", "trigger", "spawn", "portal", "light2d", "fog", "vignette", "camera", "mask", "/groundlighting", "/abovelighting", "/lighting" }
            : new[] { "fakeboundary", "collision", "generated_reflection", "reflection", "trigger", "mask", "bounds", "collider", "navmesh", "jump", "occlusion", "darkness", "fog", "lighting", "shadowhack", "aboveall", "/above/" };
        foreach (var b in bad) if (p.Contains(b)) return true;
        return false;
    }

    static void CollectRaw(GameObject go, string parentPath, float px, float py, float sx, float sy, float cw, float ch, List<RawLayer> rawLayers, List<RawObjSprite> rawObjs)
    {
        string curPath = string.IsNullOrEmpty(parentPath) ? go.m_Name : (parentPath + "/" + go.m_Name);
        Transform tr = null; AssetStudio.Object tmObj = null, tmrObj = null, srObj = null, gridObj = null;
        foreach (var ptr in go.m_Components)
        {
            AssetStudio.Object c;
            if (byId.TryGetValue(ptr.m_PathID, out c))
            {
                if (c.type == ClassIDType.Transform) tr = c as Transform;
                else if (c.type == ClassIDType.Tilemap) tmObj = c;
                else if (c.type == ClassIDType.TilemapRenderer) tmrObj = c;
                else if (c.type == ClassIDType.SpriteRenderer) srObj = c;
                else if (c.type.ToString() == "Grid") gridObj = c;
            }
        }
        if (gridObj != null)
        {
            try { gridObj.reader.Reset(); byte[] gb = gridObj.reader.ReadBytes((int)gridObj.byteSize); if (gb.Length >= 28) { float gcx = BitConverter.ToSingle(gb, 16), gcy = BitConverter.ToSingle(gb, 20); if (gcx >= 0.5f && gcx <= 4f && gcy >= 0.5f && gcy <= 4f) { cw = gcx; ch = gcy; } } }
            catch { }
        }
        float nx = px + (tr != null ? tr.m_LocalPosition.X * sx : 0), ny = py + (tr != null ? tr.m_LocalPosition.Y * sy : 0);
        float nsx = sx * (tr != null ? tr.m_LocalScale.X : 1), nsy = sy * (tr != null ? tr.m_LocalScale.Y : 1);

        if (tmObj != null && tmrObj != null && !ShouldSkipPath(curPath, false))
        {
            tmrObj.reader.Reset(); byte[] tb = tmrObj.reader.ReadBytes((int)tmrObj.byteSize);
            if (tb.Length < 16 || tb[12] != 0)
            {
                var ld = new RawLayer { path = curPath, name = go.m_Name, offX = nx, offY = ny, cellW = cw, cellH = ch };
                if (tb.Length >= 132) { ld.sortingLayer = BitConverter.ToInt16(tb, 128); ld.sortingOrder = BitConverter.ToInt16(tb, 130); }
                if (ld.sortingLayer < 3 && TryParseTilemap(tmObj, ld) && ld.tiles.Count > 0) rawLayers.Add(ld);
            }
        }
        if (srObj != null && !ShouldSkipPath(curPath, true))
        {
            srObj.reader.Reset(); byte[] sb = srObj.reader.ReadBytes((int)srObj.byteSize);
            if (sb.Length < 16 || sb[12] != 0)
            {
                int sl = sb.Length >= 132 ? BitConverter.ToInt16(sb, 128) : 0, so = sb.Length >= 132 ? BitConverter.ToInt16(sb, 130) : 10;
                if (sl < 3)
                {
                    Sprite foundSp = null;
                    for (int off = 132; off + 12 <= sb.Length; off += 4)
                    {
                        int fid = BitConverter.ToInt32(sb, off); long pid = BitConverter.ToInt64(sb, off + 4);
                        AssetStudio.Object o; if (fid == 0 && pid > 100 && byId.TryGetValue(pid, out o) && o is Sprite) { foundSp = (Sprite)o; break; }
                    }
                    if (foundSp != null && !IsTreeOrSkipSprite(foundSp))
                        rawObjs.Add(new RawObjSprite { path = curPath, wx = nx, wy = ny, sx = nsx, sy = nsy, sortingLayer = sl, sortingOrder = so, sprite = foundSp });
                }
            }
        }
        if (tr != null && tr.m_Children != null)
            foreach (var chPtr in tr.m_Children)
            {
                AssetStudio.Object ct; if (byId.TryGetValue(chPtr.m_PathID, out ct) && ct is Transform)
                { AssetStudio.Object cg; if (byId.TryGetValue(((Transform)ct).m_GameObject.m_PathID, out cg) && cg is GameObject) CollectRaw((GameObject)cg, curPath, nx, ny, nsx, nsy, cw, ch, rawLayers, rawObjs); }
            }
    }

    static int MapSourceLayerToUnified(string path, string layerName)
    {
        string p = path.ToLowerInvariant(), n = layerName.ToLowerInvariant();
        if (n.Contains("underbridge")) return L00_UNDER_BRIDGE;
        if (p.Contains("/b3/") || p.Contains("/b2/"))
        {
            if (n.Contains("water")) return L02_WATER0;
            if (n.Contains("ground") && !n.Contains("stack")) return L01_GROUND0;
            if (n.Contains("grassshadow")) return L04_GRASS_SHADOW0;
            if (n.Contains("grasslight") || n.Contains("grass")) return L03_GRASS_LIGHT0;
            if (n.Contains("cliff")) return L07_CLIFFS0;
            return L05_GROUND_STACK0;
        }
        if (p.Contains("/b1/"))
        {
            if (n.Contains("cliff")) return L07_CLIFFS0;
            if (n.Contains("grassshadow")) return L12_GRASS_SHADOW1;
            if (n.Contains("grass")) return L11_GRASS_LIGHT1;
            return L13_GROUND_STACK1;
        }
        if (p.Contains("/height1/"))
        {
            if (n.Contains("water")) return L10_WATER1;
            if (n.Contains("bridge")) return L14_BRIDGE1;
            if (n.Contains("grassshadow")) return L12_GRASS_SHADOW1;
            if (n.Contains("grass")) return L11_GRASS_LIGHT1;
            return L13_GROUND_STACK1;
        }
        if (n.Contains("bridge")) return L14_BRIDGE1;
        if (n.Contains("water")) return L02_WATER0;
        if (n.Contains("northcliff")) return L09_NORTH_CLIFFS0;
        if (n.Contains("grasshack")) return L08_CLIFF_HACK0;
        if (n.Contains("cliff")) return L07_CLIFFS0;
        if (n.Contains("grassshadow")) return L04_GRASS_SHADOW0;
        if (n.Contains("grasslight") || n == "grass" || n == "grass0") return L03_GRASS_LIGHT0;
        if (n.Contains("dand") || n.Contains("flower")) return L06_FLOWERS0;
        if (n.Contains("groundstack") || n.Contains("grassstamps") || n.Contains("extradetails")) return L05_GROUND_STACK0;
        if (n.Contains("ground")) return L01_GROUND0;
        return L05_GROUND_STACK0;
    }

    static void PreExtract3CoreMaps()
    {
        var specs = new[] {
            new { id = (byte)1, name = "forestPathWestEntrance", ox = 192, oy = 200,
                valid = (Func<int,int,int,int,bool>)((lx,ly,w,h) => {
                    int leftWob  = 11 + (int)Math.Round(SNoise(ly * 0.22, 1.3, 751) * 5.0);
                    int rightWob = w - 8 - (int)Math.Round(SNoise(ly * 0.22, 4.1, 757) * 5.0);
                    int topWob   = 41 + (int)Math.Round(SNoise(lx * 0.20, 2.7, 761) * 3.0);
                    if (lx >= 11 && lx <= 21 && ly <= 46) return ly >= 7;
                    return lx >= leftWob && lx <= rightWob && ly >= 7 && ly <= topWob;
                })
            },
            new { id = (byte)2, name = "forestPathLakeside", ox = 176, oy = 128,
                valid = (Func<int,int,int,int,bool>)((lx,ly,w,h) => {
                    if (ly < 3) return false;
                    // Organic West shoreline cut right along Lakeside's West creek/waterfall so ZERO straight vertical line at ux=180!
                    int westCut = (ly >= 35) ? (9 + (int)Math.Round(SNoise(ly * 0.25, 1.7, 769) * 2.0))
                                : (ly >= 20) ? (7 + (int)Math.Round(SNoise(ly * 0.25, 3.9, 771) * 3.0))
                                             : (28 - ly + (int)Math.Round(SNoise(ly * 0.25, 5.1, 773) * 2.0));
                    if (lx < westCut) return false;
                    if (ly >= h - 4 && lx >= 9 && lx <= 42) return false;
                    if (ly <= 4 && lx >= 55 && lx <= 69) return false;
                    int eastCut = (ly >= 27 && ly <= 63) ? (w - 5) : (w - 6 - (int)Math.Round(SNoise(ly * 0.22, 6.3, 779) * 3.0));
                    return lx <= eastCut && ly <= h - 2;
                })
            },
            new { id = (byte)3, name = "forestPathShadyGlen", ox = 199, oy = 54,
                valid = (Func<int,int,int,int,bool>)((lx,ly,w,h) => {
                    if (ly < 1 || ly > 59) return false;
                    if (ly <= 11) return lx >= 30 && lx <= 43;
                    int wL = 23 + (int)Math.Round(SNoise(ly * 0.18, 3.1, 773) * 1.5);
                    int wR = 50 - (int)Math.Round(SNoise(ly * 0.18, 7.3, 787) * 1.5);
                    if (ly >= 18 && ly <= 27) { wL = 22; wR = 51; }
                    return lx >= wL && lx <= wR;
                })
            }
        };

        Directory.CreateDirectory(Path.Combine(OutDir, "Pack_ValleyV2_GreyRock"));

        foreach (var sp in specs)
        {
            GameObject rootGo;
            if (!rootByName.TryGetValue(sp.name, out rootGo)) continue;
            var rawLayers = new List<RawLayer>();
            var rawObjs = new List<RawObjSprite>();
            CollectRaw(rootGo, "", 0, 0, 1, 1, 2f, 2f, rawLayers, rawObjs);
            var sorted = rawLayers.Select((l, i) => new { l, i })
                                  .OrderBy(a => a.l.sortingLayer).ThenBy(a => a.l.sortingOrder).ThenBy(a => a.i)
                                  .Select(a => a.l).ToList();

            int minTX = int.MaxValue, maxTX = int.MinValue, minTY = int.MaxValue, maxTY = int.MinValue;
            foreach (var l in sorted)
                foreach (var t in l.tiles)
                {
                    Sprite spr = t.animFrame0 ?? (t.spriteIdx < l.sprites.Count ? l.sprites[(int)t.spriteIdx] : null);
                    byte sh; int sc, sr;
                    if (TryMapCoreTile(spr, out sh, out sc, out sr))
                    {
                        int tx = (int)Math.Round(t.x + l.offX / l.cellW), ty = (int)Math.Round(t.y + l.offY / l.cellH);
                        if (tx < minTX) minTX = tx; if (tx > maxTX) maxTX = tx;
                        if (ty < minTY) minTY = ty; if (ty > maxTY) maxTY = ty;
                    }
                }
            int w = maxTX - minTX + 1, h = maxTY - minTY + 1;
            var em = new ExtractedMap { id = sp.id, mapName = sp.name, ox = sp.ox, oy = sp.oy, srcW = w, srcH = h, minTX = minTX, minTY = minTY, hasArt = new bool[w, h], tileBuf = new uint[LAYER_COUNT][,] };
            for (int l = 0; l < LAYER_COUNT; l++) em.tileBuf[l] = new uint[w, h];

            foreach (var l in sorted)
            {
                int dstL = MapSourceLayerToUnified(l.path, l.name);
                bool isRockShadow = l.name.IndexOf("Shadow", StringComparison.OrdinalIgnoreCase) >= 0;
                bool isBridge = l.name.IndexOf("Bridge", StringComparison.OrdinalIgnoreCase) >= 0;
                foreach (var t in l.tiles)
                {
                    Sprite spr = t.animFrame0 ?? (t.spriteIdx < l.sprites.Count ? l.sprites[(int)t.spriteIdx] : null);
                    if (spr == null || IsTreeOrSkipSprite(spr)) continue;
                    float matTx = 0, matTy = 0, matSx = 1, matSy = 1;
                    if (t.matrixIdx < l.matrices.Count) { var m = l.matrices[(int)t.matrixIdx]; matSx = m[0]; matSy = m[5]; matTx = m[3]; matTy = m[7]; }
                    byte sh; int sc, sr;
                    if (TryMapCoreTile(spr, out sh, out sc, out sr))
                    {
                        int lx = (int)Math.Round(t.x + l.offX / l.cellW) - minTX;
                        int ly = (int)Math.Round(t.y + l.offY / l.cellH) - minTY;
                        if (lx < 0 || lx >= w || ly < 0 || ly >= h || !sp.valid(lx, ly, w, h)) continue;
                        em.hasArt[lx, ly] = true;
                        byte flip = (byte)((matSx < 0 ? 1 : 0) | (matSy < 0 ? 2 : 0));
                        em.tileBuf[dstL][lx, ly] = Pack(sh, sc, sr, flip);
                    }
                    else
                    {
                        string rel = ResolveProp01ARelPath(spr);
                        if (string.IsNullOrEmpty(rel)) continue;
                        float wx = t.x * l.cellW + l.tileAnchorX * l.cellW + matTx + l.offX;
                        float wy = t.y * l.cellH + l.tileAnchorY * l.cellH + matTy + l.offY;
                        float ppu = spr.m_PixelsToUnits > 1f ? spr.m_PixelsToUnits : 16f;
                        float sw = spr.m_Rect.width / ppu, shH = spr.m_Rect.height / ppu;
                        float localTX = (wx - spr.m_Pivot.X * sw) / l.cellW - minTX;
                        float localTY = (wy - spr.m_Pivot.Y * shH) / l.cellH - minTY;
                        int chkX = Clamp((int)Math.Floor(localTX + 0.5f), 0, w - 1), chkY = Clamp((int)Math.Floor(localTY + 0.5f), 0, h - 1);
                        if (!sp.valid(chkX, chkY, w, h)) continue;
                        string sLayer = "Objects"; int sOrder = 0;
                        if (isRockShadow || rel.IndexOf("Shadow", StringComparison.OrdinalIgnoreCase) >= 0) { sLayer = "Default"; sOrder = (dstL >= L11_GRASS_LIGHT1) ? 15 : 6; }
                        else if (isBridge || rel.IndexOf("Bridge", StringComparison.OrdinalIgnoreCase) >= 0) { sLayer = rel.IndexOf("Railing", StringComparison.OrdinalIgnoreCase) >= 0 || rel.IndexOf("Above", StringComparison.OrdinalIgnoreCase) >= 0 ? "Overhead" : "Bridges"; sOrder = (dstL >= L14_BRIDGE1) ? 16 : 0; }
                        else if (rel.IndexOf("RockWater", StringComparison.OrdinalIgnoreCase) >= 0) { sLayer = "Default"; sOrder = 2; }
                        bool anim4 = rel.IndexOf("wildernessRockWater", StringComparison.OrdinalIgnoreCase) >= 0 && rel.EndsWith("a.png", StringComparison.OrdinalIgnoreCase);
                        em.localProps.Add(new PropItem { relPath = rel, ux = sp.ox + localTX, uy = sp.oy + localTY, sortLayer = sLayer, sortOrder = sOrder, anim4f = anim4, flipX = (matSx < 0) });
                    }
                }
            }
            foreach (var obj in rawObjs)
            {
                string rel = ResolveProp01ARelPath(obj.sprite);
                if (string.IsNullOrEmpty(rel)) continue;
                float ppu = obj.sprite.m_PixelsToUnits > 1f ? obj.sprite.m_PixelsToUnits : 16f;
                float sw = obj.sprite.m_Rect.width / ppu, shH = obj.sprite.m_Rect.height / ppu;
                float localTX = (obj.wx - obj.sprite.m_Pivot.X * sw) / 2f - minTX;
                float localTY = (obj.wy - obj.sprite.m_Pivot.Y * shH) / 2f - minTY;
                int chkX = Clamp((int)Math.Floor(localTX + 0.5f), 0, w - 1), chkY = Clamp((int)Math.Floor(localTY + 0.5f), 0, h - 1);
                if (!sp.valid(chkX, chkY, w, h)) continue;
                string sLayer = rel.IndexOf("Shadow", StringComparison.OrdinalIgnoreCase) >= 0 ? "Default" : (rel.IndexOf("Railing", StringComparison.OrdinalIgnoreCase) >= 0 ? "Overhead" : (rel.IndexOf("Bridge", StringComparison.OrdinalIgnoreCase) >= 0 ? "Bridges" : "Objects"));
                em.localProps.Add(new PropItem { relPath = rel, ux = sp.ox + localTX, uy = sp.oy + localTY, sortLayer = sLayer, sortOrder = sLayer == "Default" ? 6 : 0, anim4f = false, flipX = (obj.sx < 0) });
            }

            for (int ly = 0; ly < h; ly++)
                for (int lx = 0; lx < w; lx++)
                {
                    if (!em.hasArt[lx, ly]) continue;
                    int ux = sp.ox + lx, uy = sp.oy + ly;
                    if (!InBounds(ux, uy)) continue;
                    int idx = Idx(ux, uy);
                    embMapId[idx] = sp.id;

                    bool hasW0 = em.tileBuf[L02_WATER0][lx, ly] != 0;
                    bool isPureWater = false;
                    if (hasW0)
                    {
                        uint wv = em.tileBuf[L02_WATER0][lx, ly];
                        int wc = UnpackCol(wv), wr = UnpackRow(wv);
                        bool hasGroundCover = (em.tileBuf[L03_GRASS_LIGHT0][lx, ly] != 0 || em.tileBuf[L04_GRASS_SHADOW0][lx, ly] != 0);
                        isPureWater = (!hasGroundCover && wr >= 1 && wr <= 4 && wc >= 1 && wc <= 14)
                                   || (wr >= 6 && wr <= 8 && wc <= 5)
                                   || (!hasGroundCover && em.tileBuf[L07_CLIFFS0][lx, ly] == 0 && (ly <= 8 || ly >= h - 4 || lx <= 16));
                        if (wr >= 6 && wr <= 8 && wc <= 5) embHasWaterfall[idx] = true;
                    }
                    bool hasL1 = (em.tileBuf[L11_GRASS_LIGHT1][lx, ly] != 0 || em.tileBuf[L12_GRASS_SHADOW1][lx, ly] != 0);
                    uint cv = em.tileBuf[L07_CLIFFS0][lx, ly];
                    if (cv != 0)
                    {
                        byte csh = UnpackSheet(cv); int cc = UnpackCol(cv), cr = UnpackRow(cv);
                        bool isFlatTop = ((cc >= 2 && cc <= 3) || (cc >= 9 && cc <= 11)) && (cr >= 2 && cr <= 3);
                        bool isStair = (csh == SH_CLIFFS && cc <= 2 && cr >= 7 && cr <= 8);
                        if (isFlatTop) hasL1 = true;
                        else if (!isStair) { embHasCliff[idx] = true; embSolid[idx] = true; }
                    }
                    if (em.tileBuf[L09_NORTH_CLIFFS0][lx, ly] != 0) { embHasCliff[idx] = true; embSolid[idx] = true; }
                    embHasWater[idx] = isPureWater && !hasL1;
                    embHasGrassL0[idx] = em.tileBuf[L03_GRASS_LIGHT0][lx, ly] != 0;
                    embHasGrassS0[idx] = em.tileBuf[L04_GRASS_SHADOW0][lx, ly] != 0;
                    embHasGrassL1[idx] = em.tileBuf[L11_GRASS_LIGHT1][lx, ly] != 0;
                    embHasGrassS1[idx] = em.tileBuf[L12_GRASS_SHADOW1][lx, ly] != 0;
                    embElev[idx] = hasL1 ? (byte)2 : (embHasWater[idx] ? (byte)0 : (byte)1);
                }
            extractedMaps.Add(em);
            Console.WriteLine(string.Format("EXTRACTED {0,-24} at ({1,3},{2,3}) {3}x{4}, props={5}", sp.name, sp.ox, sp.oy, w, h, em.localProps.Count));
        }

        var q = new Queue<int>();
        for (int uy = 0; uy < MH; uy++)
            for (int ux = 0; ux < MW; ux++)
            {
                int i = Idx(ux, uy);
                if (embMapId[i] == 0) continue;
                bool edge = false;
                for (int dy = -1; dy <= 1 && !edge; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                        if (!InBounds(ux + dx, uy + dy) || embMapId[Idx(ux + dx, uy + dy)] != embMapId[i]) { edge = true; break; }
                if (edge) { embDistEdge[i] = 1; q.Enqueue(i); }
            }
        while (q.Count > 0)
        {
            int cur = q.Dequeue(); int cx = cur % MW, cy = cur / MW; byte d = embDistEdge[cur];
            if (d >= 25) continue;
            int[] dxs = { -1, 1, 0, 0 }, dys = { 0, 0, -1, 1 };
            for (int k = 0; k < 4; k++)
            {
                int nx = cx + dxs[k], ny = cy + dys[k];
                if (InBounds(nx, ny) && embMapId[Idx(nx, ny)] == embMapId[cur] && embDistEdge[Idx(nx, ny)] == 0)
                { embDistEdge[Idx(nx, ny)] = (byte)(d + 1); q.Enqueue(Idx(nx, ny)); }
            }
        }
    }

    // =========================================================================
    // PART 2: MULTI-ANGLE SINUOUS TALL-CLIFF ENGINE (ALL 8 DIRECTIONS!)
    // =========================================================================
    // Paints an undulating S-lobe where BOTH yLip[x] AND yTop[x] weave organically UP AND DOWN!
    static void PaintUndulatingLobe(int x0, int[] lipD, int[] lipL, int yLipStart, int[] topD, int[] topL, int yTopStart, int stairOffset = -1)
    {
        int totalW = 0; foreach (int l in lipL) totalW += l;
        int x1 = Math.Min(MW - 1, x0 + totalW - 1);
        int[] yl = new int[MW], yt = new int[MW];

        int cx = x0, cy = yLipStart;
        for (int s = 0; s < lipL.Length && cx <= x1; s++)
        {
            int d = lipD[s], len = lipL[s];
            if (d == -3) { for (int k = 0; k < len && cx <= x1; k++, cx++) yl[cx] = (k < 2) ? cy : (cy - 3); cy -= 3; }
            else if (d == +3) { for (int k = 0; k < len && cx <= x1; k++, cx++) yl[cx] = (k < 4) ? cy : (cy + 3); cy += 3; }
            else { cy += d; for (int k = 0; k < len && cx <= x1; k++, cx++) yl[cx] = cy; }
        }
        while (cx <= x1) { yl[cx] = cy; cx++; }
        // Guarantee >= 6 flat columns at East end if not touching East map border so preceding -3/+3 steps ALWAYS have full room!
        if (x1 < MW - 2 && x1 - x0 >= 10)
        {
            int eY = yl[Math.Max(x0, x1 - 5)];
            for (int x = Math.Max(x0, x1 - 5); x <= x1; x++) yl[x] = eY;
        }

        cx = x0; cy = yTopStart;
        for (int s = 0; s < topL.Length && cx <= x1; s++)
        {
            cy += topD[s];
            for (int k = 0; k < topL[s] && cx <= x1; k++, cx++) yt[cx] = cy;
        }
        while (cx <= x1) { yt[cx] = cy; cx++; }

        for (int x = x0; x <= x1; x++) yt[x] = Math.Max(yt[x], yl[x] + 4);
        if (x0 > 1) for (int k = 0; k < 4 && x0 + k <= x1; k++) yt[x0 + k] = Math.Max(yt[x0], yl[x0 + k] + 4);
        if (x1 < MW - 2) for (int k = 0; k < 4 && x1 - k >= x0; k++) yt[x1 - k] = Math.Max(yt[x1], yl[x1 - k] + 4);

        for (int x = x0; x <= x1; x++)
        {
            for (int y = yl[x]; y <= yt[x]; y++)
                if (InBounds(x, y)) { h1Sculpt[x, y] = true; elev[Idx(x, y)] = 2; }
            for (int dy = 1; dy <= 5; dy++)
                if (InBounds(x, yl[x] - dy)) cliffWallZone[Idx(x, yl[x] - dy)] = true;
        }

        if (stairOffset >= 3 && x0 + stairOffset + 4 <= x1)
        {
            int sx = x0 + stairOffset;
            if (yl[sx - 1] == yl[sx] && yl[sx + 1] == yl[sx] && yl[sx + 2] == yl[sx] && yl[sx + 3] == yl[sx])
                tallStairs.Add(new TallStairSpec { sx = sx, yLip = yl[sx] });
        }
    }

    // Topological sanitizer: fuses any accidental narrow vertical H0 gap (< 9 rows) between stacked lobes!
    static void HealStackedH1Gaps()
    {
        for (int x = 0; x < MW; x++)
        {
            int y = 0;
            while (y < MH)
            {
                while (y < MH && !h1Sculpt[x, y]) y++;
                if (y >= MH) break;
                while (y < MH && h1Sculpt[x, y]) y++;
                int gapStart = y;
                while (y < MH && !h1Sculpt[x, y]) y++;
                if (y < MH && (y - gapStart) <= 8)
                {
                    for (int gy = gapStart; gy < y; gy++)
                    {
                        h1Sculpt[x, gy] = true;
                        elev[Idx(x, gy)] = 2;
                        cliffWallZone[Idx(x, gy)] = false;
                    }
                }
            }
        }
    }

    static void BuildClosed2LevelWorld()
    {
        for (int i = 0; i < MW * MH; i++) { elev[i] = 1; surf[i] = 2; }

        // =====================================================================
        // 1. GRAND NORTHERN BORDER ALPINE RANGE (Extends into uy=319 — ZERO triangle roof!)
        //    Frames the S-curved North Headwater Gorge (ux=196..214) & WestEntrance!
        // =====================================================================
        // A. North-West Alpine Range (ux=88..194 -> cascades down-right & back up in sweeping amphitheaters, top=319!):
        PaintUndulatingLobe(88,
            new[] { 0, -3, -3, +3, -3, -3, 0, +3, -3, +3, +3, 0 },
            new[] { 7, 8,  8,  8,  8,  8,  12, 8, 8,  8,  8,  16 }, 276,
            new[] { 0 }, new[] { 110 }, 319, 60); // Stairs at ux=148 (yLip=261)!
        // B. North-East Alpine Range (ux=215..354 -> Horseshoe & S-curved alpine spurs, top=319!):
        PaintUndulatingLobe(215,
            new[] { 0, -3, -3, -3, 0, +3, -3, +3, +3, -3, +3, +3, 0 },
            new[] { 7, 8,  8,  8,  12, 8, 8,  8,  8,  8,  8,  8,  41 }, 265,
            new[] { 0 }, new[] { 140 }, 319, 34); // Stairs at ux=249 (yLip=256)!

        // =====================================================================
        // 2. WESTERN HIGHLAND RANGE — EAST-FACING N->S CASCADING S-LOBES!
        //    (Matches User's Image 2 & ShadyGlen Top-Left! Anchored at ux=0,
        //    stepping IN and OUT every 12-14 rows in rounded 3D rock headlands!)
        // =====================================================================
        // Upper West Range (North of West Main Road, uy=186..319):
        PaintUndulatingLobe(0, new[] { 0, -3, +3, -3, 0 }, new[] { 16, 8, 8, 8, 16 }, 300, new[] { 0 }, new[] { 56 }, 319); // x=0..55
        PaintUndulatingLobe(0, new[] { 0, +3, -3, 0 },     new[] { 14, 8, 8, 14 },    283, new[] { 0 }, new[] { 44 }, 303); // steps IN to x=43
        PaintUndulatingLobe(0, new[] { 0, -3, +3, -3, 0 }, new[] { 14, 8, 8, 8, 16 }, 266, new[] { 0, 0 }, new[] { 44, 10 }, 286, 18); // juts OUT to x=53!
        PaintUndulatingLobe(0, new[] { 0, -3, +3, 0 },     new[] { 12, 8, 8, 14 },    247, new[] { 0 }, new[] { 42 }, 269); // steps IN to x=41
        PaintUndulatingLobe(0, new[] { 0, -3, 0, +3, -3, 0 }, new[] { 10, 8, 8, 8, 8, 12 }, 226, new[] { 0 }, new[] { 54 }, 250, 20); // juts OUT to x=53!
        PaintUndulatingLobe(0, new[] { 0, +3, -3, 0 },     new[] { 10, 8, 8, 14 },    206, new[] { 0 }, new[] { 40 }, 229); // tapers IN to x=39
        PaintUndulatingLobe(0, new[] { 0, -3, +3, 0 },     new[] { 8,  8, 6, 8 },     190, new[] { 0 }, new[] { 30 }, 209); // tapers SW to x=29 above road!

        // Lower West Range (South of West Main Road, uy=22..162 — cascading S-lobes hugging West Lake & River!):
        PaintUndulatingLobe(0, new[] { 0, -3, +3, -3, 0 }, new[] { 12, 8, 8, 8, 14 }, 144,
            new[] { 0, +1, +1, -1, 0, -1, -1, 0 }, new[] { 10, 6, 6, 6, 6, 6, 4, 6 }, 156); // x=0..49
        PaintUndulatingLobe(0, new[] { 0, +3, -3, 0 },     new[] { 12, 8, 8, 11 },    126, new[] { 0 }, new[] { 39 }, 147); // steps IN to x=38
        PaintUndulatingLobe(0, new[] { 0, -3, 0, +3, -3, 0 }, new[] { 10, 8, 8, 8, 8, 10 }, 106, new[] { 0 }, new[] { 52 }, 129, 18); // juts OUT to x=51!
        PaintUndulatingLobe(0, new[] { 0, -3, +3, 0 },     new[] { 10, 8, 8, 13 },    86,  new[] { 0 }, new[] { 39 }, 109); // steps IN to x=38
        PaintUndulatingLobe(0, new[] { 0, -3, +3, -3, 0 }, new[] { 10, 8, 8, 8, 14 }, 66,  new[] { 0 }, new[] { 48 }, 89, 16); // juts OUT to x=47!
        PaintUndulatingLobe(0, new[] { 0, +3, -3, 0 },     new[] { 8,  8, 8, 12 },    44,  new[] { 0 }, new[] { 36 }, 69);  // tapers IN to x=35
        PaintUndulatingLobe(0, new[] { 0, -3, +1, 0 },     new[] { 8,  6, 4, 8 },     26,  new[] { 0 }, new[] { 26 }, 47);  // tapers SW to x=25!

        // =====================================================================
        // 3. EASTERN HIGHLAND RANGE — WEST-FACING N->S CASCADING S-LOBES!
        //    (Matches User's Image 4! Anchored at ux=447, stepping Westward &
        //    Eastward every 14-18 rows in 9-12 col rounded 3D rock promontories!)
        // =====================================================================
        // Upper East Range (North of East Main Road, uy=182..319):
        PaintUndulatingLobe(392, new[] { 0, -3, +3, -3, 0 }, new[] { 12, 8, 8, 8, 20 }, 300, new[] { 0 }, new[] { 56 }, 319); // juts W to 392
        PaintUndulatingLobe(403, new[] { 0, -3, +3, 0 },     new[] { 12, 8, 8, 17 },    282, new[] { 0 }, new[] { 45 }, 304); // recesses E to 403 (11 cols!)
        PaintUndulatingLobe(390, new[] { 0, +3, -3, +3, 0 }, new[] { 13, 8, 8, 8, 21 }, 260,
            new[] { 0, +1, 0 }, new[] { 9, 4, 45 }, 272, 16); // juts W by 13 cols to 390 (yTop=272 on 390..402, 273->285 fuse on 403..447? Set 285 on 403..447!):
        for (int x = 403; x <= 447; x++) for (int y = 260; y <= 285; y++) { h1Sculpt[x, y] = true; elev[Idx(x, y)] = 2; }
        PaintUndulatingLobe(402, new[] { 0, -3, +3, 0 },     new[] { 12, 8, 8, 18 },    240, new[] { 0 }, new[] { 46 }, 264); // recesses E to 402
        PaintUndulatingLobe(390, new[] { 0, -3, +3, -3, 0 }, new[] { 12, 8, 8, 8, 22 }, 216, new[] { 0 }, new[] { 12 }, 228, 18); // juts W to 390!
        for (int x = 402; x <= 447; x++) for (int y = 216; y <= 244; y++) { h1Sculpt[x, y] = true; elev[Idx(x, y)] = 2; }
        PaintUndulatingLobe(406, new[] { 0, +3, -3, 0 },     new[] { 10, 8, 8, 16 },    194, new[] { 0 }, new[] { 42 }, 220); // tapers E to 406 above East Road!

        // Lower East Range (South of East Main Road, uy=22..154 — West-facing S-lobes!):
        PaintUndulatingLobe(396, new[] { 0, -3, +3, -3, 0 }, new[] { 12, 8, 8, 8, 16 }, 138,
            new[] { 0, +1, +1, -1, +1, -1, 0 }, new[] { 8, 6, 6, 6, 6, 6, 14 }, 149); // juts W to 396
        PaintUndulatingLobe(407, new[] { 0, -3, +3, 0 },     new[] { 11, 8, 8, 14 },    118, new[] { 0 }, new[] { 41 }, 142); // recesses E to 407 (11 cols!)
        PaintUndulatingLobe(394, new[] { 0, +3, -3, +3, 0 }, new[] { 13, 8, 8, 8, 17 }, 94,  new[] { 0 }, new[] { 13 }, 106, 16); // juts W to 394!
        for (int x = 407; x <= 447; x++) for (int y = 94; y <= 122; y++) { h1Sculpt[x, y] = true; elev[Idx(x, y)] = 2; }
        PaintUndulatingLobe(406, new[] { 0, -3, +3, 0 },     new[] { 11, 8, 8, 15 },    72,  new[] { 0 }, new[] { 42 }, 98);  // recesses E to 406
        PaintUndulatingLobe(392, new[] { 0, -3, +3, -3, 0 }, new[] { 14, 8, 8, 8, 18 }, 46,  new[] { 0 }, new[] { 14 }, 59, 18); // juts W to 392!
        for (int x = 406; x <= 447; x++) for (int y = 46; y <= 76; y++) { h1Sculpt[x, y] = true; elev[Idx(x, y)] = 2; }
        PaintUndulatingLobe(410, new[] { 0, +3, -1, 0 },     new[] { 10, 8, 6, 14 },    26,  new[] { 0 }, new[] { 38 }, 50);  // tapers SE!

        // =====================================================================
        // 4. SHADY GLEN CLOSED 2-LEVEL MULTI-LOBE HIGHLAND (ZERO PYRAMID, ZERO DAM!)
        // =====================================================================
        // West Flank (ux=150..223): S-curved multi-lobe highland joining ShadyGlen West Canyon Cliff at yLip=72!
        PaintUndulatingLobe(184, new[] { 0, -3, +3, 0 }, new[] { 10, 8, 8, 14 }, 98,
            new[] { 0, +1, +1, -1, +1, -1, 0 }, new[] { 8, 6, 6, 6, 6, 4, 4 }, 112); // Top NW shoulder (184..223)
        PaintUndulatingLobe(166, new[] { 0, -3, +3, 0 }, new[] { 10, 8, 8, 32 }, 84,
            new[] { 0, +1, 0 }, new[] { 12, 6, 40 }, 96); // Middle West jutting spur (166..223)
        for (int x = 184; x <= 223; x++) for (int y = 84; y <= 102; y++) { h1Sculpt[x, y] = true; elev[Idx(x, y)] = 2; }
        PaintUndulatingLobe(150,
            new[] { 0, -3, +3, -3, -3, +3, -3, 0 },
            new[] { 8, 8,  8,  8,  8,  8,  8,  18 }, 81, // Weaves 81->78->81->78->75->78->75... wait: let's end at exact 72!
            new[] { 0, +1, 0 }, new[] { 10, 6, 58 }, 91, -1);
        // Re-sculpt bottom West ShadyGlen chain cleanly so yLip weaves 81->78->75->78->75->72 and joins ux=222 at exact 72!
        for (int x = 150; x <= 223; x++) for (int y = 66; y <= 92; y++) { h1Sculpt[x, y] = false; elev[Idx(x, y)] = 1; cliffWallZone[Idx(x, y)] = false; }
        PaintUndulatingLobe(150,
            new[] { 0, -3, -3, +3, -3, -3, 0 },
            new[] { 8, 8,  8,  8,  8,  8,  26 }, 81, // 81 -> 78 -> 75 -> 78 -> 75 -> 72 (exact canyon join at 72!)
            new[] { 0, +1, -1, +1, 0 }, new[] { 8, 4, 4, 4, 54 }, 90, 52); // Stairs at ux=202 (yLip=72)!
        for (int x = 166; x <= 223; x++) for (int y = 78; y <= 98; y++) { h1Sculpt[x, y] = true; elev[Idx(x, y)] = 2; }

        // East Flank (ux=247..316): Asymmetric multi-lobe highland joining ShadyGlen East Canyon Cliff at yLip=64!
        PaintUndulatingLobe(247, new[] { 0, -3, +3, 0 }, new[] { 14, 8, 8, 10 }, 98,
            new[] { 0, +1, -1, +1, -1, -1, 0 }, new[] { 6, 6, 6, 6, 6, 4, 6 }, 113); // Top NE shoulder (247..286)
        PaintUndulatingLobe(247, new[] { 0, +3, -3, 0 }, new[] { 38, 6, 6, 8 }, 84,
            new[] { 0, -1, 0 }, new[] { 40, 6, 12 }, 98); // Middle East jutting spur (247..304)
        for (int x = 247; x <= 286; x++) for (int y = 84; y <= 102; y++) { h1Sculpt[x, y] = true; elev[Idx(x, y)] = 2; }
        PaintUndulatingLobe(247,
            new[] { 0, +3, +3, -3, +3, +3, +3, 0 },
            new[] { 16, 8, 8,  8,  8,  8,  6,  8 }, 64, // Starts at 64 (exact canyon join + stairs ux=253!), weaves 64->67->70->67(PROMONTORY!)->70->73->76!
            new[] { 0 }, new[] { 58 }, 88, 6); // Stairs at ux=253 (yLip=64)!
        for (int x = 305; x <= 316; x++) for (int y = 84; y <= 88; y++) if (h1Sculpt[x, y] && y > 82) { h1Sculpt[x, y] = false; elev[Idx(x, y)] = 1; }
        // Re-cap clean East nose on ux=305..316 at yTop=81 (yl=76 + 5)
        for (int x = 304; x <= 316; x++) for (int y = 76; y <= 81; y++) { h1Sculpt[x, y] = true; elev[Idx(x, y)] = 2; }
        for (int x = 305; x <= 316; x++) for (int y = 82; y <= 92; y++) { h1Sculpt[x, y] = false; elev[Idx(x, y)] = 1; }

        // Undulating North Crown of ShadyGlen (ux=218..252, overlooking Lakeside South Lake — ZERO straight line at uy=115!):
        for (int ux = 218; ux <= 252; ux++)
        {
            int wobTop = 114 + ((ux >= 224 && ux <= 233) ? 2 : 0) - ((ux >= 238 && ux <= 245) ? 1 : 0);
            for (int uy = 105; uy <= wobTop; uy++) { h1Sculpt[ux, uy] = true; elev[Idx(ux, uy)] = 2; }
        }

        // =====================================================================
        // 5. MID-VALLEY MULTI-ANGLE S-RIDGES, PROMONTORIES & LAKESIDE EXTENSIONS!
        //    (Directly showcasing ALL orientations from User's 5 Reference Images!)
        // =====================================================================
        // A. SW -> NE S-Curved Multi-Lobe Ridge in NW Valley (Matches Image 1! ux=86..152, uy=202..238):
        PaintUndulatingLobe(86,
            new[] { 0, -3, 0, +3, +1, +3, +3, -1, +3, 0 },
            new[] { 6, 6,  4, 8,  4,  8,  8,  4,  8,  10 }, 208,
            new[] { 0, +1, +1, -1, +1, +1, +1, +1, 0, +1, +1, +1, -1, 0 },
            new[] { 6, 4,  4,  4,  4,  4,  4,  4,  6, 4,  4,  4,  6,  8 }, 216, 56);

        // B. NW -> SE S-Curved Promontory & Cove Ridge in SW Valley (Matches Image 5 with Jutting Chest Headland! ux=86..156, uy=16..54):
        PaintUndulatingLobe(86,
            new[] { 0, -3, 0, -3, -3, +3, -3, -3, -1, 0 },
            new[] { 11, 8, 4, 8,  8,  8,  8,  6,  4,  7 }, 40, // 40(stairs!) -> 37(cove) -> 34 -> 31(PROMONTORY!) -> 34(cove) -> 31 -> 28 -> 27!
            new[] { 0, -1, 0, -1, -1, +1, -1, -1, -1, -1, -1, 0, -1, 0 },
            new[] { 9, 4,  6, 4,  4,  6,  5,  5,  5,  5,  5,  5, 4,  5 }, 49, 4); // Recessed stairs on NW headland at ux=90 (yLip=40)!

        // C. NE -> SW S-Curved Peninsula in NE Valley (Matches Image 3! ux=292..356, uy=202..240):
        PaintUndulatingLobe(292,
            new[] { 0, +3, -1, +3, +3, -3, +3, +3, 0 },
            new[] { 8, 8,  4,  8,  8,  8,  8,  6,  7 }, 206,
            new[] { 0, +1, +1, 0, +1, +1, -1, +1, +1, +1, 0 },
            new[] { 8, 5,  5,  6, 5,  5,  6,  5,  5,  6,  9 }, 214, 4);

        // D. SW -> NE S-Curved Multi-Lobe Foothills in SE Valley (Matches Image 1! ux=272..340, uy=16..52):
        PaintUndulatingLobe(272,
            new[] { 0, +3, -3, +3, +3, +1, +3, 0 },
            new[] { 10, 8, 8,  8,  8,  4,  8,  12 }, 22,
            new[] { 0, +1, 0, +1, +1, -1, +1, +1, +1, +1, 0 },
            new[] { 8, 6,  6, 6,  6,  6,  6,  6,  6,  4,  6 }, 30, 4); // Stairs at ux=276 (yLip=22)!

        // E. Lakeside Seamless Multi-Lobe East Headland (ux=252..294, uy=155..192 — ZERO triangle fin!):
        PaintUndulatingLobe(252, new[] { 0, -3, +3, 0 }, new[] { 12, 8, 8, 10 }, 176,
            new[] { 0, +1, -1, -1, 0 }, new[] { 12, 6, 6, 6, 8 }, 190);
        PaintUndulatingLobe(252, new[] { 0, +3, -3, +3, 0 }, new[] { 14, 8, 8, 6, 8 }, 155,
            new[] { 0 }, new[] { 32 }, 179, 5); // Stairs at ux=257 (yLip=155)!
        for (int x = 284; x <= 295; x++) for (int y = 165; y <= 180; y++) if (y > 163) { h1Sculpt[x, y] = false; elev[Idx(x, y)] = 1; }

        // F. Lakeside NW Scenic Multi-Lobe Bluff (ux=142..181, uy=176..196 — wraps organically West of Lakeside waterfall!):
        PaintUndulatingLobe(142,
            new[] { 0, -3, +3, -1, 0 },
            new[] { 8, 8,  8,  6,  9 }, 182,
            new[] { 0, +1, +1, -1, -1, 0 },
            new[] { 8, 6,  8,  6,  5,  6 }, 190);

        // G. Scenic River/Lake Multi-Lobe Knolls (like RiverBend & CaveEntrance!):
        PaintUndulatingLobe(68,  new[] { 0, -1, +1, 0 }, new[] { 6, 4, 4, 8 }, 149, new[] { 0, +1, -1, 0 }, new[] { 6, 5, 5, 6 }, 155); // West Grand Lake Island
        PaintUndulatingLobe(318, new[] { 0, -3, +3, 0 }, new[] { 7, 8, 8, 8 }, 104, new[] { 0, +1, -1, 0 }, new[] { 8, 7, 7, 9 }, 111); // East Meadow Outcrop

        HealStackedH1Gaps();

        // =====================================================================
        // 6. ORGANIC H0 LAKES, BAYS & S-CURVED RIVERS!
        // =====================================================================
        Action<double, double, double, double, int, byte, byte> PaintLobe = (cx, cy, rx, ry, seed, setE, setS) =>
        {
            int x0 = Clamp((int)(cx - rx * 1.6), 0, MW - 1), x1 = Clamp((int)(cx + rx * 1.6), 0, MW - 1);
            int y0 = Clamp((int)(cy - ry * 1.6), 0, MH - 1), y1 = Clamp((int)(cy + ry * 1.6), 0, MH - 1);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    if (h1Sculpt[x, y] || cliffWallZone[Idx(x, y)]) continue;
                    double wx = x + (SNoise(x * 0.09, y * 0.09, seed) - 0.5) * rx * 0.75;
                    double wy = y + (SNoise(x * 0.09, y * 0.09, seed + 17) - 0.5) * ry * 0.75;
                    double d = Math.Sqrt(Math.Pow((wx - cx) / rx, 2) + Math.Pow((wy - cy) / ry, 2));
                    if (d + (SNoise(x * 0.16, y * 0.16, seed + 41) - 0.5) * 0.36 <= 1.0)
                    {
                        if (setE != 255) elev[Idx(x, y)] = setE;
                        if (setS != 255) surf[Idx(x, y)] = setS;
                    }
                }
        };

        Action<Pt[], double, int, byte, byte, bool> PaintRibbon = (ctrl, radius, seed, setE, setS, onlyLand) =>
        {
            var pts = SampleSpline(ctrl, 24);
            for (int i = 0; i < pts.Count - 1; i++)
            {
                double ax = pts[i].x, ay = pts[i].y, bx = pts[i + 1].x, by = pts[i + 1].y;
                int steps = Math.Max(1, (int)Math.Ceiling(Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay)) * 2.5));
                for (int k = 0; k <= steps; k++)
                {
                    double t = (double)k / steps;
                    double px = ax + (bx - ax) * t, py = ay + (by - ay) * t;
                    double rWob = radius + (SNoise(px * 0.15, py * 0.15, seed) - 0.5) * Math.Max(1.6, radius * 0.65);
                    int r = (int)Math.Ceiling(rWob + 1.5);
                    for (int dy = -r; dy <= r; dy++)
                        for (int dx = -r; dx <= r; dx++)
                        {
                            int gx = (int)Math.Round(px) + dx, gy = (int)Math.Round(py) + dy;
                            if (!InBounds(gx, gy) || h1Sculpt[gx, gy] || cliffWallZone[Idx(gx, gy)]) continue;
                            if (setE == 255 && setS == 4)
                            {
                                if (InBounds(gx, gy + 2) && h1Sculpt[gx, gy + 2]) continue;
                                if (InBounds(gx, gy - 2) && h1Sculpt[gx, gy - 2]) continue;
                            }
                            if (onlyLand && elev[Idx(gx, gy)] == 0) continue;
                            if (Math.Sqrt(dx * dx + dy * dy) <= rWob)
                            {
                                if (setE != 255) elev[Idx(gx, gy)] = setE;
                                if (setS != 255) surf[Idx(gx, gy)] = setS;
                            }
                        }
                }
            }
        };

        // 1. North & South Great Lake Straits + Seamless West Lakeside River Cove!
        PaintLobe(230, 203, 22, 9, 301, 0, 0);
        PaintRibbon(new Pt[] { new Pt(212, 203), new Pt(198, 203), new Pt(188, 199), new Pt(187, 192) }, 3.4, 303, 0, 1, false);
        PaintLobe(236, 128, 20, 6, 304, 0, 0);

        // 2. West Grand Lake, SW Lagoon & Winding S-Curved Rivers (hugs East-facing West Highland!)
        PaintLobe(78, 150, 22, 14, 305, 0, 0);
        PaintLobe(104, 134, 15, 10, 306, 0, 0);
        PaintLobe(82, 86, 18, 12, 307, 0, 0);
        PaintRibbon(new Pt[] { new Pt(188, 166), new Pt(176, 160), new Pt(154, 140), new Pt(126, 132), new Pt(98, 136) }, 4.8, 308, 0, 1, false);
        PaintLobe(180, 162, 8, 7, 3081, 0, 0);
        PaintRibbon(new Pt[] { new Pt(82, 136), new Pt(90, 110), new Pt(76, 82), new Pt(62, 54), new Pt(76, 26), new Pt(82, 0) }, 4.8, 309, 0, 1, false);
        PaintRibbon(new Pt[] { new Pt(68, 319), new Pt(76, 290), new Pt(66, 256), new Pt(76, 226), new Pt(62, 198), new Pt(70, 174), new Pt(74, 160) }, 4.2, 310, 0, 1, false);
        PaintLobe(72, 256, 8, 6, 3101, 0, 0);
        for (int ux = 64; ux <= 94; ux++)
            for (int uy = 141; uy <= 160; uy++)
                if (h1Sculpt[ux, uy]) elev[Idx(ux, uy)] = 2;
                else if (cliffWallZone[Idx(ux, uy)]) elev[Idx(ux, uy)] = 1;

        // 3. East Grand Lake, NE Cove & Winding S-Curved Rivers (hugs West-facing East Highland!)
        PaintLobe(354, 158, 21, 14, 313, 0, 0);
        PaintLobe(372, 198, 14, 10, 314, 0, 0);
        PaintRibbon(new Pt[] { new Pt(256, 141), new Pt(272, 141), new Pt(298, 144), new Pt(324, 152), new Pt(344, 156) }, 4.8, 315, 0, 1, false);
        PaintRibbon(new Pt[] { new Pt(358, 148), new Pt(372, 120), new Pt(354, 86), new Pt(348, 52), new Pt(366, 22), new Pt(354, 0) }, 4.8, 316, 0, 1, false);
        PaintRibbon(new Pt[] { new Pt(374, 319), new Pt(362, 290), new Pt(374, 258), new Pt(362, 226), new Pt(372, 198) }, 4.2, 317, 0, 1, false);
        PaintLobe(366, 260, 8, 6, 3171, 0, 0);

        // 4. S-Curved North Headwater Gorge Stream & South ShadyGlen Outflow Stream
        PaintRibbon(new Pt[] { new Pt(200, 319), new Pt(208, 298), new Pt(201, 276), new Pt(206, 256), new Pt(208, 240) }, 3.8, 319, 0, 1, false);
        PaintLobe(205, 286, 7, 5, 3191, 0, 0);
        PaintRibbon(new Pt[] { new Pt(234, 58), new Pt(226, 36), new Pt(234, 16), new Pt(224, 0) }, 4.4, 320, 0, 1, false);

        SanitizeWaterMask();

        for (int i = 0; i < MW * MH; i++)
            if (embMapId[i] != 0) elev[i] = embElev[i];

        // =====================================================================
        // 7. ORGANIC VALLEY V2 TRAILS, STARTER FARM & BOULDER EARTH CLEARINGS!
        // =====================================================================
        PaintLobe(131, 162, 15, 10, 330, 1, 9);

        // Winding Valley Trails (tapering organically & connecting all bridges, farms & stairs!)
        PaintRibbon(new Pt[] { new Pt(0, 176), new Pt(32, 174), new Pt(62, 174), new Pt(88, 173), new Pt(112, 168), new Pt(131, 164), new Pt(148, 152), new Pt(148, 136) }, 2.0, 401, 255, 4, true);
        PaintRibbon(new Pt[] { new Pt(148, 126), new Pt(144, 96), new Pt(154, 64), new Pt(203, 64), new Pt(218, 38), new Pt(246, 36), new Pt(254, 56), new Pt(277, 15), new Pt(322, 84), new Pt(322, 126), new Pt(292, 134) }, 1.9, 402, 255, 4, true);
        // Clean South Loop Road + Stair Approaches
        PaintRibbon(new Pt[] { new Pt(254, 56), new Pt(294, 56), new Pt(322, 84) }, 2.0, 4021, 255, 4, true);
        PaintSculptedH1Trail(new Pt[] { new Pt(203, 73), new Pt(212, 76), new Pt(224, 76) }, 1.8);
        PaintSculptedH1Trail(new Pt[] { new Pt(245, 76), new Pt(253, 71), new Pt(254, 65) }, 1.8);
        PaintRibbon(new Pt[] { new Pt(292, 154), new Pt(316, 168), new Pt(348, 178), new Pt(384, 172), new Pt(418, 174), new Pt(447, 174) }, 2.0, 403, 255, 4, true);
        PaintRibbon(new Pt[] { new Pt(44, 176), new Pt(56, 202), new Pt(86, 198), new Pt(143, 224), new Pt(149, 254), new Pt(190, 224) }, 1.9, 404, 255, 4, true);
        PaintRibbon(new Pt[] { new Pt(246, 222), new Pt(250, 249), new Pt(296, 198), new Pt(362, 216), new Pt(384, 174) }, 1.9, 405, 255, 4, true);
        PaintRibbon(new Pt[] { new Pt(54, 172), new Pt(58, 142), new Pt(62, 92), new Pt(56, 55), new Pt(91, 33), new Pt(154, 64) }, 1.9, 406, 255, 4, true);
        PaintRibbon(new Pt[] { new Pt(246, 36), new Pt(246, 18), new Pt(246, 0) }, 2.0, 407, 255, 4, true);
        PaintRibbon(new Pt[] { new Pt(322, 84), new Pt(368, 85), new Pt(374, 128), new Pt(384, 172) }, 1.9, 408, 255, 4, true);

        // Organic Valley V2 Boulder Clearings scattered near cliffs & meadows (JUST LIKE IMAGES 1-5 & LAKESIDE!)
        int[,] boulderClearings = {
            { 108, 198, 5, 4 }, { 126, 206, 4, 3 }, { 118, 24, 5, 4 },  { 138, 18, 4, 3 },
            { 56, 238, 5, 4 },  { 52, 272, 4, 3 },  { 54, 118, 5, 4 },  { 48, 36, 4, 3 },
            { 382, 234, 5, 4 }, { 386, 270, 4, 3 }, { 384, 108, 5, 4 }, { 384, 38, 5, 4 },
            { 312, 196, 5, 4 }, { 336, 206, 4, 3 }, { 298, 18, 5, 4 },  { 318, 26, 4, 3 },
            { 176, 66, 5, 4 },  { 284, 58, 5, 4 },  { 166, 248, 5, 4 }, { 272, 246, 5, 4 }
        };
        for (int k = 0; k < boulderClearings.GetLength(0); k++)
        {
            int cx = boulderClearings[k, 0], cy = boulderClearings[k, 1], rx = boulderClearings[k, 2], ry = boulderClearings[k, 3];
            PaintLobe(cx, cy, rx, ry, 800 + k * 7, 255, 4);
            // Place a 2-rock Granite cluster (1 Large + 1 Medium/Small) with Shadows right in the clearing!
            if (InBounds(cx, cy) && elev[Idx(cx, cy)] == 1 && !cliffWallZone[Idx(cx, cy)])
            {
                int rBig = k % 4, rSml = 6 + (k % 5);
                props.Add(new PropItem { relPath = string.Format(@"04_Rocks_And_Cliffs\wildernessObjectsRocks0{0}Shadow.png", rBig), ux = cx - 0.1f, uy = cy - 0.1f, sortLayer = "Default", sortOrder = 6 });
                props.Add(new PropItem { relPath = string.Format(@"04_Rocks_And_Cliffs\wildernessObjectsRocks0{0}.png", rBig), ux = cx, uy = cy, sortLayer = "Objects", sortOrder = 0 });
                collision[Idx(cx, cy)] = true;
                int sx2 = cx + ((k & 1) == 0 ? 2 : -2), sy2 = cy - 1;
                if (InBounds(sx2, sy2) && elev[Idx(sx2, sy2)] == 1 && !cliffWallZone[Idx(sx2, sy2)])
                {
                    props.Add(new PropItem { relPath = string.Format(@"04_Rocks_And_Cliffs\wildernessObjectsRocks{0:00}Shadow.png", rSml), ux = sx2 - 0.1f, uy = sy2 - 0.1f, sortLayer = "Default", sortOrder = 6 });
                    props.Add(new PropItem { relPath = string.Format(@"04_Rocks_And_Cliffs\wildernessObjectsRocks{0:00}.png", rSml), ux = sx2, uy = sy2, sortLayer = "Objects", sortOrder = 0 });
                }
            }
        }
        // Add Treasure Chest & Boulder on the SW Promontory Headland (ux=120, uy=34 — homage to User's Image 5!)
        if (InBounds(120, 34) && h1Sculpt[120, 34])
        {
            props.Add(new PropItem { relPath = @"04_Rocks_And_Cliffs\wildernessObjectsRocks01Shadow.png", ux = 118.9f, uy = 34.9f, sortLayer = "Default", sortOrder = 15 });
            props.Add(new PropItem { relPath = @"04_Rocks_And_Cliffs\wildernessObjectsRocks01.png", ux = 119f, uy = 35f, sortLayer = "Objects", sortOrder = 0 });
            props.Add(new PropItem { relPath = @"07_ExtractedOriginalProps\treasure_closed.png", ux = 121.5f, uy = 33.5f, sortLayer = "Objects", sortOrder = 0 });
        }

        int[,] flowers = {
            { 126, 190, 14, 9 },  { 142, 108, 12, 9 }, { 308, 184, 14, 9 }, { 304, 68, 13, 8 },
            { 372, 152, 12, 9 },  { 58, 162, 10, 7 },  { 306, 232, 14, 9 }, { 112, 244, 13, 9 },
            { 72, 42, 12, 9 },    { 182, 42, 12, 8 },  { 266, 42, 12, 8 },  { 374, 62, 12, 8 },
            { 24, 242, 12, 9 },   { 156, 286, 14, 9 }, { 268, 286, 15, 9 }, { 196, 94, 11, 8 },
            { 272, 92, 11, 8 },   { 418, 236, 12, 9 }, { 418, 112, 12, 9 }
        };
        for (int k = 0; k < flowers.GetLength(0); k++)
        {
            int fx = flowers[k, 0], fy = flowers[k, 1], frx = flowers[k, 2], fry = flowers[k, 3];
            for (int y = Math.Max(2, fy - fry); y <= Math.Min(MH - 3, fy + fry); y++)
                for (int x = Math.Max(2, fx - frx); x <= Math.Min(MW - 3, fx + frx); x++)
                {
                    int idx = Idx(x, y);
                    if (embMapId[idx] != 0 || elev[idx] == 0 || surf[idx] == 4 || surf[idx] == 9 || cliffWallZone[idx]) continue;
                    double d = Math.Sqrt(Math.Pow((x - fx) / (double)frx, 2) + Math.Pow((y - fy) / (double)fry, 2));
                    if (d + (SNoise(x * 0.18, y * 0.18, 480 + k) - 0.5) * 0.35 <= 1.0) surf[idx] = 5;
                }
        }

        for (int uy = 158; uy <= 166; uy++)
            for (int ux = 124; ux <= 138; ux++)
                if (elev[Idx(ux, uy)] == 1) surf[Idx(ux, uy)] = 9;

        // =====================================================================
        // 8. UNIFIED 2-TONE GRASS MASKS + AUTOMATIC CAST CLIFF SHADOWS!
        // =====================================================================
        for (int uy = 0; uy < MH; uy++)
            for (int ux = 0; ux < MW; ux++)
            {
                int i = Idx(ux, uy);
                if (embMapId[i] != 0)
                {
                    gLight0Mask[i]  = embHasGrassL0[i];
                    gShadow0Mask[i] = embHasGrassS0[i];
                    gLight1Mask[i]  = embHasGrassL1[i];
                    gShadow1Mask[i] = embHasGrassS1[i];
                    continue;
                }
                byte e = elev[i], s = surf[i];
                if (e == 0) continue;
                bool isDirt = (s == 4 || s == 9);
                double n = Fbm(ux, uy, 404) - (s == 5 ? 0.15 : 0.0);

                // Authentic Cast Cliff Shadow extending 3-5 tiles below every tall South cliff!
                bool castShadow = false;
                for (int dy = 4; dy <= 9; dy++)
                    if (InBounds(ux, uy + dy) && h1Sculpt[ux, uy + dy] && !h1Sculpt[ux, uy + dy - 1]) { castShadow = true; break; }

                if (e == 2 || cliffWallZone[i])
                {
                    gLight0Mask[i] = true;
                    if (castShadow || n >= 0.53) gShadow0Mask[i] = true;
                }
                else if (e == 1 && !isDirt)
                {
                    gLight0Mask[i] = true;
                    if (castShadow || n >= 0.52) gShadow0Mask[i] = true;
                }

                if (e == 2 && !isDirt)
                {
                    bool interiorH1 = true;
                    for (int dy = -2; dy <= 2 && interiorH1; dy++)
                        for (int dx = -2; dx <= 2; dx++)
                        {
                            int nx = ux + dx, ny = uy + dy;
                            if (!InBounds(nx, ny)) continue; // Map borders ARE solid interior mountain!
                            bool neighborIsH1 = h1Sculpt[nx, ny] || embElev[Idx(nx, ny)] == 2 || embMapId[Idx(nx, ny)] == 3;
                            if (!neighborIsH1) { interiorH1 = false; break; }
                        }
                    if (interiorH1)
                    {
                        gLight1Mask[i] = true;
                        if (n >= 0.49) gShadow1Mask[i] = true;
                    }
                }
            }

        SmoothBoolOutsideEmbedded(gLight0Mask, 1);
        SmoothBoolOutsideEmbedded(gShadow0Mask, 2);
        SmoothBoolOutsideEmbedded(gShadow1Mask, 1);
        for (int uy = 0; uy < MH; uy++)
            for (int ux = 0; ux < MW; ux++)
            {
                int i = Idx(ux, uy);
                if (embMapId[i] == 0 && (h1Sculpt[ux, uy] || cliffWallZone[i])) gLight0Mask[i] = true;
                if (embMapId[i] == 0 && !gLight0Mask[i]) gShadow0Mask[i] = false;
                if (embMapId[i] == 0 && !gLight1Mask[i]) gShadow1Mask[i] = false;
            }
    }

    static void PaintSculptedH1Trail(Pt[] ctrl, double radius)
    {
        var pts = SampleSpline(ctrl, 20);
        for (int i = 0; i < pts.Count; i++)
        {
            int r = (int)Math.Ceiling(radius + 1);
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int gx = (int)Math.Round(pts[i].x) + dx, gy = (int)Math.Round(pts[i].y) + dy;
                    if (InBounds(gx, gy) && h1Sculpt[gx, gy] && Math.Sqrt(dx * dx + dy * dy) <= radius)
                        surf[Idx(gx, gy)] = 4;
                }
        }
    }

    static void SmoothBoolOutsideEmbedded(bool[] mask, int passes)
    {
        bool[] tmp = new bool[mask.Length];
        for (int p = 0; p < passes; p++)
        {
            Array.Copy(mask, tmp, mask.Length);
            for (int y = 1; y < MH - 1; y++)
                for (int x = 1; x < MW - 1; x++)
                {
                    int i = Idx(x, y);
                    if (embMapId[i] != 0) continue;
                    int cnt = 0;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                            if (mask[Idx(x + dx, y + dy)]) cnt++;
                    tmp[i] = mask[i] ? (cnt >= 4) : (cnt >= 6);
                }
            Array.Copy(tmp, mask, mask.Length);
        }
    }

    static void SanitizeWaterMask()
    {
        bool[] w = new bool[MW * MH], tmp = new bool[MW * MH];
        for (int i = 0; i < MW * MH; i++) w[i] = elev[i] == 0;
        for (int p = 0; p < 2; p++)
        {
            Array.Copy(w, tmp, w.Length);
            for (int y = 1; y < MH - 1; y++)
                for (int x = 1; x < MW - 1; x++)
                {
                    int i = Idx(x, y);
                    if (embMapId[i] != 0 || h1Sculpt[x, y] || cliffWallZone[i]) { tmp[i] = false; continue; }
                    int n4 = (w[Idx(x, y + 1)] ? 1 : 0) + (w[Idx(x, y - 1)] ? 1 : 0)
                           + (w[Idx(x - 1, y)] ? 1 : 0) + (w[Idx(x + 1, y)] ? 1 : 0);
                    if (w[i] && n4 <= 1) tmp[i] = false;
                    else if (!w[i] && n4 >= 3) tmp[i] = true;
                }
            Array.Copy(tmp, w, w.Length);
        }
        for (int i = 0; i < MW * MH; i++)
        {
            int x = i % MW, y = i / MW;
            if (embMapId[i] != 0 || h1Sculpt[x, y]) continue;
            if (w[i] && !cliffWallZone[i]) { elev[i] = 0; surf[i] = 1; }
            else if (!w[i] && elev[i] == 0) { elev[i] = 1; surf[i] = 2; }
        }
    }

    // =========================================================================
    // PART 3: BRIDGES, RECESSED STAIRS, BEVELED GRASS & MULTI-ANGLE TALL CLIFFS!
    // =========================================================================
    static void ResolveBridgesAndStairs()
    {
        bridges.Add(new BridgeSpec { x0 = 144, y0 = 128, bw = 8,  bh = 16, isArch = false, isVertical = true  });
        bridges.Add(new BridgeSpec { x0 = 288, y0 = 134, bw = 8,  bh = 18, isArch = false, isVertical = true  });
        bridges.Add(new BridgeSpec { x0 = 346, y0 = 83,  bw = 18, bh = 6,  isArch = true,  isVertical = false });
        bridges.Add(new BridgeSpec { x0 = 54,  y0 = 52,  bw = 20, bh = 6,  isArch = false, isVertical = false });
        bridges.Add(new BridgeSpec { x0 = 218, y0 = 32,  bw = 16, bh = 6,  isArch = true,  isVertical = false });
        bridges.Add(new BridgeSpec { x0 = 56,  y0 = 199, bw = 20, bh = 6,  isArch = true,  isVertical = false });
        bridges.Add(new BridgeSpec { x0 = 356, y0 = 213, bw = 18, bh = 6,  isArch = false, isVertical = false });
        bridges.Add(new BridgeSpec { x0 = 60,  y0 = 171, bw = 18, bh = 6,  isArch = false, isVertical = false });

        foreach (var b in bridges)
        {
            if (!b.isVertical)
            {
                int midY = b.y0 + b.bh / 2;
                for (int dy = -2; dy <= 1; dy++)
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        int lx = b.x0 + dx, rx = b.x0 + b.bw - 1 + dx, ty = midY + dy;
                        if (InBounds(lx, ty) && embMapId[Idx(lx, ty)] == 0 && !h1Sculpt[lx, ty]) { elev[Idx(lx, ty)] = 1; surf[Idx(lx, ty)] = 4; gLight0Mask[Idx(lx, ty)] = false; gShadow0Mask[Idx(lx, ty)] = false; }
                        if (InBounds(rx, ty) && embMapId[Idx(rx, ty)] == 0 && !h1Sculpt[rx, ty]) { elev[Idx(rx, ty)] = 1; surf[Idx(rx, ty)] = 4; gLight0Mask[Idx(rx, ty)] = false; gShadow0Mask[Idx(rx, ty)] = false; }
                    }
                for (int ux = b.x0 - 1; ux <= b.x0 + b.bw; ux++)
                {
                    for (int dy = -1; dy <= 0; dy++) if (InBounds(ux, midY + dy)) bridgeWalk[Idx(ux, midY + dy)] = true;
                    if (ux >= b.x0 + 1 && ux <= b.x0 + b.bw - 2) { if (InBounds(ux, midY + 1)) bridgeRail[Idx(ux, midY + 1)] = true; if (InBounds(ux, midY - 2)) bridgeRail[Idx(ux, midY - 2)] = true; }
                }
            }
            else
            {
                int midX = b.x0 + b.bw / 2;
                for (int dx = -2; dx <= 1; dx++)
                    for (int dy = -2; dy <= 2; dy++)
                    {
                        int tx = midX + dx, by = b.y0 + dy, ty = b.y0 + b.bh - 1 + dy;
                        if (InBounds(tx, by) && embMapId[Idx(tx, by)] == 0 && !h1Sculpt[tx, by]) { elev[Idx(tx, by)] = 1; surf[Idx(tx, by)] = 4; gLight0Mask[Idx(tx, by)] = false; gShadow0Mask[Idx(tx, by)] = false; }
                        if (InBounds(tx, ty) && embMapId[Idx(tx, ty)] == 0 && !h1Sculpt[tx, ty]) { elev[Idx(tx, ty)] = 1; surf[Idx(tx, ty)] = 4; gLight0Mask[Idx(tx, ty)] = false; gShadow0Mask[Idx(tx, ty)] = false; }
                    }
                for (int uy = b.y0 - 1; uy <= b.y0 + b.bh; uy++)
                {
                    for (int dx = -1; dx <= 0; dx++) if (InBounds(midX + dx, uy)) bridgeWalk[Idx(midX + dx, uy)] = true;
                    if (uy >= b.y0 + 1 && uy <= b.y0 + b.bh - 2) { if (InBounds(midX - 2, uy)) bridgeRail[Idx(midX - 2, uy)] = true; if (InBounds(midX + 1, uy)) bridgeRail[Idx(midX + 1, uy)] = true; }
                }
            }
        }

        foreach (var st in tallStairs)
            for (int uy = st.yLip - 6; uy <= st.yLip + 2; uy++)
                for (int ux = st.sx; ux < st.sx + 3; ux++)
                    if (InBounds(ux, uy))
                    {
                        stairWalk[Idx(ux, uy)] = true;
                        if (uy >= st.yLip - 7 && uy <= st.yLip - 6)
                        {
                            // Organic rounded landing clearing below stairs
                            for (int dx = -1; dx <= 1; dx++)
                                if (InBounds(ux + dx, uy) && !h1Sculpt[ux + dx, uy] && !cliffWallZone[Idx(ux + dx, uy)])
                                { surf[Idx(ux + dx, uy)] = 4; gLight0Mask[Idx(ux + dx, uy)] = false; gShadow0Mask[Idx(ux + dx, uy)] = false; }
                        }
                    }
    }

    static void SetCliffSmart(int x, int y, byte sh, int c, int r)
    {
        if (!InBounds(x, y)) return;
        int i = Idx(x, y);
        uint cur = layers[L07_CLIFFS0][i];
        bool isFlatFill = cur != 0 && (UnpackSheet(cur) == SH_CLIFFS_GRASS || UnpackSheet(cur) == SH_CLIFFS)
                       && (UnpackCol(cur) == 2 || UnpackCol(cur) == 3) && (UnpackRow(cur) == 2 || UnpackRow(cur) == 3);
        if (cur == 0 || isFlatFill) SetTile(L07_CLIFFS0, x, y, sh, c, r);
        else SetTile(L08_CLIFF_HACK0, x, y, sh, c, r);
        if (r >= 13 || (c >= 18 && r >= 12 && r <= 18)) solidCliff[i] = true;
    }

    static void CompileAllSculptedTallCliffs()
    {
        for (int uy = 0; uy < MH; uy++)
            for (int ux = 0; ux < MW; ux++)
            {
                if (!h1Sculpt[ux, uy]) continue;
                byte sh = (surf[Idx(ux, uy)] == 4) ? SH_CLIFFS : SH_CLIFFS_GRASS;
                SetTile(L07_CLIFFS0, ux, uy, sh, 2 + (ux & 1), 2 + (uy & 1));
            }

        bool[,] usedS = new bool[MW, MH];
        for (int x0 = 0; x0 < MW; x0++)
            for (int y0 = 6; y0 < MH - 1; y0++)
            {
                if (!h1Sculpt[x0, y0] || h1Sculpt[x0, y0 - 1] || usedS[x0, y0]) continue;
                var xs = new List<int>(); var ys = new List<int>();
                int cx = x0, cy = y0;
                while (cx < MW)
                {
                    usedS[cx, cy] = true; xs.Add(cx); ys.Add(cy);
                    if (cx + 1 >= MW) break;
                    int ny = -1;
                    for (int dy = -3; dy <= 3; dy++)
                    {
                        int ty = cy + dy;
                        if (ty >= 6 && ty < MH - 1 && h1Sculpt[cx + 1, ty] && !h1Sculpt[cx + 1, ty - 1] && !usedS[cx + 1, ty])
                        { ny = ty; break; }
                    }
                    if (ny < 0) break;
                    cx++; cy = ny;
                }
                EmitTallSouthChain(xs, ys);
            }

        bool[,] usedN = new bool[MW, MH];
        for (int x0 = 0; x0 < MW; x0++)
            for (int y0 = 6; y0 < MH - 2; y0++)
            {
                if (!h1Sculpt[x0, y0] || h1Sculpt[x0, y0 + 1] || usedN[x0, y0]) continue;
                var xs = new List<int>(); var ys = new List<int>();
                int cx = x0, cy = y0;
                while (cx < MW)
                {
                    usedN[cx, cy] = true; xs.Add(cx); ys.Add(cy);
                    if (cx + 1 >= MW) break;
                    int ny = -1;
                    for (int dy = -2; dy <= 2; dy++)
                    {
                        int ty = cy + dy;
                        if (ty >= 6 && ty < MH - 2 && h1Sculpt[cx + 1, ty] && !h1Sculpt[cx + 1, ty + 1] && !usedN[cx + 1, ty])
                        { ny = ty; break; }
                    }
                    if (ny < 0) break;
                    cx++; cy = ny;
                }
                EmitTallNorthChain(xs, ys);
            }

        // Recessed 2-Flight Granite Stair Passes flanked by 3D CliffOutcroppings! (NO ugly 3x1 orange rectangle on top!)
        foreach (var st in tallStairs)
        {
            int sx = st.sx, yl = st.yLip;
            for (int dr = 0; dr <= 5; dr++)
            {
                if (InBounds(sx - 1, yl - dr)) { SetTile(L07_CLIFFS0, sx - 1, yl - dr, SH_CLIFFS_GRASS, 4, 17 + dr); layers[L08_CLIFF_HACK0][Idx(sx - 1, yl - dr)] = 0; solidCliff[Idx(sx - 1, yl - dr)] = true; }
                if (InBounds(sx + 3, yl - dr)) { SetTile(L07_CLIFFS0, sx + 3, yl - dr, SH_CLIFFS_GRASS, 1, 17 + dr); layers[L08_CLIFF_HACK0][Idx(sx + 3, yl - dr)] = 0; solidCliff[Idx(sx + 3, yl - dr)] = true; }
                for (int dc = 0; dc < 3; dc++)
                {
                    int sr = (dr == 2 || dr == 5) ? 8 : 7;
                    SetTile(L07_CLIFFS0, sx + dc, yl - dr, SH_CLIFFS, dc, sr);
                    layers[L08_CLIFF_HACK0][Idx(sx + dc, yl - dr)] = 0;
                    solidCliff[Idx(sx + dc, yl - dr)] = false;
                }
            }
            props.Add(new PropItem { relPath = @"04_Rocks_And_Cliffs\wildernessObjectsCliffOutcroppingsMediumSW1.png", ux = sx - 2.0f, uy = yl - 5.1f, sortLayer = "Objects", sortOrder = 0 });
            props.Add(new PropItem { relPath = @"04_Rocks_And_Cliffs\wildernessObjectsCliffOutcroppingsMediumSE1.png", ux = sx + 2.9f, uy = yl - 5.1f, sortLayer = "Objects", sortOrder = 0 });
        }
    }

    static void EmitTallSouthChain(List<int> xs, List<int> ys)
    {
        int n = xs.Count; if (n == 0) return;
        bool atWestBorder = (xs[0] == 0);
        bool atEastBorder = (xs[n - 1] == MW - 1);
        bool openWest = !atWestBorder && !h1Sculpt[xs[0] - 1, ys[0]] && embMapId[Idx(xs[0] - 1, ys[0])] == 0;
        bool openEast = !atEastBorder && !h1Sculpt[xs[n - 1] + 1, ys[n - 1]] && embMapId[Idx(xs[n - 1] + 1, ys[n - 1])] == 0;
        int maxAdv = openEast ? (n - 4) : (!atEastBorder ? (n - 3) : (n - 1));

        int i = 0;
        while (i < n)
        {
            int x = xs[i], yl = ys[i];
            if (x >= 222 && x <= 248 && yl >= 58 && yl <= 110) { i++; continue; }

            // Outer West Rounded 3D Rock Nose + Thick 2-Col West Side Flank!
            if (i == 0 && openWest && n >= 4 && ys[1] == yl && ys[2] == yl && ys[3] == yl)
            {
                for (int dc = 0; dc < 4; dc++)
                {
                    int c = 6 + dc, tx = x + dc;
                    SetCliffSmart(tx, yl + 2, SH_CLIFFS_GRASS, c, 15);
                    SetCliffSmart(tx, yl + 1, SH_CLIFFS_GRASS, c, 16);
                    SetCliffSmart(tx, yl,     SH_CLIFFS_GRASS, c, 17);
                    for (int r = 18; r <= 21; r++) SetCliffSmart(tx, yl - (r - 17), SH_CLIFFS_GRASS, c, r);
                    if (c >= 8) SetCliffSmart(tx, yl - 5, SH_CLIFFS_GRASS, c, 22);
                }
                int yTopW = yl; while (yTopW + 1 < MH && h1Sculpt[x, yTopW + 1] && (x == 0 || !h1Sculpt[x - 1, yTopW + 1])) yTopW++;
                for (int ty = yl + 3; ty <= Math.Min(MH - 1, yTopW - 2); ty++)
                {
                    int rr = 13 + ((ty - (yl + 3)) % 3);
                    SetCliffSmart(x, ty, SH_CLIFFS_GRASS, 0, rr); SetCliffSmart(x + 1, ty, SH_CLIFFS_GRASS, 1, rr);
                }
                i += 4; continue;
            }

            // Outer East Rounded 3D Rock Nose + Thick 2-Col East Side Flank!
            if (openEast && i == n - 4 && ys[i + 1] == yl && ys[i + 2] == yl && ys[i + 3] == yl)
            {
                for (int dc = 0; dc < 4; dc++)
                {
                    int c = 10 + dc, tx = x + dc;
                    SetCliffSmart(tx, yl + 2, SH_CLIFFS_GRASS, c, 15);
                    SetCliffSmart(tx, yl + 1, SH_CLIFFS_GRASS, c, 16);
                    SetCliffSmart(tx, yl,     SH_CLIFFS_GRASS, c, 17);
                    for (int r = 18; r <= 21; r++) SetCliffSmart(tx, yl - (r - 17), SH_CLIFFS_GRASS, c, r);
                    if (c <= 11) SetCliffSmart(tx, yl - 5, SH_CLIFFS_GRASS, c, 22);
                }
                int xE = x + 3, yTopE = yl; while (yTopE + 1 < MH && h1Sculpt[xE, yTopE + 1] && (xE + 1 >= MW || !h1Sculpt[xE + 1, yTopE + 1])) yTopE++;
                for (int ty = yl + 3; ty <= Math.Min(MH - 1, yTopE - 2); ty++)
                {
                    int rr = 13 + ((ty - (yl + 3)) % 3);
                    SetCliffSmart(xE - 1, ty, SH_CLIFFS_GRASS, 4, rr); SetCliffSmart(xE, ty, SH_CLIFFS_GRASS, 5, rr);
                }
                i += 4; continue;
            }

            // Inner Cove Join on East (into West-facing N->S wall -> Cols 22..25, Rows 12..18 + West wall!)
            if (!openEast && !atEastBorder && embMapId[Idx(xs[n - 1] + 1, ys[n - 1])] == 0 && i == n - 3 && ys[i + 1] == yl && ys[i + 2] == yl)
            {
                for (int dc = 0; dc < 4; dc++)
                    for (int dr = 0; dr <= 6; dr++)
                        SetCliffSmart(x + dc, yl - dr, SH_CLIFFS_GRASS, 22 + dc, 12 + dr);
                int xWall = x + 3;
                for (int ty = yl - 7; ty >= 6 && xWall < MW && h1Sculpt[xWall, ty] && !h1Sculpt[xWall - 1, ty]; ty--)
                {
                    if (!h1Sculpt[xWall, ty - 1] || !h1Sculpt[xWall, ty - 2]) break;
                    int rr = 13 + ((yl - ty) % 3);
                    SetCliffSmart(xWall - 1, ty, SH_CLIFFS_GRASS, 0, rr);
                    SetCliffSmart(xWall,     ty, SH_CLIFFS_GRASS, 1, rr);
                }
                if (Hash2(x, yl, 331) % 100 < 65)
                    props.Add(new PropItem { relPath = @"04_Rocks_And_Cliffs\wildernessObjectsCliffOutcroppingsLargeSW1.png", ux = x + 0.1f, uy = yl - 6.0f, sortLayer = "Objects", sortOrder = 0 });
                i += 3; continue;
            }

            // Inner Cove Join on West (from East-facing N->S wall -> Cols 18..21, Rows 12..18 + East wall!)
            if (!openWest && !atWestBorder && embMapId[Idx(xs[0] - 1, ys[0])] == 0 && i == 0 && n >= 3 && ys[1] == yl && ys[2] == yl)
            {
                for (int dc = -1; dc < 3; dc++)
                    for (int dr = 0; dr <= 6; dr++)
                        SetCliffSmart(x + dc, yl - dr, SH_CLIFFS_GRASS, 19 + dc, 12 + dr);
                int xWall = x - 1;
                for (int ty = yl - 7; ty >= 6 && xWall >= 0 && h1Sculpt[xWall, ty] && !h1Sculpt[xWall + 1, ty]; ty--)
                {
                    if (!h1Sculpt[xWall, ty - 1] || !h1Sculpt[xWall, ty - 2]) break;
                    int rr = 13 + ((yl - ty) % 3);
                    SetCliffSmart(xWall,     ty, SH_CLIFFS_GRASS, 4, rr);
                    SetCliffSmart(xWall + 1, ty, SH_CLIFFS_GRASS, 5, rr);
                }
                if (Hash2(x, yl, 337) % 100 < 65)
                    props.Add(new PropItem { relPath = @"04_Rocks_And_Cliffs\wildernessObjectsCliffOutcroppingsLargeSE1.png", ux = x - 1.2f, uy = yl - 6.0f, sortLayer = "Objects", sortOrder = 0 });
                i += 3; continue;
            }

            // Sweeping -3 Concave-to-Convex Lobe
            if (i + 6 <= maxAdv && ys[i + 1] == yl && ys[i + 2] == yl - 3 && ys[i + 3] == yl - 3 && ys[i + 4] == yl - 3 && ys[i + 5] == yl - 3)
            {
                for (int dc = 0; dc < 3; dc++)
                    for (int dr = 0; dr <= 6; dr++)
                        SetCliffSmart(x + dc, yl - dr, SH_CLIFFS_GRASS, 22 + dc, 12 + dr);
                int yl2 = yl - 3;
                for (int dc = 0; dc < 4; dc++)
                {
                    int c = 6 + dc, tx = x + 2 + dc;
                    if (dc >= 1) { SetCliffSmart(tx, yl2 + 2, SH_CLIFFS_GRASS, c, 15); SetCliffSmart(tx, yl2 + 1, SH_CLIFFS_GRASS, c, 16); }
                    SetCliffSmart(tx, yl2, SH_CLIFFS_GRASS, c, 17);
                    for (int r = 18; r <= 21; r++) SetCliffSmart(tx, yl2 - (r - 17), SH_CLIFFS_GRASS, c, r);
                    if (c >= 8) SetCliffSmart(tx, yl2 - 5, SH_CLIFFS_GRASS, c, 22);
                }
                if (Hash2(x, yl, 347) % 100 < 48)
                    props.Add(new PropItem { relPath = @"04_Rocks_And_Cliffs\wildernessObjectsCliffOutcroppingsLargeSW1.png", ux = x + 0.1f, uy = yl2 - 5.1f, sortLayer = "Objects", sortOrder = 0 });
                i += 6; continue;
            }

            // Sweeping +3 Convex-to-Concave Lobe
            if (i + 6 <= maxAdv && ys[i + 1] == yl && ys[i + 2] == yl && ys[i + 3] == yl && ys[i + 4] == yl + 3 && ys[i + 5] == yl + 3)
            {
                int ylHi = yl + 3;
                for (int dc = 1; dc < 4; dc++)
                    for (int dr = 0; dr <= 6; dr++)
                        SetCliffSmart(x + 2 + dc, ylHi - dr, SH_CLIFFS_GRASS, 18 + dc, 12 + dr);
                for (int dc = 0; dc < 4; dc++)
                {
                    int c = 10 + dc, tx = x + dc;
                    if (dc <= 2) { SetCliffSmart(tx, yl + 2, SH_CLIFFS_GRASS, c, 15); SetCliffSmart(tx, yl + 1, SH_CLIFFS_GRASS, c, 16); }
                    SetCliffSmart(tx, yl, SH_CLIFFS_GRASS, c, 17);
                    for (int r = 18; r <= 21; r++) SetCliffSmart(tx, yl - (r - 17), SH_CLIFFS_GRASS, c, r);
                    if (c <= 11) SetCliffSmart(tx, yl - 5, SH_CLIFFS_GRASS, c, 22);
                }
                if (Hash2(x, yl, 353) % 100 < 48)
                    props.Add(new PropItem { relPath = @"04_Rocks_And_Cliffs\wildernessObjectsCliffOutcroppingsLargeSE1.png", ux = x + 2.8f, uy = yl - 5.1f, sortLayer = "Objects", sortOrder = 0 });
                i += 6; continue;
            }

            int prevY = (i > 0) ? ys[i - 1] : yl;
            if (prevY == yl + 1 && i + 2 <= maxAdv && ys[i + 1] == yl)
            {
                for (int dc = 0; dc < 2; dc++)
                    for (int r = 16; r <= 22; r++) SetCliffSmart(x + dc, yl - (r - 17), SH_CLIFFS_GRASS, 8 + dc, r);
                i += 2; continue;
            }
            if (i + 2 <= maxAdv && i + 2 < n && ys[i + 1] == yl && ys[i + 2] == yl + 1)
            {
                for (int dc = 0; dc < 2; dc++)
                    for (int r = 16; r <= 22; r++) SetCliffSmart(x + dc, yl - (r - 17), SH_CLIFFS_GRASS, 10 + dc, r);
                i += 2; continue;
            }

            int sc = 2 + (x & 1);
            for (int r = 16; r <= 22; r++) SetCliffSmart(x, yl - (r - 17), SH_CLIFFS_GRASS, sc, r);
            // Break up straight runs with 3D CliffOutcroppings at foot/face (away from stairs)!
            bool nearStair = false;
            foreach (var st in tallStairs) if (Math.Abs(x - (st.sx + 1)) <= 4 && Math.Abs(yl - st.yLip) <= 3) nearStair = true;
            if (!nearStair && Hash2(x, yl, 359) % 100 < 18)
            {
                string[] midOuts = {
                    @"04_Rocks_And_Cliffs\wildernessObjectsCliffOutcroppingsLargeGroundS1.png",
                    @"04_Rocks_And_Cliffs\wildernessObjectsCliffOutcroppingsLargeS1.png",
                    @"04_Rocks_And_Cliffs\wildernessObjectsCliffOutcroppingsMediumS1.png",
                    @"04_Rocks_And_Cliffs\wildernessObjectsCliffOutcroppingsMediumS2.png"
                };
                props.Add(new PropItem { relPath = midOuts[Hash2(x, yl, 367) % midOuts.Length], ux = x - 0.5f, uy = yl - 5.2f, sortLayer = "Objects", sortOrder = 0 });
            }
            i++;
        }
    }

    static void EmitTallNorthChain(List<int> xs, List<int> ys)
    {
        int n = xs.Count; if (n == 0) return;
        bool atWestBorder = (xs[0] == 0);
        bool atEastBorder = (xs[n - 1] == MW - 1);
        bool openWest = !atWestBorder && !h1Sculpt[xs[0] - 1, ys[0]] && embMapId[Idx(xs[0] - 1, ys[0])] == 0;
        bool openEast = !atEastBorder && !h1Sculpt[xs[n - 1] + 1, ys[n - 1]] && embMapId[Idx(xs[n - 1] + 1, ys[n - 1])] == 0;
        int maxAdv = openEast ? (n - 4) : (!atEastBorder ? (n - 3) : (n - 1));

        int i = 0;
        while (i < n)
        {
            int x = xs[i], yt = ys[i];
            solidCliff[Idx(x, yt)] = true;
            if (InBounds(x, yt + 1)) solidCliff[Idx(x, yt + 1)] = true;

            if (i == 0 && openWest && n >= 4 && ys[1] == yt && ys[2] == yt && ys[3] == yt)
            {
                for (int dc = 0; dc < 4; dc++)
                    for (int r = 0; r <= 2; r++) SetTile(L09_NORTH_CLIFFS0, x + dc, yt + 1 - r, SH_CLIFFS_GRASS, 6 + dc, r);
                i += 4; continue;
            }
            if (openEast && i == n - 4 && ys[i + 1] == yt && ys[i + 2] == yt && ys[i + 3] == yt)
            {
                for (int dc = 0; dc < 4; dc++)
                    for (int r = 0; r <= 2; r++) SetTile(L09_NORTH_CLIFFS0, x + dc, yt + 1 - r, SH_CLIFFS_GRASS, 11 + dc, r);
                i += 4; continue;
            }
            if (!openEast && !atEastBorder && embMapId[Idx(xs[n - 1] + 1, ys[n - 1])] == 0 && i == n - 3 && ys[i + 1] == yt && ys[i + 2] == yt)
            {
                for (int dc = 0; dc < 3; dc++)
                {
                    SetTile(L09_NORTH_CLIFFS0, x + dc, yt + 1, SH_CLIFFS_GRASS, 18 + dc, 3);
                    SetTile(L09_NORTH_CLIFFS0, x + dc, yt,     SH_CLIFFS_GRASS, 18 + dc, 4);
                }
                int xWall = x + 3;
                for (int ty = yt + 2; ty < MH - 1 && xWall < MW && h1Sculpt[xWall, ty] && !h1Sculpt[xWall - 1, ty]; ty++)
                {
                    if (layers[L07_CLIFFS0][Idx(xWall - 1, ty)] != 0) break;
                    int rr = 13 + ((ty - yt) % 3);
                    SetCliffSmart(xWall - 1, ty, SH_CLIFFS_GRASS, 0, rr);
                    SetCliffSmart(xWall,     ty, SH_CLIFFS_GRASS, 1, rr);
                }
                i += 3; continue;
            }
            if (!openWest && !atWestBorder && embMapId[Idx(xs[0] - 1, ys[0])] == 0 && i == 0 && n >= 3 && ys[1] == yt && ys[2] == yt)
            {
                for (int dc = 0; dc < 3; dc++)
                {
                    SetTile(L09_NORTH_CLIFFS0, x + dc, yt + 1, SH_CLIFFS_GRASS, 15 + dc, 3);
                    SetTile(L09_NORTH_CLIFFS0, x + dc, yt,     SH_CLIFFS_GRASS, 15 + dc, 4);
                }
                int xWall = x - 1;
                for (int ty = yt + 2; ty < MH - 1 && xWall >= 0 && h1Sculpt[xWall, ty] && !h1Sculpt[xWall + 1, ty]; ty++)
                {
                    if (layers[L07_CLIFFS0][Idx(xWall + 1, ty)] != 0) break;
                    int rr = 13 + ((ty - yt) % 3);
                    SetCliffSmart(xWall,     ty, SH_CLIFFS_GRASS, 4, rr);
                    SetCliffSmart(xWall + 1, ty, SH_CLIFFS_GRASS, 5, rr);
                }
                i += 3; continue;
            }
            if (i + 2 <= maxAdv && i + 2 < n && ys[i + 1] == yt && ys[i + 2] == yt + 1)
            {
                for (int dc = 0; dc < 2; dc++)
                    for (int r = 0; r <= 2; r++) SetTile(L09_NORTH_CLIFFS0, x + dc, yt + 2 - r, SH_CLIFFS_GRASS, 8 + dc, r);
                i += 2; continue;
            }
            int prevYT = (i > 0) ? ys[i - 1] : yt;
            if (prevYT == yt + 1 && i + 2 <= maxAdv && ys[i + 1] == yt)
            {
                for (int dc = 0; dc < 2; dc++)
                    for (int r = 0; r <= 2; r++) SetTile(L09_NORTH_CLIFFS0, x + dc, yt + 2 - r, SH_CLIFFS_GRASS, 11 + dc, r);
                i += 2; continue;
            }
            int nc = 2 + (x & 1);
            SetTile(L09_NORTH_CLIFFS0, x, yt + 1, SH_CLIFFS_GRASS, nc, 0);
            SetTile(L09_NORTH_CLIFFS0, x, yt,     SH_CLIFFS_GRASS, nc, 1);
            i++;
        }
    }

    // 100% AUTHENTIC FORGE OF THE FAE FLUSH-BEVEL GRASS COMPILER (Cols 6..9, 4..7 + Cols 10..11, 7..8!)
    static void CompileBeveledGrassLayer(bool[] mask, int colOff, int targetLayer, int stackLayer, bool emitClumps, bool onlySeam)
    {
        bool[] clean = (bool[])mask.Clone();
        for (int pass = 0; pass < 3; pass++)
        {
            bool changed = false;
            for (int y = 1; y < MH - 1; y++)
                for (int x = 1; x < MW - 1; x++)
                {
                    int i = Idx(x, y);
                    if (embMapId[i] != 0 && embDistEdge[i] > 4) continue;
                    bool cn = clean[Idx(x, y + 1)], cs = clean[Idx(x, y - 1)], cw = clean[Idx(x - 1, y)], ce = clean[Idx(x + 1, y)];
                    if (clean[i])
                    {
                        if ((!cn && !cs) || (!cw && !ce)) { clean[i] = false; changed = true; }
                    }
                    else
                    {
                        if ((cn && cs) || (cw && ce)) { clean[i] = true; changed = true; }
                    }
                }
            if (!changed) break;
        }
        Func<int, int, bool> G = (x, y) => clean[Idx(Clamp(x, 0, MW - 1), Clamp(y, 0, MH - 1))];

        for (int uy = 0; uy < MH; uy++)
            for (int ux = 0; ux < MW; ux++)
            {
                int i = Idx(ux, uy);
                if (onlySeam && embMapId[i] != 0 && embDistEdge[i] > 4) continue;
                if (onlySeam && embMapId[i] == 0)
                {
                    bool nearEmb = false;
                    for (int dy = -2; dy <= 2 && !nearEmb; dy++)
                        for (int dx = -2; dx <= 2; dx++)
                            if (InBounds(ux + dx, uy + dy) && embMapId[Idx(ux + dx, uy + dy)] != 0) nearEmb = true;
                    if (!nearEmb) continue;
                }
                if (embMapId[i] != 0 && (embHasCliff[i] || embHasWaterfall[i] || embHasWater[i])) continue;

                bool self = G(ux, uy);
                bool n = G(ux, uy + 1), s = G(ux, uy - 1), w = G(ux - 1, uy), e = G(ux + 1, uy);

                if (self)
                {
                    int c, r;
                    if (!n && !w && s && e)      { c = colOff + 9; r = 7; }
                    else if (!n && !e && s && w) { c = colOff + 6; r = 7; }
                    else if (!s && !w && n && e) { c = colOff + 9; r = 4; }
                    else if (!s && !e && n && w) { c = colOff + 6; r = 4; }
                    else if (!n && s && w && e)  { c = colOff + 7 + (ux & 1); r = 7; }
                    else if (n && !s && w && e)  { c = colOff + 7 + (ux & 1); r = 4; }
                    else if (n && s && !w && e)  { c = colOff + 9; r = 5 + (uy & 1); }
                    else if (n && s && w && !e)  { c = colOff + 6; r = 5 + (uy & 1); }
                    else
                    {
                        int h = Hash2(ux, uy, 911) % 100;
                        if (colOff == 16 && h < 14) { c = 27 + (h % 3); r = 0; }
                        else { c = colOff + 1 + (Hash2(ux, uy, 19) & 1); r = 1 + (Hash2(ux, uy, 31) & 1); }
                    }
                    SetTile(targetLayer, ux, uy, SH_GRASS, c, r);
                }
                else
                {
                    bool canCap = (elev[i] > 0) && (targetLayer < L11_GRASS_LIGHT1 || h1Sculpt[ux, uy] || embElev[i] == 2);
                    if (canCap)
                    {
                        if (s && e && !n && !w)      SetTile(targetLayer, ux, uy, SH_GRASS, colOff + 10, 7);
                        else if (s && w && !n && !e) SetTile(targetLayer, ux, uy, SH_GRASS, colOff + 11, 7);
                        else if (n && e && !s && !w) SetTile(targetLayer, ux, uy, SH_GRASS, colOff + 10, 8);
                        else if (n && w && !s && !e) SetTile(targetLayer, ux, uy, SH_GRASS, colOff + 11, 8);
                        else if (emitClumps && colOff == 0 && stackLayer >= 0 && embMapId[i] == 0 && !cliffWallZone[i] && (n || s || w || e) && (Hash2(ux, uy, 733) % 100 < 12))
                            SetTile(stackLayer, ux, uy, SH_GRASS, 13 + (Hash2(ux, uy, 739) % 3), 2);
                    }
                }
            }
    }

    static void StampMiniWaterIslet(int cx, int cy, bool large)
    {
        int sz = large ? 6 : 4, xOff = large ? 3 : 2, yOff = large ? 2 : 1;
        for (int r = 0; r < sz; r++)
            for (int c = 0; c < sz; c++)
            {
                int ux = cx - xOff + c, uy = cy + yOff - r;
                if (!InBounds(ux, uy) || embMapId[Idx(ux, uy)] != 0) continue;
                SetTile(L02_WATER0, ux, uy, SH_WATER, (large ? 15 : 17) + c, (large ? 0 : 5) + r);
                if (c >= 1 && c <= sz - 2 && r >= 1 && r <= sz - 2) solidCliff[Idx(ux, uy)] = true;
            }
    }

    static void CompileUnified448World()
    {
        for (int l = 0; l < LAYER_COUNT; l++) layers[l] = new uint[MW * MH];

        for (int uy = 0; uy < MH; uy++)
            for (int ux = 0; ux < MW; ux++)
                if (elev[Idx(ux, uy)] >= 1 || embMapId[Idx(ux, uy)] != 0)
                    SetTile(L01_GROUND0, ux, uy, SH_CLIFFS, 2 + (Hash2(ux, uy, 41) & 1), 2 + (Hash2(ux, uy, 43) & 1));

        for (int uy = 0; uy < MH; uy++)
            for (int ux = 0; ux < MW; ux++)
                if (elev[Idx(ux, uy)] == 0)
                {
                    int wc = (Hash2(ux, uy, 13) % 3 == 0) ? 10 : (2 + (Hash2(ux, uy, 17) & 1));
                    int wr = (wc == 10) ? 3 : (2 + (Hash2(ux, uy, 29) & 1));
                    SetTile(L00_UNDER_BRIDGE, ux, uy, SH_WATER, wc, wr);
                    SetTile(L02_WATER0, ux, uy, SH_WATER, wc, wr);
                }
        for (int uy = MH - 2; uy >= 1; uy--)
            for (int ux = 1; ux < MW - 1; ux++)
            {
                if (elev[Idx(ux, uy)] != 0) continue;
                Func<int, int, bool> L = (x, y) => GetE(x, y) >= 1;
                bool lN = L(ux, uy + 1), lS = L(ux, uy - 1), lW = L(ux - 1, uy), lE = L(ux + 1, uy);
                bool lNW = L(ux - 1, uy + 1), lNE = L(ux + 1, uy + 1), lSW = L(ux - 1, uy - 1), lSE = L(ux + 1, uy - 1);
                int bc = -1, br = -1;
                if (lN && lW && !lS && !lE)      { bc = 8;  br = 1; }
                else if (lN && lE && !lS && !lW) { bc = 12; br = 1; }
                else if (lS && lW && !lN && !lE) { bc = 8;  br = 4; }
                else if (lS && lE && !lN && !lW) { bc = 12; br = 4; }
                else if (lN && !lS && !lW && !lE) { bc = 2 + (ux & 1); br = 1; }
                else if (lS && !lN && !lW && !lE) { bc = 2 + (ux & 1); br = 4; }
                else if (lW && !lE && !lN && !lS) { bc = 1; br = 2 + (uy & 1); }
                else if (lE && !lW && !lN && !lS) { bc = 4; br = 2 + (uy & 1); }
                else if (!lN && !lS && !lW && !lE)
                {
                    if (lNW) bc = 20; else if (lNE) bc = 15; else if (lSW) bc = 20; else if (lSE) bc = 15;
                    if (lNW || lNE) br = 4; else if (lSW || lSE) br = 0;
                }
                if (bc >= 0)
                {
                    SetTile(L02_WATER0, ux, uy, SH_WATER, bc, br);
                    if (lN && InBounds(ux, uy + 1) && elev[Idx(ux, uy + 1)] >= 1) SetTile(L02_WATER0, ux, uy + 1, SH_WATER, lW ? 1 : (lE ? 4 : (2 + (ux & 1))), 0);
                    if (lS && InBounds(ux, uy - 1) && elev[Idx(ux, uy - 1)] >= 1) SetTile(L02_WATER0, ux, uy - 1, SH_WATER, lW ? 1 : (lE ? 4 : (2 + (ux & 1))), 5);
                    if (lW && !lN && !lS && InBounds(ux - 1, uy) && elev[Idx(ux - 1, uy)] >= 1) SetTile(L02_WATER0, ux - 1, uy, SH_WATER, 0, 2 + (uy & 1));
                    if (lE && !lN && !lS && InBounds(ux + 1, uy) && elev[Idx(ux + 1, uy)] >= 1) SetTile(L02_WATER0, ux + 1, uy, SH_WATER, 5, 2 + (uy & 1));
                }
            }

        StampMiniWaterIslet(106, 134, false);
        StampMiniWaterIslet(78, 84, false);
        StampMiniWaterIslet(344, 154, false);
        StampMiniWaterIslet(372, 198, true);

        CompileBeveledGrassLayer(gLight0Mask,  0,  L03_GRASS_LIGHT0,  L05_GROUND_STACK0, true, false);
        CompileBeveledGrassLayer(gShadow0Mask, 16, L04_GRASS_SHADOW0, L05_GROUND_STACK0, true, false);
        CompileBeveledGrassLayer(gLight1Mask,  0,  L11_GRASS_LIGHT1,  L13_GROUND_STACK1, true, false);
        CompileBeveledGrassLayer(gShadow1Mask, 16, L12_GRASS_SHADOW1, L13_GROUND_STACK1, true, false);

        for (int uy = 1; uy < MH - 1; uy++)
            for (int ux = 1; ux < MW - 1; ux++)
            {
                int i = Idx(ux, uy);
                if (embMapId[i] != 0 || elev[i] == 0 || surf[i] == 9 || stairWalk[i] || cliffWallZone[i]) continue;
                int stackL = (elev[i] == 1) ? L05_GROUND_STACK0 : L13_GROUND_STACK1;
                int flwL   = (elev[i] == 1) ? L06_FLOWERS0      : L13_GROUND_STACK1;
                int mh = Hash2(ux, uy, 557) % 100;
                if (surf[i] == 4) { if (mh < 6 && GetTile(stackL, ux, uy) == 0) SetTile(stackL, ux, uy, SH_TUFTS, 4 + (Hash2(ux, uy, 601) % 4), 1); }
                else if (surf[i] == 5 && mh < 30) SetTile(flwL, ux, uy, SH_FLOWERS, Hash2(ux, uy, 569) % 8, (Hash2(ux, uy, 563) % 3 == 0) ? 9 : 4);
                else if (mh < 12 && GetTile(stackL, ux, uy) == 0)
                {
                    bool dark = (elev[i] == 1 ? gShadow0Mask[i] : gShadow1Mask[i]);
                    SetTile(stackL, ux, uy, SH_TUFTS, (dark ? 4 : 0) + (Hash2(ux, uy, 571) % 4), 0);
                }
            }

        CompileAllSculptedTallCliffs();

        // Stamp the 3 Original Core Maps
        foreach (var em in extractedMaps)
        {
            for (int ly = 0; ly < em.srcH; ly++)
                for (int lx = 0; lx < em.srcW; lx++)
                {
                    if (!em.hasArt[lx, ly]) continue;
                    int ux = em.ox + lx, uy = em.oy + ly;
                    if (!InBounds(ux, uy)) continue;
                    int i = Idx(ux, uy);
                    for (int l = L01_GROUND0; l < LAYER_COUNT; l++)
                    {
                        uint v = em.tileBuf[l][lx, ly];
                        if (v != 0)
                        {
                            layers[l][i] = v;
                            if (l == L02_WATER0) layers[L00_UNDER_BRIDGE][i] = v;
                        }
                    }
                }
            props.AddRange(em.localProps);
        }

        // =====================================================================
        // SEAM HEALING PASS: 100% ZERO RECTANGULAR BORDERS AROUND CORE MAPS!
        // =====================================================================
        bool[] healH1 = new bool[MW * MH];
        for (int uy = 66; uy <= 194; uy++)
            for (int ux = 216; ux <= 264; ux++)
            {
                int i = Idx(ux, uy);
                bool inShadySeam = (uy >= 78 && uy <= 117) && ((ux >= 238 && ux <= 254) || (ux >= 217 && ux <= 224));
                bool inLakeEastSeam = (uy >= 155 && uy <= 191 && ux >= 250 && ux <= 262);
                if (!inShadySeam && !inLakeEastSeam) continue;
                if (embHasCliff[i] || embHasWater[i] || layers[L14_BRIDGE1][i] != 0) continue;
                bool nearCanyonCliff = false;
                for (int dy = -2; dy <= 2 && !nearCanyonCliff; dy++)
                    for (int dx = -2; dx <= 2; dx++)
                        if (InBounds(ux + dx, uy + dy) && embMapId[Idx(ux + dx, uy + dy)] == 3 && embHasCliff[Idx(ux + dx, uy + dy)]) nearCanyonCliff = true;
                if (nearCanyonCliff && ux <= 246) continue;
                if (surf[i] == 4) continue;

                if (layers[L07_CLIFFS0][i] == 0 || UnpackSheet(layers[L07_CLIFFS0][i]) == SH_CLIFFS)
                    SetTile(L07_CLIFFS0, ux, uy, SH_CLIFFS_GRASS, 2 + (ux & 1), 2 + (uy & 1));
                gLight1Mask[i] = true;
                if (Fbm(ux, uy, 404) >= 0.49) gShadow1Mask[i] = true;
                healH1[i] = true;
            }

        // Seal Undulating North Rim of ShadyGlen (ux=218..252) cleanly above Lakeside's H0 South Lake!
        var sgNX = new List<int>(); var sgNY = new List<int>();
        for (int ux = 218; ux <= 252; ux++)
        {
            int yt = 114 + ((ux >= 224 && ux <= 233) ? 2 : 0) - ((ux >= 238 && ux <= 245) ? 1 : 0);
            sgNX.Add(ux); sgNY.Add(yt);
            layers[L02_WATER0][Idx(ux, yt)] = 0;
            layers[L10_WATER1][Idx(ux, yt)] = 0;
        }
        EmitTallNorthChain(sgNX, sgNY);

        // Dissolve water-bank seams across WestEntrance<->Lakeside, Lakeside West/East Coves & ShadyGlen South Stream!
        Action<int, int, int, int> CleanStraitBand = (sx0, sx1, sy0, sy1) =>
        {
            for (int pass = 0; pass < 2; pass++)
                for (int uy = sy0; uy <= sy1; uy++)
                    for (int ux = sx0; ux <= sx1; ux++)
                    {
                        int i = Idx(ux, uy);
                        if (embHasWaterfall[i] || embHasCliff[i] || layers[L07_CLIFFS0][i] != 0 || layers[L09_NORTH_CLIFFS0][i] != 0) continue;
                        uint wv = layers[L02_WATER0][i];
                        if (wv == 0 || UnpackSheet(wv) != SH_WATER) continue;
                        int wc0 = UnpackCol(wv), wr0 = UnpackRow(wv);
                        if ((wc0 == 2 || wc0 == 3 || wc0 == 10) && (wr0 == 2 || wr0 == 3)) continue;
                        bool wN = layers[L02_WATER0][Idx(ux, uy + 1)] != 0 && layers[L03_GRASS_LIGHT0][Idx(ux, uy + 1)] == 0;
                        bool wS = layers[L02_WATER0][Idx(ux, uy - 1)] != 0 && layers[L03_GRASS_LIGHT0][Idx(ux, uy - 1)] == 0;
                        bool wW = layers[L02_WATER0][Idx(ux - 1, uy)] != 0 && layers[L03_GRASS_LIGHT0][Idx(ux - 1, uy)] == 0;
                        bool wE = layers[L02_WATER0][Idx(ux + 1, uy)] != 0 && layers[L03_GRASS_LIGHT0][Idx(ux + 1, uy)] == 0;
                        if (((wN && wS) || (wW && wE)) && layers[L03_GRASS_LIGHT0][i] == 0 && layers[L11_GRASS_LIGHT1][i] == 0)
                        {
                            int wc = (Hash2(ux, uy, 13) % 3 == 0) ? 10 : (2 + (Hash2(ux, uy, 17) & 1));
                            int wr = (wc == 10) ? 3 : (2 + (Hash2(ux, uy, 29) & 1));
                            SetTile(L00_UNDER_BRIDGE, ux, uy, SH_WATER, wc, wr);
                            SetTile(L02_WATER0, ux, uy, SH_WATER, wc, wr);
                        }
                    }
        };
        CleanStraitBand(192, 258, 195, 211);
        CleanStraitBand(224, 244, 51,  60);
        CleanStraitBand(198, 214, 236, 252);
        CleanStraitBand(174, 194, 146, 176);
        CleanStraitBand(250, 266, 134, 152);

        // Blend 4-tile Flush-Bevel Grass & Shadow perimeter across ALL embedded borders!
        for (int uy = 48; uy <= 254; uy++)
            for (int ux = 168; ux <= 268; ux++)
            {
                int i = Idx(ux, uy);
                if (embMapId[i] != 0 && embDistEdge[i] <= 4 && !embHasWater[i] && !embHasCliff[i] && !embHasWaterfall[i] && embElev[i] == 1)
                {
                    bool outerGrass = false, outerShadow = false;
                    for (int dy = -3; dy <= 3; dy++)
                        for (int dx = -3; dx <= 3; dx++)
                            if (InBounds(ux + dx, uy + dy) && embMapId[Idx(ux + dx, uy + dy)] == 0)
                            {
                                if (gLight0Mask[Idx(ux + dx, uy + dy)]) outerGrass = true;
                                if (gShadow0Mask[Idx(ux + dx, uy + dy)]) outerShadow = true;
                            }
                    if (outerGrass && layers[L02_WATER0][i] == 0 && surf[i] != 4)
                    {
                        gLight0Mask[i] = true;
                        gShadow0Mask[i] = outerShadow && (Fbm(ux, uy, 404) >= 0.50);
                        layers[L04_GRASS_SHADOW0][i] = 0;
                    }
                }
            }
        CompileBeveledGrassLayer(gLight0Mask,  0,  L03_GRASS_LIGHT0,  -1, false, true);
        CompileBeveledGrassLayer(gShadow0Mask, 16, L04_GRASS_SHADOW0, -1, false, true);
        CompileBeveledGrassLayer(gLight1Mask,  0,  L11_GRASS_LIGHT1,  -1, false, true);
        CompileBeveledGrassLayer(gShadow1Mask, 16, L12_GRASS_SHADOW1, -1, false, true);
        // Also re-autotile healH1 interior seamlessly with Beveled Grass!
        for (int uy = 66; uy <= 194; uy++)
            for (int ux = 216; ux <= 264; ux++)
            {
                int i = Idx(ux, uy);
                if (!healH1[i]) continue;
                SetTile(L11_GRASS_LIGHT1, ux, uy, SH_GRASS, 1 + (ux & 1), 1 + (uy & 1));
                if (gShadow1Mask[i])
                {
                    bool n = InBounds(ux, uy + 1) && gShadow1Mask[Idx(ux, uy + 1)];
                    bool s = InBounds(ux, uy - 1) && gShadow1Mask[Idx(ux, uy - 1)];
                    bool w = InBounds(ux - 1, uy) && gShadow1Mask[Idx(ux - 1, uy)];
                    bool e = InBounds(ux + 1, uy) && gShadow1Mask[Idx(ux + 1, uy)];
                    int c = 17 + (ux & 1), r = 1 + (uy & 1);
                    if (!n && !w && s && e)      { c = 25; r = 7; }
                    else if (!n && !e && s && w) { c = 22; r = 7; }
                    else if (!s && !w && n && e) { c = 25; r = 4; }
                    else if (!s && !e && n && w) { c = 22; r = 4; }
                    else if (!n && s && w && e)  { c = 23 + (ux & 1); r = 7; }
                    else if (n && !s && w && e)  { c = 23 + (ux & 1); r = 4; }
                    else if (n && s && !w && e)  { c = 25; r = 5 + (uy & 1); }
                    else if (n && s && w && !e)  { c = 22; r = 5 + (uy & 1); }
                    SetTile(L12_GRASS_SHADOW1, ux, uy, SH_GRASS, c, r);
                }
            }
    }

    // =========================================================================
    // PART 4: BRIDGES, REAL PAIRED BOULDERS, LIVING FLORA & COLLISION AUDIT!
    // =========================================================================
    static void PlaceExpandedPropsAndCollision()
    {
        foreach (var b in bridges)
        {
            if (b.isArch && !b.isVertical)
            {
                float yBase = (b.y0 + b.bh / 2) - 2f; int midCount = Math.Max(0, b.bw - 4);
                props.Add(new PropItem { relPath = @"03_Bridges\MODULAR_ArchBridge_01A_Hor_W_Base.png", ux = b.x0, uy = yBase, sortLayer = "Bridges", sortOrder = 0 });
                props.Add(new PropItem { relPath = @"03_Bridges\MODULAR_ArchBridge_01A_Hor_W_Above.png", ux = b.x0, uy = yBase, sortLayer = "Overhead", sortOrder = 0 });
                for (int i = 0; i < midCount; i++)
                {
                    bool pil = (midCount >= 4 && i == midCount / 2);
                    props.Add(new PropItem { relPath = pil ? @"03_Bridges\MODULAR_ArchBridge_01A_Hor_MidPillar_Base.png" : @"03_Bridges\MODULAR_ArchBridge_01A_Hor_Mid_Base.png", ux = b.x0 + 2 + i, uy = yBase, sortLayer = "Bridges", sortOrder = 0 });
                    props.Add(new PropItem { relPath = @"03_Bridges\MODULAR_ArchBridge_01A_Hor_Mid_Above.png", ux = b.x0 + 2 + i, uy = yBase, sortLayer = "Overhead", sortOrder = 0 });
                }
                props.Add(new PropItem { relPath = @"03_Bridges\MODULAR_ArchBridge_01A_Hor_E_Base.png", ux = b.x0 + 2 + midCount, uy = yBase, sortLayer = "Bridges", sortOrder = 0 });
                props.Add(new PropItem { relPath = @"03_Bridges\MODULAR_ArchBridge_01A_Hor_E_Above.png", ux = b.x0 + 2 + midCount, uy = yBase, sortLayer = "Overhead", sortOrder = 0 });
            }
            else if (!b.isVertical)
            {
                float yMid = (b.y0 + b.bh / 2) - 2f, yEnd = yMid - 1f; int midCount = Math.Max(0, b.bw - 4);
                props.Add(new PropItem { relPath = @"03_Bridges\wildernessObjectsBridgePlankHorW.png", ux = b.x0, uy = yEnd, sortLayer = "Bridges", sortOrder = 0 });
                props.Add(new PropItem { relPath = @"03_Bridges\wildernessObjectsBridgePlankRailingHorW.png", ux = b.x0, uy = yMid, sortLayer = "Overhead", sortOrder = 0 });
                for (int i = 0; i < midCount; i++)
                {
                    int v = i % 6;
                    props.Add(new PropItem { relPath = @"03_Bridges\wildernessObjectsBridgePlankHor0" + v + ".png", ux = b.x0 + 2 + i, uy = yMid, sortLayer = "Bridges", sortOrder = 0 });
                    props.Add(new PropItem { relPath = @"03_Bridges\wildernessObjectsBridgePlankRailingHor0" + v + ".png", ux = b.x0 + 2 + i, uy = yMid, sortLayer = "Overhead", sortOrder = 0 });
                }
                props.Add(new PropItem { relPath = @"03_Bridges\wildernessObjectsBridgePlankHorE.png", ux = b.x0 + 2 + midCount, uy = yEnd, sortLayer = "Bridges", sortOrder = 0 });
                props.Add(new PropItem { relPath = @"03_Bridges\wildernessObjectsBridgePlankRailingHorE.png", ux = b.x0 + 2 + midCount, uy = yMid, sortLayer = "Overhead", sortOrder = 0 });
            }
            else
            {
                float xLeft = (b.x0 + b.bw / 2) - 2f; int midCount = Math.Max(0, b.bh - 4);
                props.Add(new PropItem { relPath = @"03_Bridges\wildernessBridgePlankVertBottom.png", ux = xLeft, uy = b.y0, sortLayer = "Bridges", sortOrder = 0 });
                for (int i = 0; i < midCount; i++) props.Add(new PropItem { relPath = @"03_Bridges\wildernessBridgePlankVert0" + (i % 6) + ".png", ux = xLeft, uy = b.y0 + 2 + i, sortLayer = "Bridges", sortOrder = 0 });
                props.Add(new PropItem { relPath = @"03_Bridges\wildernessBridgePlankVertTop.png", ux = xLeft, uy = b.y0 + 2 + midCount, sortLayer = "Bridges", sortOrder = 0 });
            }
        }

        props.Add(new PropItem { relPath = @"06_SetPieces_Campsite_CaveEntrance\wildernessSignPost.png", ux = 141, uy = 167, sortLayer = "Objects", sortOrder = 0 });
        props.Add(new PropItem { relPath = @"06_SetPieces_Campsite_CaveEntrance\wildernessObjectsCratesBarrelsSetPieceA.png", ux = 120, uy = 168, sortLayer = "Objects", sortOrder = 0 });
        props.Add(new PropItem { relPath = @"06_SetPieces_Campsite_CaveEntrance\wildernessObjectsBarrelLarge.png", ux = 123, uy = 169, sortLayer = "Objects", sortOrder = 0 });
        props.Add(new PropItem { relPath = @"06_SetPieces_Campsite_CaveEntrance\wildernessObjectsCrateSmallA.png", ux = 139, uy = 168, sortLayer = "Objects", sortOrder = 0 });
        props.Add(new PropItem { relPath = @"06_SetPieces_Campsite_CaveEntrance\wildernessSignPost.png", ux = 198, uy = 64, sortLayer = "Objects", sortOrder = 0 });
        props.Add(new PropItem { relPath = @"06_SetPieces_Campsite_CaveEntrance\wildernessSignPost.png", ux = 259, uy = 56, sortLayer = "Objects", sortOrder = 0 });
        props.Add(new PropItem { relPath = @"06_SetPieces_Campsite_CaveEntrance\wildernessSignPost.png", ux = 294, uy = 154, sortLayer = "Objects", sortOrder = 0 });
        props.Add(new PropItem { relPath = @"06_SetPieces_Campsite_CaveEntrance\wildernessObjectsCratesBarrelsSetPieceA.png", ux = 284, uy = 154, sortLayer = "Objects", sortOrder = 0 });
        props.Add(new PropItem { relPath = @"06_SetPieces_Campsite_CaveEntrance\wildernessSignPost.png", ux = 84, uy = 175, sortLayer = "Objects", sortOrder = 0 });
        props.Add(new PropItem { relPath = @"06_SetPieces_Campsite_CaveEntrance\wildernessSignPost.png", ux = 246, uy = 38, sortLayer = "Objects", sortOrder = 0 });

        string[] waterRocks = { "03", "04", "05", "11" };
        for (int uy = 6; uy < MH - 6; uy += 5)
            for (int ux = 6; ux < MW - 6; ux += 5)
            {
                int jx = ux + (Hash2(ux, uy, 1201) % 4) - 2, jy = uy + (Hash2(ux, uy, 1207) % 4) - 2;
                if (!InBounds(jx, jy) || embMapId[Idx(jx, jy)] != 0 || elev[Idx(jx, jy)] != 0) continue;
                bool clear = true;
                for (int dy = -2; dy <= 2 && clear; dy++)
                    for (int dx = -2; dx <= 2; dx++)
                        if (!InBounds(jx + dx, jy + dy) || elev[Idx(jx + dx, jy + dy)] != 0 || embMapId[Idx(jx + dx, jy + dy)] != 0 || bridgeWalk[Idx(jx + dx, jy + dy)] || solidCliff[Idx(jx + dx, jy + dy)]) clear = false;
                if (clear && (Hash2(jx, jy, 1213) % 100 < 28))
                {
                    string wr = waterRocks[Hash2(jx, jy, 1217) % waterRocks.Length];
                    props.Add(new PropItem { relPath = @"04_Rocks_And_Cliffs\wildernessRockWater" + wr + "a.png", ux = jx, uy = jy, sortLayer = "Default", sortOrder = 2, anim4f = true });
                }
            }

        // REAL Paired Granite Boulders (wildernessObjectsRocks00..11 + Shadow — VERIFIED EXISTING FILES!)
        for (int uy = 6; uy < MH - 6; uy += 7)
            for (int ux = 6; ux < MW - 6; ux += 7)
            {
                int jx = ux + (Hash2(ux, uy, 1301) % 5) - 2, jy = uy + (Hash2(ux, uy, 1303) % 5) - 2;
                if (!InBounds(jx, jy)) continue;
                int idx = Idx(jx, jy);
                if (embMapId[idx] != 0 || elev[idx] == 0 || surf[idx] == 4 || surf[idx] == 9 || stairWalk[idx] || bridgeWalk[idx] || cliffWallZone[idx] || solidCliff[idx]) continue;
                bool ok = true;
                for (int dy = -2; dy <= 2 && ok; dy++)
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        int ni = Idx(jx + dx, jy + dy);
                        if (elev[ni] != elev[idx] || cliffWallZone[ni] || solidCliff[ni] || stairWalk[ni] || bridgeWalk[ni] || surf[ni] == 4 || surf[ni] == 9) ok = false;
                    }
                if (ok && (Hash2(jx, jy, 1319) % 100 < 40))
                {
                    int rk = (Hash2(jx, jy, 1327) % 100 < 45) ? (Hash2(jx, jy, 1361) % 4) : (4 + (Hash2(jx, jy, 1367) % 8));
                    int shOrd = (elev[idx] == 2) ? 15 : 6;
                    props.Add(new PropItem { relPath = string.Format(@"04_Rocks_And_Cliffs\wildernessObjectsRocks{0:00}Shadow.png", rk), ux = jx - 0.1f, uy = jy - 0.1f, sortLayer = "Default", sortOrder = shOrd });
                    props.Add(new PropItem { relPath = string.Format(@"04_Rocks_And_Cliffs\wildernessObjectsRocks{0:00}.png", rk), ux = jx, uy = jy, sortLayer = "Objects", sortOrder = 0 });
                    collision[idx] = true;
                }
            }

        // VERIFIED Existing Flora & Mushrooms!
        string[] sunnyFlowers = {
            @"05_Plants_Flowers_Mushrooms\wildernessObjectsPlantsFlower01.png",
            @"05_Plants_Flowers_Mushrooms\wildernessObjectsPlantsFlower02.png",
            @"05_Plants_Flowers_Mushrooms\wildernessObjectsPlantsFlower03.png",
            @"05_Plants_Flowers_Mushrooms\wildernessObjectsPlantsFlower04.png",
            @"05_Plants_Flowers_Mushrooms\wildernessObjectsPlantsFlower05.png",
            @"05_Plants_Flowers_Mushrooms\wildernessObjectsPlantsFlower06.png",
            @"05_Plants_Flowers_Mushrooms\wildernessObjectsPlantsFlower07.png",
            @"05_Plants_Flowers_Mushrooms\wildernessObjectsPlantsFlower08.png",
            @"05_Plants_Flowers_Mushrooms\wildernessObjectsPlantsFlower09.png",
            @"05_Plants_Flowers_Mushrooms\wildernessObjectsPlantsGreenery01.png",
            @"05_Plants_Flowers_Mushrooms\wildernessObjectsPlantsGreenery02.png"
        };
        string[] shadowFlora = {
            @"05_Plants_Flowers_Mushrooms\wildernessObjectsMushroom01a.png",
            @"05_Plants_Flowers_Mushrooms\wildernessObjectsMushroom01b.png",
            @"05_Plants_Flowers_Mushrooms\wildernessObjectsMushroom02a.png",
            @"05_Plants_Flowers_Mushrooms\wildernessObjectsMushroom02b.png",
            @"05_Plants_Flowers_Mushrooms\wildernessObjectsMushroom03a.png",
            @"05_Plants_Flowers_Mushrooms\wildernessObjectsMushroom03b.png",
            @"05_Plants_Flowers_Mushrooms\wildernessObjectsPlantsFern01.png",
            @"05_Plants_Flowers_Mushrooms\wildernessObjectsPlantsBushSmall.png",
            @"05_Plants_Flowers_Mushrooms\wildernessObjectsPlantsBushMedium.png",
            @"05_Plants_Flowers_Mushrooms\wildernessObjectsPlantsBuckthorn.png"
        };
        for (int uy = 4; uy < MH - 4; uy += 2)
            for (int ux = 4; ux < MW - 4; ux += 2)
            {
                int jx = ux + (Hash2(ux, uy, 1409) & 1), jy = uy + (Hash2(ux, uy, 1423) & 1);
                if (!InBounds(jx, jy)) continue;
                int i = Idx(jx, jy);
                if ((embMapId[i] != 0 && !gLight1Mask[i]) || elev[i] == 0 || surf[i] == 4 || surf[i] == 9 || stairWalk[i] || bridgeWalk[i] || cliffWallZone[i] || solidCliff[i] || collision[i]) continue;
                bool inShadow = (elev[i] == 1) ? gShadow0Mask[i] : gShadow1Mask[i];
                bool nearCliff = cliffWallZone[Idx(jx, Math.Min(MH - 1, jy + 2))] || solidCliff[Idx(jx, Math.Min(MH - 1, jy + 2))];
                int chance = (surf[i] == 5) ? 46 : (nearCliff ? 38 : (inShadow ? 32 : 22));
                int roll = Hash2(jx, jy, 1439) % 100;
                if (roll >= chance) continue;
                string pick = (inShadow || (nearCliff && (roll & 1) == 0))
                    ? shadowFlora[Hash2(jx, jy, 1447) % shadowFlora.Length]
                    : sunnyFlowers[Hash2(jx, jy, 1451) % sunnyFlowers.Length];
                float subX = jx + ((Hash2(jx, jy, 1453) % 5) - 2) * 0.12f;
                float subY = jy + ((Hash2(jx, jy, 1459) % 5) - 2) * 0.12f;
                props.Add(new PropItem { relPath = pick, ux = subX, uy = subY, sortLayer = "Objects", sortOrder = 0, flipX = (roll & 1) == 1 });
            }

        props.RemoveAll(p => p.sortLayer == "Objects" && p.ux >= 223.5f && p.ux <= 245.5f && p.uy >= 74.5f && p.uy <= 78.8f
                          && (p.relPath.IndexOf("Flower", StringComparison.OrdinalIgnoreCase) >= 0 || p.relPath.IndexOf("Mushroom", StringComparison.OrdinalIgnoreCase) >= 0 || p.relPath.IndexOf("Fern", StringComparison.OrdinalIgnoreCase) >= 0));

        // Collision & Strict 2-Level Boundary Lock (0 walkable leaks!)
        for (int uy = 0; uy < MH; uy++)
            for (int ux = 0; ux < MW; ux++)
            {
                int i = Idx(ux, uy);
                if (bridgeWalk[i] || stairWalk[i]) { collision[i] = false; tillable[i] = false; continue; }
                bool hasBr = layers[L14_BRIDGE1][i] != 0;
                if (hasBr) { collision[i] = false; tillable[i] = false; continue; }
                uint cv = layers[L07_CLIFFS0][i];
                bool embStair = (cv != 0 && UnpackSheet(cv) == SH_CLIFFS && UnpackCol(cv) <= 2 && UnpackRow(cv) >= 7 && UnpackRow(cv) <= 8);
                if (embStair) { collision[i] = false; stairWalk[i] = true; continue; }

                byte e = elev[i];
                bool blk = (collision[i] || e == 0 || bridgeRail[i] || solidCliff[i] || cliffWallZone[i] || embSolid[i] || embHasWater[i] || ux == 0 || ux == MW - 1 || uy == 0 || uy == MH - 1);
                if (!blk && (GetE(ux, uy + 1) != e || GetE(ux, uy - 1) != e || GetE(ux - 1, uy) != e || GetE(ux + 1, uy) != e))
                    blk = true;
                collision[i] = blk;
                tillable[i] = (!blk && e == 1 && surf[i] != 4);
            }

        int leaks = 0;
        for (int uy = 1; uy < MH - 1; uy++)
            for (int ux = 1; ux < MW - 1; ux++)
            {
                int i = Idx(ux, uy);
                if (collision[i] || stairWalk[i] || bridgeWalk[i] || layers[L14_BRIDGE1][i] != 0) continue;
                byte e = elev[i];
                int[] dxs = { -1, 1, 0, 0 }, dys = { 0, 0, -1, 1 };
                for (int k = 0; k < 4; k++)
                {
                    int ni = Idx(ux + dxs[k], uy + dys[k]);
                    if (collision[ni] || stairWalk[ni] || bridgeWalk[ni] || layers[L14_BRIDGE1][ni] != 0) continue;
                    if (elev[ni] != e) leaks++;
                }
            }
        Console.WriteLine("STRICT_2LEVEL_TOPOLOGY_WALKABLE_LEAKS=" + leaks);
    }

    // =========================================================================
    // PART 5: PALETTE REMAP, RM20 BINARY & 1:1 MULTI-ANGLE AUDIT SHEETS!
    // =========================================================================
    static System.Drawing.Color HexC(int hex) { return System.Drawing.Color.FromArgb(255, (hex >> 16) & 0xFF, (hex >> 8) & 0xFF, hex & 0xFF); }
    static System.Drawing.Color LerpC(System.Drawing.Color a, System.Drawing.Color b, double t)
    {
        if (t < 0) t = 0; if (t > 1) t = 1;
        return System.Drawing.Color.FromArgb(255, (int)Math.Round(a.R + (b.R - a.R) * t), (int)Math.Round(a.G + (b.G - a.G) * t), (int)Math.Round(a.B + (b.B - a.B) * t));
    }
    static double PNoise(double x, double y, int px, int py, int seed)
    {
        int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
        double fx = x - x0, fy = y - y0;
        double ux = fx * fx * (3.0 - 2.0 * fx), uy = fy * fy * (3.0 - 2.0 * fy);
        int ix0 = ((x0 % px) + px) % px, ix1 = (ix0 + 1) % px;
        int iy0 = ((y0 % py) + py) % py, iy1 = (iy0 + 1) % py;
        double h00 = (Hash2(ix0, iy0, seed) & 0xFFFF) / 65535.0;
        double h10 = (Hash2(ix1, iy0, seed) & 0xFFFF) / 65535.0;
        double h01 = (Hash2(ix0, iy1, seed) & 0xFFFF) / 65535.0;
        double h11 = (Hash2(ix1, iy1, seed) & 0xFFFF) / 65535.0;
        return (h00 * (1 - ux) + h10 * ux) * (1 - uy) + (h01 * (1 - ux) + h11 * ux) * uy;
    }

    static readonly Dictionary<int, int> ExactPaletteSwap = new Dictionary<int, int> {
        { ( 19 << 16) | ( 25 << 8) |  50, ( 45 << 16) | ( 49 << 8) |  56 },
        { ( 28 << 16) | ( 33 << 8) |  59, ( 64 << 16) | ( 69 << 8) |  78 },
        { ( 35 << 16) | ( 39 << 8) |  64, ( 75 << 16) | ( 80 << 8) |  90 },
        { ( 42 << 16) | ( 45 << 8) |  70, ( 89 << 16) | ( 95 << 8) | 105 },
        { ( 60 << 16) | ( 60 << 8) |  82, (111 << 16) | (117 << 8) | 127 },
        { ( 73 << 16) | ( 72 << 8) |  93, (123 << 16) | (129 << 8) | 139 },
        { ( 74 << 16) | ( 78 << 8) | 106, (127 << 16) | (133 << 8) | 143 },
        { ( 82 << 16) | ( 79 << 8) |  97, (135 << 16) | (141 << 8) | 150 },
        { ( 90 << 16) | ( 87 << 8) | 103, (141 << 16) | (147 << 8) | 156 },
        { ( 96 << 16) | ( 91 << 8) | 106, (148 << 16) | (154 << 8) | 163 },
        { (105 << 16) | (109 << 8) | 133, (156 << 16) | (162 << 8) | 171 },
        { (108 << 16) | (101 << 8) | 110, (159 << 16) | (164 << 8) | 172 },
        { (117 << 16) | (109 << 8) | 112, (166 << 16) | (171 << 8) | 178 },
        { (136 << 16) | (128 << 8) | 124, (176 << 16) | (180 << 8) | 186 },
        { (150 << 16) | (152 << 8) | 168, (184 << 16) | (188 << 8) | 194 },
        { (152 << 16) | (142 << 8) | 132, (186 << 16) | (190 << 8) | 196 },
        { (166 << 16) | (156 << 8) | 142, (192 << 16) | (196 << 8) | 201 },
        { (188 << 16) | (179 << 8) | 164, (198 << 16) | (202 << 8) | 207 },
        { (190 << 16) | (180 << 8) | 163, (198 << 16) | (202 << 8) | 207 },
        { (201 << 16) | (191 << 8) | 174, (204 << 16) | (208 << 8) | 213 },
        { (210 << 16) | (208 << 8) | 204, (207 << 16) | (211 << 8) | 216 },
        { (211 << 16) | (201 << 8) | 182, (207 << 16) | (211 << 8) | 216 },
        { (213 << 16) | (203 << 8) | 184, (207 << 16) | (211 << 8) | 216 },
        { (223 << 16) | (214 << 8) | 197, (217 << 16) | (220 << 8) | 224 }
    };

    static bool IsOrigDirt(int rgb) { return rgb == ((188 << 16) | (168 << 8) | 140) || rgb == ((162 << 16) | (141 << 8) | 115) || rgb == ((136 << 16) | (116 << 8) | 94); }
    static bool IsSharedWarm(int rgb)
    {
        return rgb == ((188 << 16) | (179 << 8) | 164) || rgb == ((190 << 16) | (180 << 8) | 163) || rgb == ((152 << 16) | (142 << 8) | 132)
            || rgb == ((201 << 16) | (191 << 8) | 174) || rgb == ((166 << 16) | (156 << 8) | 142) || rgb == ((211 << 16) | (201 << 8) | 182)
            || rgb == ((213 << 16) | (203 << 8) | 184) || rgb == ((223 << 16) | (214 << 8) | 197) || rgb == ((136 << 16) | (128 << 8) | 124);
    }
    static bool IsDarkRock(int rgb)
    {
        return rgb == ((19 << 16) | (25 << 8) | 50) || rgb == ((28 << 16) | (33 << 8) | 59) || rgb == ((35 << 16) | (39 << 8) | 64)
            || rgb == ((42 << 16) | (45 << 8) | 70) || rgb == ((60 << 16) | (60 << 8) | 82) || rgb == ((73 << 16) | (72 << 8) | 93)
            || rgb == ((74 << 16) | (78 << 8) | 106) || rgb == ((82 << 16) | (79 << 8) | 97) || rgb == ((90 << 16) | (87 << 8) | 103) || rgb == ((96 << 16) | (91 << 8) | 106);
    }

    static System.Drawing.Color[,] valleyV2Dirt64;
    static System.Drawing.Color[,] GetValleyV2PebbleTrail64()
    {
        if (valleyV2Dirt64 != null) return valleyV2Dirt64;
        var tex = new System.Drawing.Color[64, 64];
        var cHi = HexC(0xBE811D); var cBase = HexC(0xB67A29); var cMid = HexC(0xB27028); var cDark = HexC(0x9E6313);
        var cSoft = HexC(0xA96E21); var cLit = HexC(0xC6892B); var cPebH = HexC(0xD49836); var cPebM = HexC(0xCB8724);
        var cBrightPeb = HexC(0xDCA03E); var cDeepShad = HexC(0x8D5411);
        Func<int, int, double> IW = (lx, ly) => { int d = Math.Min(Math.Min(lx, 31 - lx), Math.Min(ly, 31 - ly)); return d <= 2 ? 0.0 : (d >= 7 ? 1.0 : (d - 2) / 5.0); };
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                int lx = x % 32, ly = y % 32; double w = IW(lx, ly);
                double c0 = PNoise(lx * 0.125, ly * 0.125, 4, 4, 503) * 0.55 + PNoise(lx * 0.25, ly * 0.25, 8, 8, 509) * 0.30 + PNoise(lx * 0.50, ly * 0.50, 16, 16, 521) * 0.15;
                double c1 = PNoise(x * 0.125, y * 0.125, 8, 8, 541) * 0.60 + PNoise(x * 0.375, y * 0.375, 24, 24, 547) * 0.40;
                double v = c0 * (1.0 - w * 0.55) + c1 * (w * 0.55);
                var col = v > 0.64 ? cHi : (v > 0.44 ? cBase : (v > 0.28 ? cMid : cSoft));
                int h = Hash2(x, y, 563) % 100;
                if (w > 0.25 && h < 2) col = cDark; else if (w > 0.25 && h >= 2 && h < 6) col = cLit;
                tex[x, y] = col;
            }
        Action<int, int, int> DrawPebble = (px, py, sz) => {
            if (sz == 2) { tex[px+1,py]=cBrightPeb; tex[px+2,py]=cBrightPeb; tex[px+3,py]=cPebM; tex[px,py+1]=cPebM; tex[px+1,py+1]=cPebH; tex[px+2,py+1]=cLit; tex[px+3,py+1]=cHi; tex[px+4,py+1]=cSoft; tex[px+1,py+2]=cDeepShad; tex[px+2,py+2]=cDeepShad; tex[px+3,py+2]=cDark; }
            else if (sz == 1) { tex[px,py]=cBrightPeb; tex[px+1,py]=cPebH; tex[px+2,py]=cHi; tex[px,py+1]=cDark; tex[px+1,py+1]=cDeepShad; tex[px+2,py+1]=cSoft; }
            else { tex[px,py]=cBrightPeb; tex[px+1,py]=cLit; tex[px,py+1]=cDark; tex[px+1,py+1]=cSoft; }
        };
        DrawPebble(8,9,2); DrawPebble(21,16,1); DrawPebble(13,23,0); DrawPebble(24,7,0);
        DrawPebble(44,12,2); DrawPebble(38,22,1); DrawPebble(53,8,0); DrawPebble(49,24,0);
        DrawPebble(17,42,2); DrawPebble(8,52,1); DrawPebble(24,51,0); DrawPebble(11,39,0);
        DrawPebble(40,48,2); DrawPebble(52,40,1); DrawPebble(47,56,0); DrawPebble(38,39,0);
        valleyV2Dirt64 = tex;
        return tex;
    }

    static void BuildValleyFarmSoilSheet(string dst, bool wet)
    {
        var cRimLit = wet ? HexC(0x8B522F) : HexC(0xD0913D);
        var cLit    = wet ? HexC(0x764224) : HexC(0xBC7B2F);
        var cMain   = wet ? HexC(0x63351C) : HexC(0xA86726);
        var cGroove = wet ? HexC(0x4D2613) : HexC(0x8F511F);
        var cBorder = wet ? HexC(0x3A1B0D) : HexC(0x753F18);
        Directory.CreateDirectory(Path.GetDirectoryName(dst));
        using (var bmp = new Bitmap(128, 128, PixelFormat.Format32bppArgb))
        {
            for (int mask = 0; mask < 16; mask++)
            {
                bool hasN = (mask & 1) != 0, hasE = (mask & 2) != 0, hasS = (mask & 4) != 0, hasW = (mask & 8) != 0;
                int ox = (mask % 4) * 32, oy = (mask / 4) * 32;
                int xMin = hasW ? 0 : 2, xMax = hasE ? 31 : 29, yMin = hasN ? 0 : 2, yMax = hasS ? 31 : 29;
                for (int ly = 0; ly < 32; ly++)
                    for (int lx = 0; lx < 32; lx++)
                    {
                        if (lx < xMin || lx > xMax || ly < yMin || ly > yMax) continue;
                        if (!hasN && !hasW && (lx - xMin) + (ly - yMin) < 2) continue;
                        if (!hasN && !hasE && (xMax - lx) + (ly - yMin) < 2) continue;
                        if (!hasS && !hasW && (lx - xMin) + (yMax - ly) < 2) continue;
                        if (!hasS && !hasE && (xMax - lx) + (yMax - ly) < 2) continue;
                        int dN = hasN ? 99 : (ly - yMin), dS = hasS ? 99 : (yMax - ly), dW = hasW ? 99 : (lx - xMin), dE = hasE ? 99 : (xMax - lx);
                        int dMin = Math.Min(Math.Min(dN, dS), Math.Min(dW, dE));
                        bool cd = (!hasN && !hasW && (lx - xMin) + (ly - yMin) < 4) || (!hasN && !hasE && (xMax - lx) + (ly - yMin) < 4)
                               || (!hasS && !hasW && (lx - xMin) + (yMax - ly) < 4) || (!hasS && !hasE && (xMax - lx) + (yMax - ly) < 4);
                        System.Drawing.Color col;
                        if (dMin < 2 || cd) col = (dMin == 1 && dN == 1 && dW > 1 && dE > 1) ? cGroove : cBorder;
                        else if (dN == 2 || dN == 3) col = (dN == 2 && (lx % 4 != 0)) ? cRimLit : cLit;
                        else if (dS == 2) col = cGroove;
                        else { int fy = ly % 8, jit = (Hash2(lx / 2, ly / 2, wet ? 911 : 811) % 3) - 1; col = (fy <= 1) ? (jit > 0 ? cRimLit : cLit) : (fy <= 4 ? (jit > 0 && fy == 2 ? cLit : cMain) : (fy == 5 ? (jit < 0 ? cGroove : cMain) : (jit > 0 && fy == 6 ? cMain : cGroove))); }
                        bmp.SetPixel(ox + lx, oy + ly, col);
                    }
            }
            bmp.Save(dst, System.Drawing.Imaging.ImageFormat.Png);
        }
    }

    static Bitmap RemapBitmapPalette(Bitmap src, bool convertWarmRawRockToGrey, bool paintValleyV2Dirt = false, bool protectStoneStairs = false)
    {
        var bmp = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp)) { g.CompositingMode = CompositingMode.SourceCopy; g.DrawImage(src, 0, 0, src.Width, src.Height); }
        int W = bmp.Width, H = bmp.Height;
        var bd = bmp.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        int stride = Math.Abs(bd.Stride);
        byte[] px = new byte[stride * H];
        System.Runtime.InteropServices.Marshal.Copy(bd.Scan0, px, 0, px.Length);

        bool[] isDirt = new bool[W * H], isShared = new bool[W * H], isDarkRock = new bool[W * H], isOpaque = new bool[W * H];
        if (paintValleyV2Dirt)
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int o = y * stride + x * 4; if (px[o + 3] < 20) continue;
                    int idx = y * W + x; isOpaque[idx] = true;
                    if (protectStoneStairs && (x / 32) <= 2 && (y / 32) >= 7 && (y / 32) <= 8) continue;
                    int rgb = (px[o + 2] << 16) | (px[o + 1] << 8) | px[o];
                    if (IsOrigDirt(rgb)) isDirt[idx] = true;
                    else if (IsSharedWarm(rgb)) isShared[idx] = true;
                    else if (IsDarkRock(rgb)) isDarkRock[idx] = true;
                }
            for (int pass = 0; pass < 3; pass++)
            {
                bool[] add = new bool[W * H];
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int idx = y * W + x; if (!isShared[idx] || isDirt[idx]) continue;
                        if (protectStoneStairs && (x / 32) <= 2 && (y / 32) >= 7 && (y / 32) <= 8) continue;
                        int tx0 = (x / 32) * 32, ty0 = (y / 32) * 32, ad = 0, ar = 0;
                        for (int dy = -2; dy <= 2; dy++)
                            for (int dx = -2; dx <= 2; dx++)
                            {
                                int nx = x + dx, ny = y + dy;
                                if (nx < tx0 || nx >= tx0 + 32 || ny < ty0 || ny >= ty0 + 32) continue;
                                int ni = ny * W + nx;
                                if (isDirt[ni] && Math.Abs(dx) <= 1 && Math.Abs(dy) <= 1) ad++;
                                if (isDarkRock[ni]) ar++;
                            }
                        if (ad >= 1 && ar == 0) add[idx] = true;
                    }
                for (int i = 0; i < W * H; i++) if (add[i]) isDirt[i] = true;
            }
        }
        var dirt64 = paintValleyV2Dirt ? GetValleyV2PebbleTrail64() : null;
        var cAO = HexC(0x955B12);

        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int o = y * stride + x * 4; if (px[o + 3] < 20) continue;
                int idx = y * W + x;
                if (protectStoneStairs && (x / 32) <= 2 && (y / 32) >= 7 && (y / 32) <= 8)
                {
                    double lum = (0.299 * px[o + 2] + 0.587 * px[o + 1] + 0.114 * px[o]) / 255.0;
                    int gv = Clamp((int)Math.Round(38 + Math.Pow(lum, 0.85) * 182), 45, 218);
                    px[o + 2] = (byte)gv; px[o + 1] = (byte)Math.Min(255, gv + 4); px[o] = (byte)Math.Min(255, gv + 10);
                    continue;
                }
                if (paintValleyV2Dirt && isDirt[idx])
                {
                    var dc = dirt64[x & 63, y & 63];
                    int tx0 = (x / 32) * 32, ty0 = (y / 32) * 32; bool adjR = false;
                    for (int dy = -1; dy <= 1 && !adjR; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = x + dx, ny = y + dy;
                            if (nx >= tx0 && nx < tx0 + 32 && ny >= ty0 && ny < ty0 + 32 && isOpaque[ny * W + nx] && !isDirt[ny * W + nx]) adjR = true;
                        }
                    if (adjR) dc = LerpC(dc, cAO, 0.32);
                    px[o + 2] = dc.R; px[o + 1] = dc.G; px[o] = dc.B;
                    continue;
                }
                byte b = px[o], gr = px[o + 1], r = px[o + 2];
                int key = (r << 16) | (gr << 8) | b, mapped;
                if (ExactPaletteSwap.TryGetValue(key, out mapped))
                {
                    px[o + 2] = (byte)((mapped >> 16) & 0xFF); px[o + 1] = (byte)((mapped >> 8) & 0xFF); px[o] = (byte)(mapped & 0xFF);
                }
                else if (convertWarmRawRockToGrey && b <= r + 15)
                {
                    double lum = (0.299 * r + 0.587 * gr + 0.114 * b) / 255.0;
                    double gLum = Math.Min(1.0, 0.20 + Math.Pow(lum, 0.80) * 0.72);
                    px[o + 2] = (byte)Clamp((int)Math.Round(gLum * 236), 45, 220);
                    px[o + 1] = (byte)Clamp((int)Math.Round(gLum * 240), 49, 224);
                    px[o]     = (byte)Clamp((int)Math.Round(gLum * 246), 56, 228);
                }
            }
        System.Runtime.InteropServices.Marshal.Copy(px, 0, bd.Scan0, px.Length);
        bmp.UnlockBits(bd);
        return bmp;
    }

    static Bitmap RenderWorldCrop(Dictionary<byte, Bitmap> sheets, Dictionary<string, Bitmap> propBmpCache, Bitmap chiTham, string palOutDir, int x0, int y0, int cw, int ch, List<Pt> charPositions)
    {
        var bmp = new Bitmap(cw * 32, ch * 32, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.Clear(System.Drawing.Color.FromArgb(46, 98, 138));

            Action<int> DrawLayerRange = l =>
            {
                for (int uy = Math.Max(0, y0 - 2); uy <= Math.Min(MH - 1, y0 + ch + 2); uy++)
                    for (int ux = Math.Max(0, x0 - 2); ux <= Math.Min(MW - 1, x0 + cw + 2); ux++)
                    {
                        uint v = layers[l][uy * MW + ux]; if (v == 0) continue;
                        Bitmap sb; if (!sheets.TryGetValue(UnpackSheet(v), out sb) || sb == null) continue;
                        int sc = UnpackCol(v), sr = UnpackRow(v); byte fl = UnpackFlip(v);
                        int dx = (ux - x0) * 32, dy = (y0 + ch - 1 - uy) * 32;
                        if (fl == 0) g.DrawImage(sb, new Rectangle(dx, dy, 32, 32), new Rectangle(sc * 32, sr * 32, 32, 32), GraphicsUnit.Pixel);
                        else
                        {
                            using (var tile = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
                            {
                                using (var tg = Graphics.FromImage(tile)) tg.DrawImage(sb, new Rectangle(0, 0, 32, 32), new Rectangle(sc * 32, sr * 32, 32, 32), GraphicsUnit.Pixel);
                                if ((fl & 1) != 0) tile.RotateFlip(RotateFlipType.RotateNoneFlipX);
                                if ((fl & 2) != 0) tile.RotateFlip(RotateFlipType.RotateNoneFlipY);
                                g.DrawImage(tile, dx, dy, 32, 32);
                            }
                        }
                    }
            };

            Func<PropItem, Bitmap> GetPBmp = p =>
            {
                string key = p.relPath + (p.flipX ? "#FX" : "");
                Bitmap pb; if (propBmpCache.TryGetValue(key, out pb)) return pb;
                string p1 = Path.Combine(palOutDir, p.relPath);
                string p2 = GetSrc01AFile(p.relPath);
                string src = File.Exists(p1) ? p1 : p2;
                if (!File.Exists(src)) { propBmpCache[key] = null; return null; }
                pb = new Bitmap(src);
                if (p.flipX) pb.RotateFlip(RotateFlipType.RotateNoneFlipX);
                propBmpCache[key] = pb; return pb;
            };

            var cropProps = props.Where(p => p.ux >= x0 - 6 && p.ux <= x0 + cw + 6 && p.uy >= y0 - 6 && p.uy <= y0 + ch + 6).ToList();
            Action<Predicate<PropItem>> DrawPropsWhere = pred =>
            {
                var sub = cropProps.Where(p => pred(p)).OrderBy(p => p.sortOrder).ThenByDescending(p => p.uy).ToList();
                foreach (var p in sub)
                {
                    var pb = GetPBmp(p); if (pb == null) continue;
                    int px = (int)Math.Round((p.ux - x0) * 32.0);
                    int py = (int)Math.Round((y0 + ch - p.uy) * 32.0) - pb.Height;
                    g.DrawImage(pb, new Rectangle(px, py, pb.Width, pb.Height));
                }
            };

            for (int l = 0; l <= L06_FLOWERS0; l++) DrawLayerRange(l);
            DrawPropsWhere(p => p.sortLayer == "Default" && p.sortOrder <= 6);
            for (int l = L07_CLIFFS0; l <= L13_GROUND_STACK1; l++) DrawLayerRange(l);
            DrawPropsWhere(p => p.sortLayer == "Default" && p.sortOrder > 6);
            DrawLayerRange(L14_BRIDGE1);
            DrawPropsWhere(p => p.sortLayer == "Bridges");
            for (int l = L15_CLIFFS1; l < LAYER_COUNT; l++) DrawLayerRange(l);
            DrawPropsWhere(p => p.sortLayer == "Objects");

            if (chiTham != null && charPositions != null)
                foreach (var cp in charPositions)
                {
                    int cx = (int)Math.Round((cp.x - x0) * 32.0) - 8;
                    int cy = (int)Math.Round((y0 + ch - cp.y) * 32.0) - 64;
                    g.DrawImage(chiTham, new Rectangle(cx, cy, 48, 64));
                }

            DrawPropsWhere(p => p.sortLayer == "Overhead");
        }
        return bmp;
    }

    static void ExportBinaryAndPreviews()
    {
        Directory.CreateDirectory(OutDir);
        string palOutDir = Path.Combine(OutDir, "Pack_ValleyV2_GreyRock");
        Directory.CreateDirectory(Path.Combine(palOutDir, "01_Tiles"));

        string binPath = Path.Combine(OutDir, "WorldData_448x320_20Layer.bin");
        using (var bw = new BinaryWriter(File.Open(binPath, FileMode.Create)))
        {
            bw.Write(0x30324D52); bw.Write(2); bw.Write(MW); bw.Write(MH); bw.Write(LAYER_COUNT);
            for (int l = 0; l < LAYER_COUNT; l++)
            {
                bw.Write(LayerNames[l]); bw.Write(LayerOrders[l]);
                int count = 0; for (int i = 0; i < MW * MH; i++) if (layers[l][i] != 0) count++;
                bw.Write(count);
                for (int uy = 0; uy < MH; uy++)
                    for (int ux = 0; ux < MW; ux++)
                    {
                        uint v = layers[l][uy * MW + ux]; if (v == 0) continue;
                        bw.Write((ushort)ux); bw.Write((ushort)uy);
                        bw.Write(UnpackSheet(v)); bw.Write((byte)UnpackCol(v)); bw.Write((byte)UnpackRow(v)); bw.Write(UnpackFlip(v));
                    }
            }
            bw.Write(MW * MH);
            for (int i = 0; i < MW * MH; i++)
            {
                byte f = 0; if (collision[i]) f |= 1; if (tillable[i]) f |= 2; if (surf[i] == 9) f |= 4;
                bw.Write(f);
            }
            bw.Write(props.Count);
            foreach (var p in props) { bw.Write(p.relPath); bw.Write(p.ux); bw.Write(p.uy); bw.Write(p.sortLayer); bw.Write(p.sortOrder); bw.Write(p.anim4f); bw.Write(p.flipX); }
        }
        Console.WriteLine("Exported V10 Organic RM20 v2 binary (" + (new FileInfo(binPath).Length / 1024) + " KB), props=" + props.Count);

        Func<string, bool, bool, Bitmap> LoadRemappedSheet = (relFile, doRemap, protStairs) =>
        {
            using (var raw = new Bitmap(GetSrc01AFile(relFile)))
            {
                Bitmap res = doRemap ? RemapBitmapPalette(raw, false, true, protStairs) : new Bitmap(raw);
                string dst = Path.Combine(palOutDir, relFile);
                Directory.CreateDirectory(Path.GetDirectoryName(dst));
                res.Save(dst, System.Drawing.Imaging.ImageFormat.Png);
                return res;
            }
        };
        var sheets = new Dictionary<byte, Bitmap> {
            { SH_CLIFFS,       LoadRemappedSheet(@"01_Tiles\wildernessTilesCliffs.png", true, true) },
            { SH_CLIFFS_GRASS, LoadRemappedSheet(@"01_Tiles\wildernessTilesCliffsGrass.png", true, false) },
            { SH_WATER,        LoadRemappedSheet(@"01_Tiles\wildernessTilesCliffsWater.png", true, false) },
            { SH_GRASS,        LoadRemappedSheet(@"01_Tiles\wildernessTilesGrass.png", false, false) },
            { SH_TUFTS,        LoadRemappedSheet(@"01_Tiles\wildernessTilesGrass_Tufts01A.png", true, false) },
            { SH_FLOWERS,      LoadRemappedSheet(@"01_Tiles\wildernessTilesFlowers.png", false, false) },
            { SH_BRIDGE,       LoadRemappedSheet(@"01_Tiles\wildernessTilesBridge.png", false, false) }
        };
        BuildValleyFarmSoilSheet(Path.Combine(palOutDir, @"01_Tiles\FARM_Soil_01A_Dry_16tile.png"), false);
        BuildValleyFarmSoilSheet(Path.Combine(palOutDir, @"01_Tiles\FARM_Soil_01A_Wet_16tile.png"), true);

        // Remap ALL 04_Rocks_And_Cliffs (Rocks00..11 + CliffOutcroppings1..11 + Large/Medium + WaterRocks) to crisp Granite Grey!
        string srcRocksDir = Path.Combine(Pack01ADir, "04_Rocks_And_Cliffs");
        if (!Directory.Exists(srcRocksDir)) srcRocksDir = Path.Combine(Fallback01ADir, "04_Rocks_And_Cliffs");
        foreach (var rf in Directory.GetFiles(srcRocksDir, "*.png"))
        {
            string fn = Path.GetFileName(rf);
            string dst = Path.Combine(palOutDir, "04_Rocks_And_Cliffs", fn);
            Directory.CreateDirectory(Path.GetDirectoryName(dst));
            if (fn.IndexOf("Shadow", StringComparison.OrdinalIgnoreCase) >= 0) { File.Copy(rf, dst, true); continue; }
            using (var raw = new Bitmap(rf))
            using (var gr = RemapBitmapPalette(raw, true, false, false))
                gr.Save(dst, System.Drawing.Imaging.ImageFormat.Png);
        }

        string ctPath = @"C:\Users\JARVIS\.gemini\antigravity\scratch\RenderMap_Unity6\Assets\_Project\Art\Characters\ChiTham\chi_tham_idle_down_0.png";
        Bitmap chiTham = File.Exists(ctPath) ? new Bitmap(ctPath) : null;
        var propBmpCache = new Dictionary<string, Bitmap>();

        // 1. FULL 448x320 OVERVIEW (6px/tile -> 2688x1920 crisp overview!)
        using (var full1x = RenderWorldCrop(sheets, propBmpCache, chiTham, palOutDir, 0, 0, MW, MH, new List<Pt> { new Pt(131, 156), new Pt(203, 65) }))
        using (var ov = new Bitmap(MW * 6, MH * 6, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(ov))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(full1x, new Rectangle(0, 0, MW * 6, MH * 6));
            ov.Save(Path.Combine(ArtDir, "V10_ORGANIC_00_FullMap_448x320_Overview.png"), System.Drawing.Imaging.ImageFormat.Png);
        }
        Console.WriteLine("Saved V10_ORGANIC_00_FullMap_448x320_Overview.png");

        // 2. 6-PANEL 1:1 PIXEL-EXACT MULTI-ANGLE CLIFF SHOWCASE (Answering User's 5 Reference Angles + Horseshoe Canyon!)
        var panels = new[] {
            new { title = "1. GOC CHEO SW -> NE UON LUON S-CURVE (NHU ANH MAU 1)", x0 = 80,  y0 = 194, w = 78, h = 48, ch = new Pt(143, 214) },
            new { title = "2. VACH BEN TRAI N -> S NHIEU THUY LOI LOM (NHU ANH MAU 2)", x0 = 0,   y0 = 78,  w = 78, h = 48, ch = new Pt(22,  99) },
            new { title = "3. GOC CHEO NE -> SW BAN DAO UON LUON (NHU ANH MAU 3)", x0 = 286, y0 = 194, w = 78, h = 48, ch = new Pt(297, 199) },
            new { title = "4. VACH BEN PHAI N -> S NHIEU MUI DA LOI (NHU ANH MAU 4)", x0 = 370, y0 = 78,  w = 78, h = 48, ch = new Pt(409, 87) },
            new { title = "5. GOC CHEO NW -> SE + MUI DA LOI RUONG BAU & THANG HOM (NHU ANH MAU 5)", x0 = 80,  y0 = 10,  w = 78, h = 48, ch = new Pt(91,  33) },
            new { title = "6. VACH VONG CUNG HEM NUI BAC & THAC DAU NGUON (CAO > 2.5x NV CHI THAM)", x0 = 186, y0 = 242, w = 78, h = 48, ch = new Pt(250, 249) }
        };
        int pw = 78 * 32, ph = 48 * 32, pad = 20, hdr = 46;
        using (var sheet6 = new Bitmap(pw * 2 + pad * 3, (ph + hdr) * 3 + pad * 4, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(sheet6))
        using (var fnt = new System.Drawing.Font("Segoe UI", 22, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var bgBr = new SolidBrush(System.Drawing.Color.FromArgb(255, 18, 22, 28)))
        using (var barBr = new SolidBrush(System.Drawing.Color.FromArgb(255, 28, 36, 46)))
        using (var txtBr = new SolidBrush(System.Drawing.Color.FromArgb(255, 235, 245, 215)))
        {
            g.FillRectangle(bgBr, 0, 0, sheet6.Width, sheet6.Height);
            for (int k = 0; k < panels.Length; k++)
            {
                int col = k % 2, row = k / 2;
                int dx = pad + col * (pw + pad), dy = pad + row * (ph + hdr + pad);
                g.FillRectangle(barBr, dx, dy, pw, hdr - 4);
                g.DrawString(panels[k].title, fnt, txtBr, dx + 14, dy + 8);
                using (var crop = RenderWorldCrop(sheets, propBmpCache, chiTham, palOutDir, panels[k].x0, panels[k].y0, panels[k].w, panels[k].h, new List<Pt> { panels[k].ch }))
                    g.DrawImage(crop, dx, dy + hdr);
            }
            sheet6.Save(Path.Combine(ArtDir, "V10_ORGANIC_01_MultiAngle_6Shots_1to1.png"), System.Drawing.Imaging.ImageFormat.Png);
        }
        Console.WriteLine("Saved V10_ORGANIC_01_MultiAngle_6Shots_1to1.png");

        // 3. 1:1 SHADY GLEN MULTI-LOBE HIGHLAND (ZERO PYRAMID, ZERO STRAIGHT DAM!)
        using (var sg = RenderWorldCrop(sheets, propBmpCache, chiTham, palOutDir, 144, 48, 178, 74, new List<Pt> { new Pt(203, 65), new Pt(254, 57) }))
            sg.Save(Path.Combine(ArtDir, "V10_ORGANIC_02_ShadyGlen_1to1.png"), System.Drawing.Imaging.ImageFormat.Png);
        Console.WriteLine("Saved V10_ORGANIC_02_ShadyGlen_1to1.png");

        // 4. 1:1 STARTER FARM + LAKESIDE WEST/EAST SEAMLESS FUSION!
        using (var lk = RenderWorldCrop(sheets, propBmpCache, chiTham, palOutDir, 114, 124, 186, 80, new List<Pt> { new Pt(131, 156), new Pt(258, 148) }))
            lk.Save(Path.Combine(ArtDir, "V10_ORGANIC_03_Lakeside_And_Farm_1to1.png"), System.Drawing.Imaging.ImageFormat.Png);
        Console.WriteLine("Saved V10_ORGANIC_03_Lakeside_And_Farm_1to1.png");
    }

    public static void Main()
    {
        Logger.Default = new ConsoleLogger();
        foreach (var sn in new[] { "wildernessTilesCliffsGrass", "wildernessTilesCliffsWater", "wildernessTilesCliffs", "wildernessTilesGrass", "wildernessTilesFlowers", "wildernessTilesBridge" })
        {
            string f = GetSrc01AFile(@"01_Tiles\" + sn + ".png");
            if (File.Exists(f)) using (var b = new Bitmap(f)) sheetCols[sn] = b.Width / 32;
        }
        foreach (var dir in new[] { Pack01ADir, Fallback01ADir })
        {
            if (!Directory.Exists(dir)) continue;
            foreach (var f in Directory.GetFiles(dir, "*.png", SearchOption.AllDirectories))
            {
                string rel = f.Substring(dir.Length).TrimStart('\\', '/');
                if (rel.StartsWith("01_Tiles", StringComparison.OrdinalIgnoreCase)) continue;
                string fn = Path.GetFileName(f);
                if (!pack01AByFileName.ContainsKey(fn))
                {
                    pack01AByFileName[fn] = rel;
                    try { propMatcher.Add(Tuple.Create(rel, new Bitmap(f))); } catch { }
                }
            }
        }

        Console.WriteLine("1. Loading Forge of the Fae resources.assets...");
        var am = new AssetsManager();
        am.LoadFilesAndFolders(new[] { Path.Combine(GameDataDir, "resources.assets") });
        foreach (var obj in am.AssetsFileList[0].Objects) byId[obj.m_PathID] = obj;
        foreach (var obj in am.AssetsFileList[0].Objects)
        {
            var go = obj as GameObject; if (go == null) continue;
            Transform tr = null;
            foreach (var p in go.m_Components) { AssetStudio.Object c; if (byId.TryGetValue(p.m_PathID, out c) && c is Transform) { tr = (Transform)c; break; } }
            if (tr != null && tr.m_Father.m_PathID == 0 && !rootByName.ContainsKey(go.m_Name)) rootByName[go.m_Name] = go;
        }

        Console.WriteLine("2. Extracting 3 Core Maps with Organic Feathered Boundaries...");
        PreExtract3CoreMaps();
        Console.WriteLine("3. Sculpting Multi-Angle Sinuous 2-Level (H0+H1) 448x320 World...");
        BuildClosed2LevelWorld();
        ResolveBridgesAndStairs();
        Console.WriteLine("4. Compiling Flush-Bevel Grass, Multi-Angle Tall Cliffs & Seamless Core Map Fusion...");
        CompileUnified448World();
        Console.WriteLine("5. Placing Bridges, Paired Boulders, CliffOutcroppings, Flora & Auditing 2-Level Topology...");
        PlaceExpandedPropsAndCollision();
        Console.WriteLine("6. Exporting V10 Organic Master Binary & 1:1 Multi-Angle Audit Sheets...");
        ExportBinaryAndPreviews();
        Console.WriteLine("DONE_V10_ORGANIC_MASTER");
    }
}
