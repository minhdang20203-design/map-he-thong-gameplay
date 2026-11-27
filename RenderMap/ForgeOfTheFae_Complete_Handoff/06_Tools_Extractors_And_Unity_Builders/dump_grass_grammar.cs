using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using AssetStudio;

public class DummyLogger : ILogger { public void Log(LoggerEvent e, string m, bool i) { } }

public static class Program
{
    static readonly string FallbackPackDir = @"C:\Users\JARVIS\.gemini\antigravity\brain\4ead2f35-c5c4-490e-80e9-ad3b6391e4d3\scratch\backup_original_01A";
    static readonly string GameDataDir = @"C:\Program Files (x86)\Steam\steamapps\common\Forge of the Fae Demo\Forge of the Fae_Data";
    static readonly string OutDir = @"C:\Users\JARVIS\.gemini\antigravity\brain\4ead2f35-c5c4-490e-80e9-ad3b6391e4d3\scratch\grammar_study";
    class RawTile { public int x, y; public uint si; }
    static Dictionary<long, AssetStudio.Object> byId = new Dictionary<long, AssetStudio.Object>();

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
                for (int i = 0; i < tc; i++) { int x = r.ReadInt32(), y = r.ReadInt32(); r.ReadInt32(); r.ReadUInt32(); uint si = r.ReadUInt32(); r.ReadUInt32(); r.ReadUInt16(); r.ReadUInt16(); r.ReadUInt32(); tl.Add(new RawTile { x = x, y = y, si = si }); }
                int ac = r.ReadInt32(); if (ac < 0 || ac > 100000) continue;
                bool ok = true;
                for (int i = 0; i < ac; i++) { r.ReadInt32(); r.ReadInt32(); r.ReadInt32(); int sc = r.ReadInt32(); if (sc < 0 || sc > 512 || r.Position + sc * 12 + animTail > endPos) { ok = false; break; } r.Position += sc * 12 + animTail; }
                if (!ok) continue;
                int asc = r.ReadInt32(); r.Position += asc * 16;
                int spc = r.ReadInt32();
                var sp = new List<Sprite>(spc);
                for (int i = 0; i < spc; i++) { r.ReadUInt32(); r.ReadInt32(); long pid = r.ReadInt64(); AssetStudio.Object o; sp.Add((pid != 0 && byId.TryGetValue(pid, out o)) ? o as Sprite : null); }
                tiles = tl; sprites = sp; return true;
            }
            catch { }
        }
        return false;
    }

    public static void Main()
    {
        Logger.Default = new DummyLogger();
        int gCols; using (var b = new Bitmap(Path.Combine(FallbackPackDir, @"01_Tiles\wildernessTilesGrass.png"))) gCols = b.Width / 32;
        var am = new AssetsManager();
        am.LoadFilesAndFolders(new[] { Path.Combine(GameDataDir, "resources.assets") });
        foreach (var o in am.AssetsFileList[0].Objects) byId[o.m_PathID] = o;

        var sb = new StringBuilder();
        foreach (var fn in Directory.GetFiles(Path.Combine(FallbackPackDir, "04_Rocks_And_Cliffs"), "*.png").OrderBy(x => x))
            using (var b = new Bitmap(fn))
                sb.AppendLine(string.Format("ASSET {0,-48} {1,3}x{2,3}", Path.GetFileName(fn), b.Width, b.Height));

        foreach (var o in am.AssetsFileList[0].Objects)
        {
            var go = o as GameObject;
            if (go == null || (go.m_Name != "forestPathCaveEntrance" && go.m_Name != "forestPathShadyGlenSecret")) continue;
            Transform rtr = null;
            foreach (var p in go.m_Components) { AssetStudio.Object c; if (byId.TryGetValue(p.m_PathID, out c) && c is Transform) rtr = (Transform)c; }
            if (rtr == null || rtr.m_Father.m_PathID != 0) continue;

            Action<GameObject, string, float, float> Walk = null;
            Walk = (g, path, ox, oy) =>
            {
                string cur = string.IsNullOrEmpty(path) ? g.m_Name : path + "/" + g.m_Name;
                Transform tr = null; AssetStudio.Object tm = null;
                foreach (var p in g.m_Components) { AssetStudio.Object c; if (byId.TryGetValue(p.m_PathID, out c)) { if (c is Transform) tr = (Transform)c; else if (c.type == ClassIDType.Tilemap) tm = c; } }
                float nx = ox + (tr != null ? tr.m_LocalPosition.X : 0), ny = oy + (tr != null ? tr.m_LocalPosition.Y : 0);
                if (tm != null && cur.IndexOf("Grass", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    List<RawTile> tl; List<Sprite> sp;
                    if (ParseTM(tm, out tl, out sp) && tl.Count > 0)
                    {
                        var dict = new Dictionary<Tuple<int, int>, string>();
                        foreach (var t in tl)
                        {
                            if (t.si >= sp.Count || sp[(int)t.si] == null) continue;
                            string sn = sp[(int)t.si].m_Name;
                            int idx;
                            if (sn.StartsWith("Sprite_wildernessTilesGrass_") && int.TryParse(sn.Substring("Sprite_wildernessTilesGrass_".Length), out idx))
                            {
                                int c = (idx - 1) % gCols, r = (idx - 1) / gCols;
                                dict[Tuple.Create((int)Math.Round(t.x + nx / 2f), (int)Math.Round(t.y + ny / 2f))] = c + "," + r;
                            }
                        }
                        if (dict.Count > 0)
                        {
                            int x0 = dict.Min(k => k.Key.Item1), x1 = dict.Max(k => k.Key.Item1);
                            int y0 = dict.Min(k => k.Key.Item2), y1 = dict.Max(k => k.Key.Item2);
                            sb.AppendLine("=== " + cur + " ===");
                            var h = new StringBuilder("     ");
                            for (int x = x0; x <= x1; x++) h.Append(string.Format("{0,6}", x));
                            sb.AppendLine(h.ToString());
                            for (int y = y1; y >= y0; y--)
                            {
                                var ln = new StringBuilder(string.Format("{0,4}:", y));
                                for (int x = x0; x <= x1; x++)
                                {
                                    string v; if (!dict.TryGetValue(Tuple.Create(x, y), out v)) v = ".";
                                    else if (v == "1,1" || v == "2,1" || v == "1,2" || v == "2,2") v = "L";
                                    else if (v == "17,1" || v == "18,1" || v == "17,2" || v == "18,2") v = "S";
                                    ln.Append(string.Format("{0,6}", v));
                                }
                                sb.AppendLine(ln.ToString());
                            }
                        }
                    }
                }
                if (tr != null && tr.m_Children != null)
                    foreach (var cp in tr.m_Children)
                    {
                        AssetStudio.Object ct; if (byId.TryGetValue(cp.m_PathID, out ct) && ct is Transform)
                        { AssetStudio.Object cg; if (byId.TryGetValue(((Transform)ct).m_GameObject.m_PathID, out cg) && cg is GameObject) Walk((GameObject)cg, cur, nx, ny); }
                    }
            };
            Walk(go, "", 0, 0);
        }
        string dst = Path.Combine(OutDir, "exact_grass_2d.txt");
        File.WriteAllText(dst, sb.ToString());
        Console.WriteLine("SAVED " + dst);
    }
}
