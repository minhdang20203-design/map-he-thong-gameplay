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
    static readonly string Pack01ADir  = @"C:\Users\JARVIS\.gemini\antigravity\scratch\RenderMap\RenderMap\ArtSource\CleanSlate_V2\Pack_Overworld_01A_32px";
    static readonly string RawWildDir  = @"C:\Users\JARVIS\.gemini\antigravity\scratch\RenderMap\RenderMap\ArtSource\ExternalPack_Raw\01_Tilesets\01_Tilesets\Wilderness";
    static readonly string ArtDir      = @"C:\Users\JARVIS\.gemini\antigravity\brain\4ead2f35-c5c4-490e-80e9-ad3b6391e4d3";
    static readonly string OutDir      = @"C:\Users\JARVIS\.gemini\antigravity\brain\4ead2f35-c5c4-490e-80e9-ad3b6391e4d3\scratch\all_original_maps_01A";

    static Dictionary<long, AssetStudio.Object> byId;
    static Dictionary<long, Bitmap> rawTexCache = new Dictionary<long, Bitmap>();
    static Dictionary<string, Bitmap> pack01ASheets = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
    static Dictionary<string, int> sheetCols = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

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

    static bool TryParseSpriteCoord(string sname, out string sheet, out int col, out int row)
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

    static bool IsDecorOrTreeLayer(string path)
    {
        string p = path.ToLowerInvariant();
        if (p.Contains("above") || p.Contains("decor") || p.Contains("objects") || p.Contains("rockshadow") || p.Contains("dandilion") || p.Contains("dandelion") || p.Contains("flora"))
            return true;
        return false;
    }

    static Bitmap GetRawTexture(Texture2D tex)
    {
        if (tex == null) return null;
        Bitmap bmp;
        if (rawTexCache.TryGetValue(tex.m_PathID, out bmp)) return bmp;
        using (var ms = tex.ConvertToStream(AssetStudio.ImageFormat.Png, true))
        {
            if (ms != null) { ms.Position = 0; using (var tmp = new Bitmap(ms)) bmp = new Bitmap(tmp); }
        }
        rawTexCache[tex.m_PathID] = bmp;
        return bmp;
    }

    static void Main()
    {
        Directory.CreateDirectory(OutDir);
        Logger.Default = new ConsoleLogger();
        var am = new AssetsManager();
        am.LoadFilesAndFolders(new string[] { Path.Combine(GameDataDir, "resources.assets") });
        var af = am.AssetsFileList[0];
        byId = new Dictionary<long, AssetStudio.Object>();
        var rootGos = new List<GameObject>();

        foreach (var o in af.Objects) byId[o.m_PathID] = o;
        foreach (var o in af.Objects)
        {
            var go = o as GameObject;
            if (go == null) continue;
            // Top-level prefab roots have Transform with m_Father.m_PathID == 0
            Transform tr = null;
            foreach (var p in go.m_Components)
            {
                AssetStudio.Object c;
                if (byId.TryGetValue(p.m_PathID, out c) && c is Transform) { tr = (Transform)c; break; }
            }
            if (tr != null && tr.m_Father.m_PathID == 0) rootGos.Add(go);
        }

        // Load 01A tilesets
        string tiles01A = Path.Combine(Pack01ADir, "01_Tiles");
        foreach (var sn in new[] { "wildernessTilesCliffs", "wildernessTilesCliffsGrass", "wildernessTilesCliffsWater", "wildernessTilesGrass", "wildernessTilesBridge", "wildernessTilesFlowers" })
        {
            string p = Path.Combine(tiles01A, sn + ".png");
            if (File.Exists(p))
            {
                var b = new Bitmap(p);
                pack01ASheets[sn] = b;
                sheetCols[sn] = b.Width / 32;
            }
        }

        // Scan EVERY root GameObject with >= 4 Tilemaps!
        var catalog = new List<string>();
        int exportedCount = 0;

        foreach (var go in rootGos.OrderBy(g => g.m_Name))
        {
            var layers = new List<LayerData>();
            CollectLayers(go, "", 0, 0, layers);
            if (layers.Count < 4) continue;

            // Count tiles matching wilderness 01A tilesets vs total
            int wildTiles = 0, totalTiles = 0;
            int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
            foreach (var l in layers)
            {
                if (l.sortingLayer >= 3 || IsDecorOrTreeLayer(l.path)) continue;
                foreach (var t in l.tiles)
                {
                    Sprite sp = t.animFrame0 ?? (t.spriteIdx < l.sprites.Count ? l.sprites[(int)t.spriteIdx] : null);
                    if (sp == null) continue;
                    totalTiles++;
                    string sh; int c, r;
                    if (TryParseSpriteCoord(sp.m_Name, out sh, out c, out r))
                    {
                        wildTiles++;
                        if (t.x < minX) minX = t.x; if (t.x > maxX) maxX = t.x;
                        if (t.y < minY) minY = t.y; if (t.y > maxY) maxY = t.y;
                    }
                }
            }

            string info = string.Format("{0,-34} | PathID={1,8} | layers={2,2} | wildTiles={3,6}/{4,6} | bounds={5}x{6}",
                go.m_Name, go.m_PathID, layers.Count, wildTiles, totalTiles,
                wildTiles > 0 ? (maxX - minX + 1) : 0, wildTiles > 0 ? (maxY - minY + 1) : 0);
            catalog.Add(info);
            Console.WriteLine(info);

            // Render EVERY wilderness map that has >= 150 wilderness terrain tiles!
            if (wildTiles >= 150 && maxX >= minX && maxY >= minY)
            {
                int wTiles = maxX - minX + 1;
                int hTiles = maxY - minY + 1;
                if (wTiles > 200 || hTiles > 200) continue;

                var sorted = layers.Select((l, idx) => new { l, idx })
                                   .OrderBy(a => a.l.sortingLayer)
                                   .ThenBy(a => a.l.sortingOrder)
                                   .ThenBy(a => a.idx)
                                   .Select(a => a.l).ToList();

                // Exact Grid cellSize = (2, 2), PPU = 16 -> 32px/tile, using exact row-major Matrix4x4f tx=m[3], ty=m[7]!
                const float pxPerUnit = 16f, cellW = 2f, cellH = 2f;
                float originWX = minX * cellW;
                float topWY = (maxY + 1) * cellH - 2f;

                using (var canvas = new Bitmap(wTiles * 32, hTiles * 32, PixelFormat.Format32bppArgb))
                using (var g = Graphics.FromImage(canvas))
                {
                    g.InterpolationMode = InterpolationMode.NearestNeighbor;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.Clear(System.Drawing.Color.FromArgb(18, 14, 26));

                    foreach (var l in sorted)
                    {
                        if (l.sortingLayer >= 3 || IsDecorOrTreeLayer(l.path)) continue;
                        foreach (var t in l.tiles)
                        {
                            Sprite sp = t.animFrame0 ?? (t.spriteIdx < l.sprites.Count ? l.sprites[(int)t.spriteIdx] : null);
                            if (sp == null) continue;
                            string sh; int c, r;
                            if (!TryParseSpriteCoord(sp.m_Name, out sh, out c, out r)) continue;
                            var srcBmp = pack01ASheets[sh];

                            float matTx = 0, matTy = 0, matSx = 1, matSy = 1;
                            if (t.matrixIdx < l.matrices.Count)
                            {
                                var m = l.matrices[(int)t.matrixIdx];
                                matSx = m[0]; matSy = m[5]; matTx = m[3]; matTy = m[7];
                            }

                            float wx = t.x * cellW + l.tileAnchorX * cellW + matTx + l.offX;
                            float wy = t.y * cellH + l.tileAnchorY * cellH + matTy + l.offY;
                            float sprW_u = 32f / sp.m_PixelsToUnits;
                            float sprH_u = 32f / sp.m_PixelsToUnits;
                            float blX_u = wx - sp.m_Pivot.X * sprW_u;
                            float topY_u = wy + (1f - sp.m_Pivot.Y) * sprH_u;

                            float dx = (blX_u - originWX) * pxPerUnit;
                            float dy = (topWY - topY_u) * pxPerUnit;
                            float dw = sprW_u * pxPerUnit;
                            float dh = sprH_u * pxPerUnit;

                            if (matSx < 0 || matSy < 0)
                            {
                                var st = g.Save();
                                float cx = (wx - originWX) * pxPerUnit;
                                float cy = (topWY - wy) * pxPerUnit;
                                g.TranslateTransform(cx, cy);
                                g.ScaleTransform(matSx < 0 ? -1 : 1, matSy < 0 ? -1 : 1);
                                g.TranslateTransform(-cx, -cy);
                                g.DrawImage(srcBmp, new RectangleF(dx, dy, dw, dh), new Rectangle(c * 32, r * 32, 32, 32), GraphicsUnit.Pixel);
                                g.Restore(st);
                            }
                            else
                            {
                                g.DrawImage(srcBmp, new RectangleF(dx, dy, dw, dh), new Rectangle(c * 32, r * 32, 32, 32), GraphicsUnit.Pixel);
                            }
                        }
                    }

                    string outName = string.Format("ORIG_01A_{0:D2}_{1}_{2}x{3}.png", ++exportedCount, go.m_Name, wTiles, hTiles);
                    canvas.Save(Path.Combine(OutDir, outName), System.Drawing.Imaging.ImageFormat.Png);
                    canvas.Save(Path.Combine(ArtDir, outName), System.Drawing.Imaging.ImageFormat.Png);
                    Console.WriteLine("  -> SAVED " + outName);
                }
            }
        }

        File.WriteAllLines(Path.Combine(OutDir, "all_game_maps_catalog.txt"), catalog);
        Console.WriteLine("DONE_ALL_WILDERNESS_EXPORT count=" + exportedCount);
    }
}
