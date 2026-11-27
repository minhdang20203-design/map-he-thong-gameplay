using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using AssetStudio;

public class ConsoleLogger : ILogger { public void Log(LoggerEvent e, string m, bool i) { } }

public static class Program
{
    static readonly string GameDataDir = @"C:\Program Files (x86)\Steam\steamapps\common\Forge of the Fae Demo\Forge of the Fae_Data";
    static readonly string Pack01ADir  = @"C:\Users\JARVIS\.gemini\antigravity\scratch\RenderMap\RenderMap\ArtSource\CleanSlate_V2\Pack_Overworld_01A_32px";
    static readonly string RawWildDir  = @"C:\Users\JARVIS\.gemini\antigravity\scratch\RenderMap\RenderMap\ArtSource\ExternalPack_Raw\01_Tilesets\01_Tilesets\Wilderness";
    static readonly string ArtDir      = @"C:\Users\JARVIS\.gemini\antigravity\brain\4ead2f35-c5c4-490e-80e9-ad3b6391e4d3";
    static readonly string OutDir      = @"C:\Users\JARVIS\.gemini\antigravity\brain\4ead2f35-c5c4-490e-80e9-ad3b6391e4d3\scratch\all_original_maps_perfect";

    static Dictionary<long, AssetStudio.Object> byId;
    static Dictionary<long, Bitmap> rawTexCache = new Dictionary<long, Bitmap>();
    static Dictionary<string, Bitmap> pack01ASheets = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
    static Dictionary<long, Bitmap> spriteRawCache = new Dictionary<long, Bitmap>();
    static Dictionary<long, Bitmap> sprite01ACache = new Dictionary<long, Bitmap>();
    static Dictionary<long, bool> spriteIsTreeCache = new Dictionary<long, bool>();
    static List<Tuple<string, Bitmap, Bitmap>> propMatcher = new List<Tuple<string, Bitmap, Bitmap>>();

    class MapJob
    {
        public string group, mapName;
        public bool use01A, skipTrees;
        public MapJob(string g, string n, bool u01, bool st) { group = g; mapName = n; use01A = u01; skipTrees = st; }
    }

    static readonly MapJob[] Jobs = {
        // Group 1: Wilderness (01A palette, NO trees!)
        new MapJob("W", "forestPathRiverBend",       true,  true),
        new MapJob("W", "forestPathLakeside",        true,  true),
        new MapJob("W", "forestPathShadyGlen",       true,  true),
        new MapJob("W", "forestPathShadyGlenSecret", true,  true),
        new MapJob("W", "forestPathWestEntrance",    true,  true),
        new MapJob("W", "forestPathRiverCrossing",   true,  true),
        new MapJob("W", "forestPathCaveEntrance",    true,  true),
        new MapJob("W", "forestPathPanorama",        true,  true),
        new MapJob("W", "debugMapInteractions",      true,  true),
        // Group 2: Caves (Native Cave tileset, full terrain + props!)
        new MapJob("C", "trothsCave1F",              false, false),
        new MapJob("C", "trothsCave2F",              false, false),
        new MapJob("C", "trothsCaveAlcove",          false, false),
        new MapJob("C", "trothsCaveB1",              false, false),
        new MapJob("C", "trothsCaveB1Revamp",        false, false),
        new MapJob("C", "trothsCaveBossRoom",        false, false),
        // Group 3: Swamp & Extra Outdoor (Native tileset, complete with all foreground layers!)
        new MapJob("S", "benSwamp",                  false, false),
        new MapJob("S", "barbarianForest",           false, false),
        new MapJob("S", "nibarosPass",               false, false),
        // Group 4: Town, World Map & Special (Native tileset, complete!)
        new MapJob("T", "seren",                     false, false),
        new MapJob("T", "seren2",                    false, false),
        new MapJob("T", "serenLandscape",            false, false),
        new MapJob("T", "bullshotWorldMap2",         false, false),
        new MapJob("T", "fireShips",                 false, false),
        new MapJob("T", "Imperial palace",           false, false)
    };

    class TileEntry
    {
        public int x, y;
        public uint spriteIdx, matrixIdx;
        public ushort colorIdx;
        public Sprite animFrame0;
    }

    class LayerData
    {
        public string path, name;
        public int sortingLayer, sortingOrder;
        public float offX, offY, tileAnchorX, tileAnchorY;
        public float cellW = 2f, cellH = 2f;
        public List<TileEntry> tiles = new List<TileEntry>();
        public List<Sprite> sprites = new List<Sprite>();
        public List<float[]> matrices = new List<float[]>();
        public List<float[]> colors = new List<float[]>();
    }

    class ObjectSpriteEntry
    {
        public string path;
        public float wx, wy, sx, sy;
        public int sortingLayer, sortingOrder;
        public Sprite sprite;
    }

    static Bitmap GetRawTexture(Texture2D tex)
    {
        if (tex == null) return null;
        Bitmap bmp;
        if (rawTexCache.TryGetValue(tex.m_PathID, out bmp)) return bmp;
        try
        {
            using (var ms = tex.ConvertToStream(AssetStudio.ImageFormat.Png, true))
            {
                if (ms != null)
                {
                    ms.Position = 0;
                    using (var tmp = new Bitmap(ms))
                    {
                        bmp = new Bitmap(tmp.Width, tmp.Height, PixelFormat.Format32bppArgb);
                        using (var g = Graphics.FromImage(bmp))
                        {
                            g.CompositingMode = CompositingMode.SourceCopy;
                            g.DrawImage(tmp, 0, 0, tmp.Width, tmp.Height);
                        }
                    }
                    // Strip Tiled/Aseprite neon-magenta colorkey guide pixels RGBA(255,0,179,51..102) in Seren/Palace/Town atlases!
                    string tnLow = (tex.m_Name ?? "").ToLowerInvariant();
                    if (tnLow.Contains("seren") || tnLow.Contains("palace") || tnLow.Contains("town") || tnLow.Contains("city") || tnLow.Contains("atlas_") || tnLow.Contains("prop") || tnLow.Contains("street"))
                    {
                        var rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
                        var bd = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
                        int byteCount = Math.Abs(bd.Stride) * bmp.Height;
                        byte[] px = new byte[byteCount];
                        System.Runtime.InteropServices.Marshal.Copy(bd.Scan0, px, 0, byteCount);
                        for (int i = 0; i < byteCount; i += 4)
                        {
                            byte b = px[i], gr = px[i + 1], r = px[i + 2], a = px[i + 3];
                            if (a > 0 && a <= 120 && r >= 235 && gr <= 25 && b >= 150)
                            {
                                px[i] = 0; px[i + 1] = 0; px[i + 2] = 0; px[i + 3] = 0;
                            }
                        }
                        System.Runtime.InteropServices.Marshal.Copy(px, 0, bd.Scan0, byteCount);
                        bmp.UnlockBits(bd);
                    }
                }
            }
        }
        catch { bmp = null; }
        rawTexCache[tex.m_PathID] = bmp;
        return bmp;
    }

    static Bitmap ExtractRawSpriteBitmap(Sprite sp)
    {
        if (sp == null) return null;
        Bitmap cached;
        if (spriteRawCache.TryGetValue(sp.m_PathID, out cached)) return cached;

        int fullW = (int)Math.Round(sp.m_Rect.width);
        int fullH = (int)Math.Round(sp.m_Rect.height);
        if (fullW <= 0 || fullH <= 0 || fullW > 4096 || fullH > 4096) { spriteRawCache[sp.m_PathID] = null; return null; }

        var bmp = new Bitmap(fullW, fullH, PixelFormat.Format32bppArgb);
        AssetStudio.Object to;
        if (byId.TryGetValue(sp.m_RD.texture.m_PathID, out to) && to is Texture2D)
        {
            var tbmp = GetRawTexture((Texture2D)to);
            if (tbmp != null)
            {
                var tr = sp.m_RD.textureRect;
                int sx = (int)Math.Round(tr.x);
                int sw = (int)Math.Round(tr.width);
                int sh = (int)Math.Round(tr.height);
                int sy = tbmp.Height - (int)Math.Round(tr.y) - sh;
                int dx = (int)Math.Round(sp.m_RD.textureRectOffset.X);
                int dy = fullH - (int)Math.Round(sp.m_RD.textureRectOffset.Y) - sh;
                using (var g = Graphics.FromImage(bmp))
                {
                    g.InterpolationMode = InterpolationMode.NearestNeighbor;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.DrawImage(tbmp, new Rectangle(dx, dy, sw, sh), new Rectangle(sx, sy, sw, sh), GraphicsUnit.Pixel);
                }
            }
        }
        spriteRawCache[sp.m_PathID] = bmp;
        return bmp;
    }

    static bool IsTreeSprite(Sprite sp)
    {
        if (sp == null) return false;
        bool res;
        if (spriteIsTreeCache.TryGetValue(sp.m_PathID, out res)) return res;

        AssetStudio.Object to;
        string tn = (byId.TryGetValue(sp.m_RD.texture.m_PathID, out to) && to is Texture2D) ? ((Texture2D)to).m_Name : "";
        string sn = sp.m_Name ?? "";
        bool isTree = false;
        if (tn.IndexOf("Flora", StringComparison.OrdinalIgnoreCase) >= 0 ||
            tn.IndexOf("Tree", StringComparison.OrdinalIgnoreCase) >= 0 ||
            sn.IndexOf("Tree", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            if (sp.m_Rect.height > 44 || (sp.m_Rect.width >= 64 && sp.m_Rect.height >= 48))
                isTree = true;
        }
        spriteIsTreeCache[sp.m_PathID] = isTree;
        return isTree;
    }

    static Bitmap Get01ASpriteBitmap(Sprite sp)
    {
        if (sp == null) return null;
        Bitmap cached;
        if (sprite01ACache.TryGetValue(sp.m_PathID, out cached)) return cached;

        string[] coreSheets = { "wildernessTilesCliffsGrass", "wildernessTilesCliffsWater", "wildernessTilesCliffs", "wildernessTilesGrass", "wildernessTilesBridge", "wildernessTilesFlowers" };
        foreach (var sn in coreSheets)
        {
            string prefix = "Sprite_" + sn + "_";
            if (sp.m_Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                int idx;
                Bitmap sheet01A;
                if (int.TryParse(sp.m_Name.Substring(prefix.Length), out idx) && idx >= 1 && pack01ASheets.TryGetValue(sn, out sheet01A))
                {
                    int cols = sheet01A.Width / 32;
                    int c = (idx - 1) % cols;
                    int r = (idx - 1) / cols;
                    if (c >= 0 && r >= 0 && (c + 1) * 32 <= sheet01A.Width && (r + 1) * 32 <= sheet01A.Height)
                    {
                        var tileBmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb);
                        using (var g = Graphics.FromImage(tileBmp))
                        {
                            g.InterpolationMode = InterpolationMode.NearestNeighbor;
                            g.PixelOffsetMode = PixelOffsetMode.Half;
                            g.DrawImage(sheet01A, new Rectangle(0, 0, 32, 32), new Rectangle(c * 32, r * 32, 32, 32), GraphicsUnit.Pixel);
                        }
                        sprite01ACache[sp.m_PathID] = tileBmp;
                        return tileBmp;
                    }
                }
            }
        }

        Bitmap rawSp = ExtractRawSpriteBitmap(sp);
        if (rawSp != null)
        {
            AssetStudio.Object to;
            string tn = (byId.TryGetValue(sp.m_RD.texture.m_PathID, out to) && to is Texture2D) ? ((Texture2D)to).m_Name : "";
            if (tn.IndexOf("Shadow", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                sprite01ACache[sp.m_PathID] = rawSp;
                return rawSp;
            }
            Bitmap best01A = null;
            long bestDiff = long.MaxValue;
            foreach (var pm in propMatcher)
            {
                if (pm.Item2.Width == rawSp.Width && pm.Item2.Height == rawSp.Height)
                {
                    long diff = 0;
                    int step = Math.Max(1, Math.Min(rawSp.Width, rawSp.Height) / 10);
                    for (int py = 0; py < rawSp.Height; py += step)
                        for (int px = 0; px < rawSp.Width; px += step)
                        {
                            var p1 = rawSp.GetPixel(px, py);
                            var p2 = pm.Item2.GetPixel(px, py);
                            diff += Math.Abs(p1.A - p2.A) + Math.Abs(p1.R - p2.R) + Math.Abs(p1.G - p2.G) + Math.Abs(p1.B - p2.B);
                            if (diff >= bestDiff) break;
                        }
                    if (diff < bestDiff) { bestDiff = diff; best01A = pm.Item3; }
                }
            }
            if (best01A != null && bestDiff < 1500)
            {
                sprite01ACache[sp.m_PathID] = best01A;
                return best01A;
            }
        }
        sprite01ACache[sp.m_PathID] = rawSp;
        return rawSp;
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
                    ushort ci = r.ReadUInt16(); r.ReadUInt16(); r.ReadUInt32();
                    var te = new TileEntry { x = x, y = y, spriteIdx = si, matrixIdx = mi, colorIdx = ci };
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
                var colors = new List<float[]>(colCount);
                for (int i = 0; i < colCount; i++)
                {
                    r.ReadUInt32();
                    float[] c = new float[4];
                    for (int j = 0; j < 4; j++) c[j] = r.ReadSingle();
                    colors.Add(c);
                }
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
                layer.colors = colors;
                layer.tileAnchorX = anchorX;
                layer.tileAnchorY = anchorY;
                return true;
            }
            catch { }
        }
        return false;
    }

    static bool ShouldSkipTilemapPath(string path)
    {
        string p = path.ToLowerInvariant();
        string[] bad = { "fakeboundary", "collision", "generated_reflection", "reflection", "trigger", "mask", "bounds", "collider", "navmesh", "jump", "occlusion", "darkness", "fog", "lighting", "shadowhack", "/lightsl", "/lightsr" };
        foreach (var b in bad) if (p.Contains(b)) return true;
        return false;
    }

    static bool ShouldSkipSpritePath(string path)
    {
        string p = path.ToLowerInvariant();
        string[] bad = { "/reflection", "/glint", "jumppoint", "/npcs/", "/item_", "/armor_", "extraclouds", "overlayclouds", "/enemy", "collider", "trigger", "spawn", "portal", "light2d", "fog", "vignette", "camera", "mask", "shadow", "/groundlighting", "/abovelighting", "/lighting", "/lights/" };
        foreach (var b in bad) if (p.Contains(b)) return true;
        return false;
    }

    static bool ShouldSkipSpriteAsset(Sprite sp)
    {
        if (sp == null) return true;
        string sn = (sp.m_Name ?? "").ToLowerInvariant();
        AssetStudio.Object to;
        string tn = (byId.TryGetValue(sp.m_RD.texture.m_PathID, out to) && to is Texture2D) ? (((Texture2D)to).m_Name ?? "").ToLowerInvariant() : "";
        if (sn.Contains("overlayclouds") || sn.Contains("extraclouds") || tn.Contains("overlayclouds") || tn.Contains("extraclouds")) return true;
        if (sn.EndsWith("lighting") || tn.EndsWith("lighting") || sn.StartsWith("lighting_") || tn.StartsWith("lighting_")) return true;
        if (sn.Contains("cavelighting") || tn.Contains("cavelighting") || sn.Contains("sprite_lights_") || tn.Contains("atlas_lights_")) return true;
        return false;
    }

    static void CollectAll(GameObject go, string parentPath, float px, float py, float sx, float sy, float curCellW, float curCellH, List<LayerData> layers, List<ObjectSpriteEntry> objSprites)
    {
        // Renderer enabled flag is checked per TilemapRenderer / SpriteRenderer below

        string curPath = string.IsNullOrEmpty(parentPath) ? go.m_Name : (parentPath + "/" + go.m_Name);
        Transform tr = null;
        AssetStudio.Object tmObj = null, tmrObj = null, srObj = null, gridObj = null;

        foreach (var pptr in go.m_Components)
        {
            AssetStudio.Object c;
            if (byId.TryGetValue(pptr.m_PathID, out c))
            {
                if (c.type == ClassIDType.Transform) tr = c as Transform;
                else if (c.type == ClassIDType.Tilemap) tmObj = c;
                else if (c.type == ClassIDType.TilemapRenderer) tmrObj = c;
                else if (c.type == ClassIDType.SpriteRenderer) srObj = c;
                else if (c.type.ToString() == "Grid") gridObj = c;
            }
        }

        // Read actual Grid.m_CellSize when present!
        if (gridObj != null)
        {
            try
            {
                gridObj.reader.Reset();
                byte[] gb = gridObj.reader.ReadBytes((int)gridObj.byteSize);
                if (gb.Length >= 28)
                {
                    float gcx = BitConverter.ToSingle(gb, 16);
                    float gcy = BitConverter.ToSingle(gb, 20);
                    if (gcx >= 0.25f && gcx <= 8f && gcy >= 0.25f && gcy <= 8f)
                    {
                        curCellW = gcx;
                        curCellH = gcy;
                    }
                }
            }
            catch { }
        }

        float nx = px + (tr != null ? tr.m_LocalPosition.X * sx : 0);
        float ny = py + (tr != null ? tr.m_LocalPosition.Y * sy : 0);
        float nsx = sx * (tr != null ? tr.m_LocalScale.X : 1);
        float nsy = sy * (tr != null ? tr.m_LocalScale.Y : 1);

        if (tmObj != null && tmrObj != null && !ShouldSkipTilemapPath(curPath))
        {
            tmrObj.reader.Reset();
            byte[] tb = tmrObj.reader.ReadBytes((int)tmrObj.byteSize);
            bool rendererEnabled = tb.Length < 16 || tb[12] != 0;
            if (rendererEnabled)
            {
                var ld = new LayerData { path = curPath, name = go.m_Name, offX = nx, offY = ny, cellW = curCellW, cellH = curCellH };
                if (tb.Length >= 132)
                {
                    ld.sortingLayer = BitConverter.ToInt16(tb, 128);
                    ld.sortingOrder = BitConverter.ToInt16(tb, 130);
                }
                if (TryParseTilemap(tmObj, ld) && ld.tiles.Count > 0)
                    layers.Add(ld);
            }
        }

        if (srObj != null && !ShouldSkipSpritePath(curPath))
        {
            srObj.reader.Reset();
            byte[] sb = srObj.reader.ReadBytes((int)srObj.byteSize);
            bool rendererEnabled = sb.Length < 16 || sb[12] != 0;
            if (rendererEnabled)
            {
                Sprite foundSp = null;
                int sl = 0, so = 10;
                if (sb.Length >= 132)
                {
                    sl = BitConverter.ToInt16(sb, 128);
                    so = BitConverter.ToInt16(sb, 130);
                }
                for (int off = 132; off + 12 <= sb.Length; off += 4)
                {
                    int fid = BitConverter.ToInt32(sb, off);
                    long pid = BitConverter.ToInt64(sb, off + 4);
                    AssetStudio.Object o;
                    if (fid == 0 && pid > 100 && byId.TryGetValue(pid, out o) && o is Sprite)
                    {
                        foundSp = (Sprite)o;
                        break;
                    }
                }
                if (foundSp != null && !ShouldSkipSpriteAsset(foundSp))
                    objSprites.Add(new ObjectSpriteEntry { path = curPath, wx = nx, wy = ny, sx = nsx, sy = nsy, sortingLayer = sl, sortingOrder = so, sprite = foundSp });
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
                        CollectAll((GameObject)chGoObj, curPath, nx, ny, nsx, nsy, curCellW, curCellH, layers, objSprites);
                }
            }
        }
    }

    static bool IsSolidDebugTile(Sprite sp)
    {
        if (sp == null) return true;
        string n = (sp.m_Name ?? "").ToLowerInvariant();
        if (n.Contains("collision") || n.Contains("collider") || n.Contains("boundary") || n.Contains("debug") || n.Contains("trigger"))
            return true;
        return false;
    }

    static void DrawImageWithColor(Graphics g, Bitmap bmp, RectangleF dst, float[] col)
    {
        if (col == null || (Math.Abs(col[0] - 1f) < 0.02f && Math.Abs(col[1] - 1f) < 0.02f && Math.Abs(col[2] - 1f) < 0.02f && Math.Abs(col[3] - 1f) < 0.02f))
        {
            g.DrawImage(bmp, dst);
            return;
        }
        if (col[3] <= 0.02f) return;
        using (var ia = new ImageAttributes())
        {
            var cm = new ColorMatrix(new float[][] {
                new float[] { col[0], 0, 0, 0, 0 },
                new float[] { 0, col[1], 0, 0, 0 },
                new float[] { 0, 0, col[2], 0, 0 },
                new float[] { 0, 0, 0, col[3], 0 },
                new float[] { 0, 0, 0, 0, 1 }
            });
            ia.SetColorMatrix(cm);
            var pts = new PointF[] { new PointF(dst.Left, dst.Top), new PointF(dst.Right, dst.Top), new PointF(dst.Left, dst.Bottom) };
            g.DrawImage(bmp, pts, new RectangleF(0, 0, bmp.Width, bmp.Height), GraphicsUnit.Pixel, ia);
        }
    }

    static void ExportMap(GameObject rootGo, MapJob job, int idx)
    {
        var layers = new List<LayerData>();
        var objSprites = new List<ObjectSpriteEntry>();
        CollectAll(rootGo, "", 0, 0, 1, 1, 2f, 2f, layers, objSprites);
        if (layers.Count == 0) { Console.WriteLine("SKIP (no layers): " + job.mapName); return; }

        var sortedLayers = layers.Select((l, i) => new { l, i })
                                 .OrderBy(a => a.l.sortingLayer)
                                 .ThenBy(a => a.l.sortingOrder)
                                 .ThenBy(a => a.i)
                                 .Select(a => a.l).ToList();

        // Compute EXACT world bounding box from all valid non-tree Tilemap tiles!
        float minWX = float.MaxValue, maxWX = float.MinValue, minWY = float.MaxValue, maxWY = float.MinValue;
        float refPPU = 16f;
        int validTiles = 0;

        foreach (var l in sortedLayers)
        {
            if (job.skipTrees && l.sortingLayer >= 3) continue;
            foreach (var t in l.tiles)
            {
                Sprite sp = t.animFrame0 ?? (t.spriteIdx < l.sprites.Count ? l.sprites[(int)t.spriteIdx] : null);
                if (sp == null || IsSolidDebugTile(sp)) continue;
                if (job.skipTrees && IsTreeSprite(sp)) continue;
                float ppu = sp.m_PixelsToUnits > 1f ? sp.m_PixelsToUnits : 16f;
                if (validTiles == 0) refPPU = ppu;

                float matTx = 0, matTy = 0;
                if (t.matrixIdx < l.matrices.Count) { matTx = l.matrices[(int)t.matrixIdx][3]; matTy = l.matrices[(int)t.matrixIdx][7]; }
                float wx = t.x * l.cellW + l.tileAnchorX * l.cellW + matTx + l.offX;
                float wy = t.y * l.cellH + l.tileAnchorY * l.cellH + matTy + l.offY;
                float sw = sp.m_Rect.width / ppu;
                float sh = sp.m_Rect.height / ppu;
                float x0 = wx - sp.m_Pivot.X * sw;
                float y0 = wy - sp.m_Pivot.Y * sh;
                if (x0 < minWX) minWX = x0;
                if (x0 + sw > maxWX) maxWX = x0 + sw;
                if (y0 < minWY) minWY = y0;
                if (y0 + sh > maxWY) maxWY = y0 + sh;
                validTiles++;
            }
        }
        if (validTiles < 10) { Console.WriteLine("SKIP (few tiles): " + job.mapName); return; }

        // Native pixels per Unity unit: for PPU=16 -> 16 px/unit (so 32x32 sprite = 2 units = 32px!)
        float pxPerUnit = refPPU;
        int fullW = (int)Math.Ceiling((maxWX - minWX) * pxPerUnit);
        int fullH = (int)Math.Ceiling((maxWY - minWY) * pxPerUnit);
        if (fullW <= 0 || fullH <= 0) return;

        // Guard against extreme canvas (> 6144px): scale cleanly to <= 3072px while keeping crisp nearest-neighbor!
        float renderScale = 1f;
        int maxDim = Math.Max(fullW, fullH);
        if (maxDim > 3840) renderScale = 3840f / maxDim;
        int imgW = Math.Max(32, (int)Math.Round(fullW * renderScale));
        int imgH = Math.Max(32, (int)Math.Round(fullH * renderScale));
        float effPxPerUnit = pxPerUnit * renderScale;

        using (var canvas = new Bitmap(imgW, imgH, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(canvas))
        {
            g.InterpolationMode = renderScale < 0.99f ? InterpolationMode.HighQualityBicubic : InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.Clear(System.Drawing.Color.FromArgb(14, 14, 22));

            var allOrders = sortedLayers.Select(l => Tuple.Create(l.sortingLayer, l.sortingOrder))
                .Concat(objSprites.Select(o => Tuple.Create(o.sortingLayer, o.sortingOrder)))
                .Distinct()
                .OrderBy(k => k.Item1).ThenBy(k => k.Item2)
                .ToList();

            foreach (var ord in allOrders)
            {
                if (job.skipTrees && ord.Item1 >= 3) continue;

                foreach (var l in sortedLayers.Where(x => x.sortingLayer == ord.Item1 && x.sortingOrder == ord.Item2))
                {
                    foreach (var t in l.tiles)
                    {
                        Sprite sp = t.animFrame0 ?? (t.spriteIdx < l.sprites.Count ? l.sprites[(int)t.spriteIdx] : null);
                        if (sp == null || IsSolidDebugTile(sp)) continue;
                        if (job.skipTrees && IsTreeSprite(sp)) continue;

                        Bitmap bmp = job.use01A ? Get01ASpriteBitmap(sp) : ExtractRawSpriteBitmap(sp);
                        if (bmp == null) continue;

                        float matTx = 0, matTy = 0, matSx = 1, matSy = 1;
                        if (t.matrixIdx < l.matrices.Count)
                        {
                            var m = l.matrices[(int)t.matrixIdx];
                            matSx = m[0]; matSy = m[5]; matTx = m[3]; matTy = m[7];
                        }
                        float[] col = (t.colorIdx < l.colors.Count) ? l.colors[t.colorIdx] : null;
                        float ppu = sp.m_PixelsToUnits > 1f ? sp.m_PixelsToUnits : refPPU;

                        float wx = t.x * l.cellW + l.tileAnchorX * l.cellW + matTx + l.offX;
                        float wy = t.y * l.cellH + l.tileAnchorY * l.cellH + matTy + l.offY;
                        float sw = bmp.Width / ppu;
                        float sh = bmp.Height / ppu;
                        float blX = wx - sp.m_Pivot.X * sw;
                        float topY = wy + (1f - sp.m_Pivot.Y) * sh;

                        float dx = (blX - minWX) * effPxPerUnit;
                        float dy = (maxWY - topY) * effPxPerUnit;
                        float dw = sw * effPxPerUnit;
                        float dh = sh * effPxPerUnit;

                        if (matSx < 0 || matSy < 0)
                        {
                            var st = g.Save();
                            float cx = (wx - minWX) * effPxPerUnit;
                            float cy = (maxWY - wy) * effPxPerUnit;
                            g.TranslateTransform(cx, cy);
                            g.ScaleTransform(matSx < 0 ? -1 : 1, matSy < 0 ? -1 : 1);
                            g.TranslateTransform(-cx, -cy);
                            DrawImageWithColor(g, bmp, new RectangleF(dx, dy, dw, dh), col);
                            g.Restore(st);
                        }
                        else
                        {
                            DrawImageWithColor(g, bmp, new RectangleF(dx, dy, dw, dh), col);
                        }
                    }
                }

                // Draw ObjectLayer SpriteRenderers at this (sortingLayer, sortingOrder) Y-sorted top-to-bottom!
                foreach (var obj in objSprites.Where(o => o.sortingLayer == ord.Item1 && o.sortingOrder == ord.Item2).OrderByDescending(o => o.wy))
                {
                    if (job.skipTrees && IsTreeSprite(obj.sprite)) continue;
                    Bitmap bmp = job.use01A ? Get01ASpriteBitmap(obj.sprite) : ExtractRawSpriteBitmap(obj.sprite);
                    if (bmp == null) continue;

                    float ppu = obj.sprite.m_PixelsToUnits > 1f ? obj.sprite.m_PixelsToUnits : refPPU;
                    float sw = bmp.Width / ppu;
                    float sh = bmp.Height / ppu;
                    float blX = obj.wx - obj.sprite.m_Pivot.X * sw;
                    float topY = obj.wy + (1f - obj.sprite.m_Pivot.Y) * sh;

                    float dx = (blX - minWX) * effPxPerUnit;
                    float dy = (maxWY - topY) * effPxPerUnit;
                    float dw = sw * effPxPerUnit;
                    float dh = sh * effPxPerUnit;

                    if (dx + dw < -16 || dx > imgW + 16 || dy + dh < -16 || dy > imgH + 16) continue;

                    if (obj.sx < 0 || obj.sy < 0)
                    {
                        var st = g.Save();
                        float cx = (obj.wx - minWX) * effPxPerUnit;
                        float cy = (maxWY - obj.wy) * effPxPerUnit;
                        g.TranslateTransform(cx, cy);
                        g.ScaleTransform(obj.sx < 0 ? -1 : 1, obj.sy < 0 ? -1 : 1);
                        g.TranslateTransform(-cx, -cy);
                        g.DrawImage(bmp, new RectangleF(dx, dy, dw, dh));
                        g.Restore(st);
                    }
                    else
                    {
                        g.DrawImage(bmp, new RectangleF(dx, dy, dw, dh));
                    }
                }
            }

            // Auto-trim uniform solid dark void borders (e.g. giant empty purple margins in trothsCave2F & trothsCaveB1)
            Bitmap finalBmp = canvas;
            bool ownFinal = false;
            if (job.group == "C")
            {
                var bg = canvas.GetPixel(0, 0);
                int minX = imgW, maxX = -1, minY = imgH, maxY = -1;
                var rect = new Rectangle(0, 0, imgW, imgH);
                var bd = canvas.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                int stride = Math.Abs(bd.Stride);
                byte[] buf = new byte[stride * imgH];
                System.Runtime.InteropServices.Marshal.Copy(bd.Scan0, buf, 0, buf.Length);
                canvas.UnlockBits(bd);
                for (int y = 0; y < imgH; y++)
                {
                    int rowOff = y * stride;
                    for (int x = 0; x < imgW; x++)
                    {
                        int off = rowOff + x * 4;
                        if (Math.Abs(buf[off] - bg.B) > 10 || Math.Abs(buf[off + 1] - bg.G) > 10 || Math.Abs(buf[off + 2] - bg.R) > 10)
                        {
                            if (x < minX) minX = x;
                            if (x > maxX) maxX = x;
                            if (y < minY) minY = y;
                            if (y > maxY) maxY = y;
                        }
                    }
                }
                if (maxX > minX + 64 && maxY > minY + 64)
                {
                    int pad = 32;
                    int cx0 = Math.Max(0, minX - pad), cy0 = Math.Max(0, minY - pad);
                    int cx1 = Math.Min(imgW, maxX + pad), cy1 = Math.Min(imgH, maxY + pad);
                    int cw = cx1 - cx0, ch = cy1 - cy0;
                    if (cw < imgW - 80 || ch < imgH - 80)
                    {
                        finalBmp = new Bitmap(cw, ch, PixelFormat.Format32bppArgb);
                        ownFinal = true;
                        using (var cg = Graphics.FromImage(finalBmp))
                        {
                            cg.CompositingMode = CompositingMode.SourceCopy;
                            cg.DrawImage(canvas, new Rectangle(0, 0, cw, ch), new Rectangle(cx0, cy0, cw, ch), GraphicsUnit.Pixel);
                        }
                    }
                }
            }

            string safeName = job.mapName.Replace(' ', '_');
            string fn = string.Format("MAP_{0}_{1:D2}_{2}.png", job.group, idx, safeName);
            string fullOut = Path.Combine(OutDir, fn);
            finalBmp.Save(fullOut, System.Drawing.Imaging.ImageFormat.Png);

            int fw = finalBmp.Width, fh = finalBmp.Height;
            int artMax = 2048;
            if (fw > artMax || fh > artMax)
            {
                float s = (float)artMax / Math.Max(fw, fh);
                int aw = (int)Math.Round(fw * s), ah = (int)Math.Round(fh * s);
                using (var small = new Bitmap(aw, ah, PixelFormat.Format32bppArgb))
                using (var sg = Graphics.FromImage(small))
                {
                    sg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    sg.DrawImage(finalBmp, new Rectangle(0, 0, aw, ah));
                    small.Save(Path.Combine(ArtDir, fn), System.Drawing.Imaging.ImageFormat.Png);
                }
            }
            else if (Math.Max(fw, fh) < 960)
            {
                // Crisp integer nearest-neighbor upscale (2x or 3x) so compact 16px/tile pixel-art maps render RAZOR-SHARP without browser blur!
                int mult = Math.Max(fw, fh) < 520 ? 3 : 2;
                int aw = fw * mult, ah = fh * mult;
                using (var crisp = new Bitmap(aw, ah, PixelFormat.Format32bppArgb))
                using (var sg = Graphics.FromImage(crisp))
                {
                    sg.InterpolationMode = InterpolationMode.NearestNeighbor;
                    sg.PixelOffsetMode = PixelOffsetMode.Half;
                    sg.DrawImage(finalBmp, new Rectangle(0, 0, aw, ah));
                    crisp.Save(Path.Combine(ArtDir, fn), System.Drawing.Imaging.ImageFormat.Png);
                }
            }
            else
            {
                finalBmp.Save(Path.Combine(ArtDir, fn), System.Drawing.Imaging.ImageFormat.Png);
            }

            if (ownFinal) finalBmp.Dispose();

            Console.WriteLine(string.Format("OK [{0}] {1,-28} layers={2,2} objs={3,3} -> {4} ({5}x{6} px)",
                job.group, job.mapName, sortedLayers.Count, objSprites.Count, fn, fw, fh));
        }
    }

    public static void Main(string[] args)
    {
        var filter = (args != null && args.Length > 0) ? new HashSet<string>(args, StringComparer.OrdinalIgnoreCase) : null;
        Directory.CreateDirectory(OutDir);
        Logger.Default = new ConsoleLogger();
        var am = new AssetsManager();
        am.LoadFilesAndFolders(new string[] { Path.Combine(GameDataDir, "resources.assets") });
        var af = am.AssetsFileList[0];

        byId = new Dictionary<long, AssetStudio.Object>();
        var rootByName = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
        foreach (var o in af.Objects) byId[o.m_PathID] = o;
        foreach (var o in af.Objects)
        {
            var go = o as GameObject;
            if (go == null) continue;
            Transform tr = null;
            foreach (var p in go.m_Components)
            {
                AssetStudio.Object c;
                if (byId.TryGetValue(p.m_PathID, out c) && c is Transform) { tr = (Transform)c; break; }
            }
            if (tr != null && tr.m_Father.m_PathID == 0 && !rootByName.ContainsKey(go.m_Name))
                rootByName[go.m_Name] = go;
        }

        // Load 01A tilesets & prop matcher
        string tiles01A = Path.Combine(Pack01ADir, "01_Tiles");
        foreach (var sn in new[] { "wildernessTilesCliffs", "wildernessTilesCliffsGrass", "wildernessTilesCliffsWater", "wildernessTilesGrass", "wildernessTilesBridge", "wildernessTilesFlowers" })
        {
            string p = Path.Combine(tiles01A, sn + ".png");
            if (File.Exists(p)) pack01ASheets[sn] = new Bitmap(p);
        }
        foreach (var sub in new[] { "03_Bridges", "04_Rocks_And_Cliffs", "05_Plants_Flowers_Mushrooms" })
        {
            string d = Path.Combine(Pack01ADir, sub);
            if (!Directory.Exists(d)) continue;
            foreach (var f in Directory.GetFiles(d, "*.png"))
            {
                string fn = Path.GetFileName(f);
                string rawF = Path.Combine(RawWildDir, "Objects", fn);
                if (File.Exists(rawF)) propMatcher.Add(Tuple.Create(fn, new Bitmap(rawF), new Bitmap(f)));
            }
        }
        Console.WriteLine("Loaded 01A sheets=" + pack01ASheets.Count + " propPairs=" + propMatcher.Count);

        int idx = 0;
        foreach (var job in Jobs)
        {
            idx++;
            if (filter != null && !filter.Contains(job.mapName)) continue;
            GameObject rootGo;
            if (!rootByName.TryGetValue(job.mapName, out rootGo))
            {
                Console.WriteLine("MISSING: " + job.mapName);
                continue;
            }
            ExportMap(rootGo, job, idx);
        }
        Console.WriteLine("DONE_ALL_FORGE_MAPS_PERFECT");
    }
}
