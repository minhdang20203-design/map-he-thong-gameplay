using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using AssetStudio;

public class DummyLogger : ILogger { public void Log(LoggerEvent e, string m, bool i) { } }

public static class Program
{
    static readonly string FallbackPackDir = @"C:\Users\JARVIS\.gemini\antigravity\scratch\RenderMap_Unity6\Assets\_Project\Art\Tilesets\Overworld_01A_32px\01_Tiles";
    static readonly string GameDataDir = @"C:\Program Files (x86)\Steam\steamapps\common\Forge of the Fae Demo\Forge of the Fae_Data";
    static readonly string OutDir = @"C:\Users\JARVIS\.gemini\antigravity\brain\4ead2f35-c5c4-490e-80e9-ad3b6391e4d3\scratch\grammar_study";

    class RawTile { public int x, y; public uint si; }
    static Dictionary<long, AssetStudio.Object> byId = new Dictionary<long, AssetStudio.Object>();

    static void SaveLabeledAtlas(string srcFile, string outFile)
    {
        using (var raw = new Bitmap(srcFile))
        {
            int cols = raw.Width / 32, rows = raw.Height / 32;
            int scale = 2, ts = 32 * scale;
            using (var bmp = new Bitmap(cols * ts, rows * ts, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            using (var pen = new Pen(System.Drawing.Color.FromArgb(130, 255, 255, 0), 1))
            using (var fnt = new System.Drawing.Font("Consolas", 9, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var bgBr = new SolidBrush(System.Drawing.Color.FromArgb(175, 0, 0, 0)))
            using (var fgBr = new SolidBrush(System.Drawing.Color.FromArgb(255, 255, 240, 120)))
            {
                g.Clear(System.Drawing.Color.FromArgb(28, 32, 42));
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                g.DrawImage(raw, new Rectangle(0, 0, cols * ts, rows * ts), new Rectangle(0, 0, raw.Width, raw.Height), GraphicsUnit.Pixel);
                for (int r = 0; r < rows; r++)
                    for (int c = 0; c < cols; c++)
                    {
                        bool hasPx = false;
                        for (int dy = 0; dy < 32 && !hasPx; dy += 2)
                            for (int dx = 0; dx < 32; dx += 2)
                                if (raw.GetPixel(c * 32 + dx, r * 32 + dy).A > 16) { hasPx = true; break; }
                        if (!hasPx) continue;
                        g.DrawRectangle(pen, c * ts, r * ts, ts, ts);
                        string lbl = c + "," + r;
                        g.FillRectangle(bgBr, c * ts + 1, r * ts + 1, 31, 12);
                        g.DrawString(lbl, fnt, fgBr, c * ts + 1, r * ts + 1);
                    }
                bmp.Save(outFile, System.Drawing.Imaging.ImageFormat.Png);
            }
        }
    }

    static bool ParseTM(AssetStudio.Object tmObj, out List<RawTile> tiles, out List<Sprite> sprites)
    {
        tiles = null; sprites = null;
        var r = tmObj.reader; long endPos = r.byteStart + tmObj.byteSize;
        foreach (int animTail in new[] { 12, 8, 16 })
        {
            try
            {
                r.Reset(); r.ReadInt32(); r.ReadInt64(); r.ReadByte(); r.AlignStream();
                int tc = r.ReadInt32(); if (tc < 0 || tc > 500000) return false;
                var tl = new List<RawTile>(tc);
                for (int i = 0; i < tc; i++)
                {
                    int x = r.ReadInt32(), y = r.ReadInt32(); r.ReadInt32();
                    r.ReadUInt32(); uint si = r.ReadUInt32(); r.ReadUInt32();
                    r.ReadUInt16(); r.ReadUInt16(); r.ReadUInt32();
                    tl.Add(new RawTile { x = x, y = y, si = si });
                }
                int ac = r.ReadInt32(); if (ac < 0 || ac > 100000) continue;
                bool ok = true;
                for (int i = 0; i < ac; i++)
                {
                    r.ReadInt32(); r.ReadInt32(); r.ReadInt32(); int sc = r.ReadInt32();
                    if (sc < 0 || sc > 512 || r.Position + sc * 12 + animTail > endPos) { ok = false; break; }
                    r.Position += sc * 12 + animTail;
                }
                if (!ok) continue;
                int asc = r.ReadInt32(); r.Position += asc * 16;
                int spc = r.ReadInt32();
                var sp = new List<Sprite>(spc);
                for (int i = 0; i < spc; i++) { r.ReadUInt32(); r.ReadInt32(); long pid = r.ReadInt64(); AssetStudio.Object o; sp.Add((pid != 0 && byId.TryGetValue(pid, out o)) ? o as Sprite : null); }
                tiles = tl; sprites = sp;
                return true;
            }
            catch { }
        }
        return false;
    }

    static void DumpLayerGrid(StringBuilder sb, string title, Dictionary<Tuple<int, int>, string> grid, int pad = 9)
    {
        if (grid == null || grid.Count == 0) return;
        // Filter out pure interior fill (2,2)/(3,2)/(2,3)/(3,3) when finding interesting bounds, or keep full bounds
        var nonFill = grid.Where(kv => !kv.Value.Contains("(2,2)") && !kv.Value.Contains("(3,2)") && !kv.Value.Contains("(2,3)") && !kv.Value.Contains("(3,3)")).ToList();
        if (nonFill.Count == 0) return;
        int minX = nonFill.Min(k => k.Key.Item1), maxX = nonFill.Max(k => k.Key.Item1);
        int minY = nonFill.Min(k => k.Key.Item2), maxY = nonFill.Max(k => k.Key.Item2);
        sb.AppendLine("=== " + title + string.Format(" [x={0}..{1}, y={2}..{3}] ===", minX, maxX, minY, maxY));
        var hdr = new StringBuilder("      ");
        for (int x = minX; x <= maxX; x++) hdr.Append(string.Format("{0," + pad + "}", x));
        sb.AppendLine(hdr.ToString());
        for (int y = maxY; y >= minY; y--)
        {
            var line = new StringBuilder(string.Format("y={0,3}:", y));
            bool any = false;
            for (int x = minX; x <= maxX; x++)
            {
                string v;
                if (grid.TryGetValue(Tuple.Create(x, y), out v))
                {
                    if (v == "CD(2,2)" || v == "CD(3,2)" || v == "CD(2,3)" || v == "CD(3,3)") v = "##";
                    else if (v == "CG(2,2)" || v == "CG(3,2)" || v == "CG(2,3)" || v == "CG(3,3)") v = "GG";
                    else any = true;
                }
                else v = ".";
                line.Append(string.Format("{0," + pad + "}", v));
            }
            if (any) sb.AppendLine(line.ToString());
        }
    }

    static void DumpMap(StringBuilder sb, GameObject root, Dictionary<string, int> colsBySheet)
    {
        var layers = new Dictionary<string, Dictionary<Tuple<int, int>, string>>();
        Action<GameObject, string, float, float> Walk = null;
        Walk = (go, path, ox, oy) =>
        {
            string cur = string.IsNullOrEmpty(path) ? go.m_Name : path + "/" + go.m_Name;
            Transform tr = null; AssetStudio.Object tm = null;
            foreach (var p in go.m_Components) { AssetStudio.Object c; if (byId.TryGetValue(p.m_PathID, out c)) { if (c is Transform) tr = (Transform)c; else if (c.type == ClassIDType.Tilemap) tm = c; } }
            float nx = ox + (tr != null ? tr.m_LocalPosition.X : 0), ny = oy + (tr != null ? tr.m_LocalPosition.Y : 0);
            if (tm != null && cur.IndexOf("Cliff", StringComparison.OrdinalIgnoreCase) >= 0 && cur.IndexOf("Collision", StringComparison.OrdinalIgnoreCase) < 0)
            {
                List<RawTile> tl; List<Sprite> sp;
                if (ParseTM(tm, out tl, out sp) && tl.Count > 0)
                {
                    var dict = new Dictionary<Tuple<int, int>, string>();
                    foreach (var t in tl)
                    {
                        if (t.si >= sp.Count || sp[(int)t.si] == null) continue;
                        string sn = sp[(int)t.si].m_Name;
                        string tag = sn;
                        foreach (var kv in colsBySheet)
                        {
                            string pref = "Sprite_" + kv.Key + "_";
                            if (sn.StartsWith(pref, StringComparison.OrdinalIgnoreCase))
                            {
                                int idx;
                                if (int.TryParse(sn.Substring(pref.Length), out idx) && idx >= 1)
                                {
                                    int c = (idx - 1) % kv.Value, r = (idx - 1) / kv.Value;
                                    string sh = kv.Key == "wildernessTilesCliffsGrass" ? "CG" : (kv.Key == "wildernessTilesCliffs" ? "CD" : "CW");
                                    tag = sh + "(" + c + "," + r + ")";
                                }
                            }
                        }
                        int gx = (int)Math.Round(t.x + nx / 2f), gy = (int)Math.Round(t.y + ny / 2f);
                        dict[Tuple.Create(gx, gy)] = tag;
                    }
                    layers[cur] = dict;
                }
            }
            if (tr != null && tr.m_Children != null)
                foreach (var cp in tr.m_Children)
                {
                    AssetStudio.Object ct; if (byId.TryGetValue(cp.m_PathID, out ct) && ct is Transform)
                    { AssetStudio.Object cg; if (byId.TryGetValue(((Transform)ct).m_GameObject.m_PathID, out cg) && cg is GameObject) Walk((GameObject)cg, cur, nx, ny); }
                }
        };
        Walk(root, "", 0, 0);
        foreach (var kv in layers)
            DumpLayerGrid(sb, kv.Key, kv.Value, 10);
    }

    public static void Main()
    {
        Logger.Default = new DummyLogger();
        Directory.CreateDirectory(OutDir);
        SaveLabeledAtlas(Path.Combine(FallbackPackDir, "wildernessTilesCliffs.png"), Path.Combine(OutDir, "ATLAS_Cliffs_Grid.png"));

        var colsBySheet = new Dictionary<string, int>();
        foreach (var sn in new[] { "wildernessTilesCliffs", "wildernessTilesCliffsGrass", "wildernessTilesCliffsWater" })
            using (var b = new Bitmap(Path.Combine(FallbackPackDir, sn + ".png"))) colsBySheet[sn] = b.Width / 32;

        var am = new AssetsManager();
        am.LoadFilesAndFolders(new[] { Path.Combine(GameDataDir, "resources.assets") });
        foreach (var o in am.AssetsFileList[0].Objects) byId[o.m_PathID] = o;

        var mapRoots = new List<GameObject>();
        foreach (var o in am.AssetsFileList[0].Objects)
        {
            var go = o as GameObject; if (go == null) continue;
            Transform tr = null;
            foreach (var p in go.m_Components) { AssetStudio.Object c; if (byId.TryGetValue(p.m_PathID, out c) && c is Transform) { tr = (Transform)c; break; } }
            if (tr != null && tr.m_Father.m_PathID == 0 && tr.m_Children != null && tr.m_Children.Count > 0)
            {
                if (go.m_Name.IndexOf("forest", StringComparison.OrdinalIgnoreCase) >= 0 || go.m_Name.IndexOf("wild", StringComparison.OrdinalIgnoreCase) >= 0 || go.m_Name.IndexOf("cave", StringComparison.OrdinalIgnoreCase) >= 0 || go.m_Name.IndexOf("lake", StringComparison.OrdinalIgnoreCase) >= 0 || go.m_Name.IndexOf("glen", StringComparison.OrdinalIgnoreCase) >= 0 || go.m_Name.IndexOf("farm", StringComparison.OrdinalIgnoreCase) >= 0)
                    mapRoots.Add(go);
            }
        }
        Console.WriteLine("DISCOVERED ROOT PREFABS: " + string.Join(", ", mapRoots.Select(m => m.m_Name).Distinct()));

        var sb = new StringBuilder();
        foreach (var m in mapRoots)
        {
            if (m.m_Name == "forestPathShadyGlenSecret" || m.m_Name == "forestPathRiverBend" || m.m_Name == "forestPathRiverCrossing")
                DumpMap(sb, m, colsBySheet);
        }
        string outTxt = Path.Combine(OutDir, "exact_secret_tall_cliffs_2d.txt");
        File.WriteAllText(outTxt, sb.ToString());
        Console.WriteLine("SAVED " + outTxt + " (" + sb.Length + " chars)");
    }
}
