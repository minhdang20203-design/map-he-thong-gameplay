using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

public static class Program
{
    static readonly string SrcUnityProj = @"C:\Users\JARVIS\.gemini\antigravity\scratch\RenderMap_Unity6";
    static readonly string Pack01ADir   = @"C:\Users\JARVIS\.gemini\antigravity\scratch\RenderMap_Unity6\Assets\_Project\Art\Tilesets\Overworld_01A_32px";
    static readonly string CompiledDir  = @"C:\Users\JARVIS\.gemini\antigravity\brain\4ead2f35-c5c4-490e-80e9-ad3b6391e4d3\scratch\compiled_448_v6";
    static readonly string DstUnityProj = @"C:\Users\JARVIS\.gemini\antigravity\brain\4ead2f35-c5c4-490e-80e9-ad3b6391e4d3\scratch\Unity6_PatchPreview";

    // Common approved Granite Grey Rock ramp (exact pixel-art indexed swap!)
    static Dictionary<int, int> MakePalette(int hiRgb, int midRgb, int darkRgb)
    {
        return new Dictionary<int, int> {
            // 3 exact Dirt colors
            { (188 << 16) | (168 << 8) | 140, hiRgb   }, // #BCA88C
            { (162 << 16) | (141 << 8) | 115, midRgb  }, // #A28D73
            { (136 << 16) | (116 << 8) |  94, darkRgb }, // #88745E

            // 24 exact Granite Grey Rock colors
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
    }

    static int Clamp(int v, int lo, int hi) { return v < lo ? lo : (v > hi ? hi : v); }

    static void RemapFile(string src, string dst, Dictionary<int, int> pal, bool rawGeo)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(dst));
        using (var raw = new Bitmap(src))
        using (var bmp = new Bitmap(raw.Width, raw.Height, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(bmp)) { g.CompositingMode = CompositingMode.SourceCopy; g.DrawImage(raw, 0, 0, raw.Width, raw.Height); }
            var bd = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            int n = Math.Abs(bd.Stride) * bmp.Height;
            byte[] px = new byte[n];
            System.Runtime.InteropServices.Marshal.Copy(bd.Scan0, px, 0, n);
            for (int i = 0; i < n; i += 4)
            {
                if (px[i + 3] < 20) continue;
                byte b = px[i], gr = px[i + 1], r = px[i + 2];
                int mapped;
                if (pal.TryGetValue((r << 16) | (gr << 8) | b, out mapped))
                {
                    px[i + 2] = (byte)((mapped >> 16) & 0xFF);
                    px[i + 1] = (byte)((mapped >> 8) & 0xFF);
                    px[i]     = (byte)(mapped & 0xFF);
                }
                else if (rawGeo && b <= r + 15)
                {
                    double lum = (0.299 * r + 0.587 * gr + 0.114 * b) / 255.0;
                    double gLum = Math.Min(1.0, 0.20 + Math.Pow(lum, 0.80) * 0.72);
                    px[i + 2] = (byte)Clamp((int)Math.Round(gLum * 236), 45, 220);
                    px[i + 1] = (byte)Clamp((int)Math.Round(gLum * 240), 49, 224);
                    px[i]     = (byte)Clamp((int)Math.Round(gLum * 246), 56, 228);
                }
            }
            System.Runtime.InteropServices.Marshal.Copy(px, 0, bd.Scan0, n);
            bmp.UnlockBits(bd);
            bmp.Save(dst, ImageFormat.Png);
        }
    }

    static void CopyDir(string src, string dst)
    {
        Directory.CreateDirectory(dst);
        foreach (var f in Directory.GetFiles(src))
            File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), true);
        foreach (var d in Directory.GetDirectories(src))
            CopyDir(d, Path.Combine(dst, Path.GetFileName(d)));
    }

    // Check if tile/prop belongs to any of our 3 preview patches:
    //   Patch 1 (User's Exact Crop + East Bridge): ux=214..308, uy=120..168
    //   Patch 2 (Starter Farm + Grass Cliffs):     ux=112..156, uy=146..182
    //   Patch 3 (ShadyGlen Bridge + Campsite):     ux=208..256, uy=64..120
    static bool InAnyPatch(float ux, float uy)
    {
        if (ux >= 214 && ux <= 308 && uy >= 120 && uy <= 168) return true;
        if (ux >= 112 && ux <= 156 && uy >= 146 && uy <= 182) return true;
        if (ux >= 208 && ux <= 256 && uy >= 64  && uy <= 120) return true;
        return false;
    }

    public static void Main()
    {
        Directory.CreateDirectory(DstUnityProj);
        CopyDir(Path.Combine(SrcUnityProj, "ProjectSettings"), Path.Combine(DstUnityProj, "ProjectSettings"));
        CopyDir(Path.Combine(SrcUnityProj, "Packages"),        Path.Combine(DstUnityProj, "Packages"));
        CopyDir(Path.Combine(SrcUnityProj, @"Assets\Settings"), Path.Combine(DstUnityProj, @"Assets\Settings"));

        string artRoot = Path.Combine(DstUnityProj, @"Assets\PatchPreview\Art");
        string dataRoot = Path.Combine(DstUnityProj, @"Assets\PatchPreview\Data");
        Directory.CreateDirectory(artRoot);
        Directory.CreateDirectory(dataRoot);

        // Copy character + Farm Soil RuleTile textures + FarmSoilRuleTile.cs
        File.Copy(Path.Combine(SrcUnityProj, @"Assets\_Project\Art\Characters\chitham_8dir_walk_32x64_PPU32.png"),
                  Path.Combine(artRoot, "chitham_8dir_walk_32x64_PPU32.png"), true);
        File.Copy(Path.Combine(Pack01ADir, @"01_Tiles\FARM_Soil_01A_Dry_16tile.png"),
                  Path.Combine(artRoot, "FARM_Soil_01A_Dry_16tile.png"), true);
        File.Copy(Path.Combine(Pack01ADir, @"01_Tiles\FARM_Soil_01A_Wet_16tile.png"),
                  Path.Combine(artRoot, "FARM_Soil_01A_Wet_16tile.png"), true);
        Directory.CreateDirectory(Path.Combine(DstUnityProj, @"Assets\PatchPreview\Scripts"));
        File.Copy(Path.Combine(SrcUnityProj, @"Assets\_Project\Scripts\Gameplay\FarmSoilRuleTile.cs"),
                  Path.Combine(DstUnityProj, @"Assets\PatchPreview\Scripts\FarmSoilRuleTile.cs"), true);

        // 3 Dirt Palette Options (ALL with approved natural Granite Grey rock!)
        var palettes = new Dictionary<string, Dictionary<int, int>> {
            { "PalA_V7DarkBrown",     MakePalette((182 << 16) | (140 << 8) | 100, (145 << 16) | (106 << 8) |  70, (109 << 16) | ( 76 << 8) |  47) },
            { "PalB_WarmNaturalEarth",MakePalette((198 << 16) | (167 << 8) | 132, (172 << 16) | (140 << 8) | 105, (145 << 16) | (114 << 8) |  81) },
            { "PalC_SoftWarmSand",    MakePalette((205 << 16) | (181 << 8) | 150, (181 << 16) | (155 << 8) | 123, (154 << 16) | (128 << 8) |  98) }
        };

        // Shared non-remapped sheets (Grass, Flowers, Bridge)
        string sharedTiles = Path.Combine(artRoot, "SharedTiles");
        Directory.CreateDirectory(sharedTiles);
        foreach (var fn in new[] { "wildernessTilesGrass.png", "wildernessTilesFlowers.png", "wildernessTilesBridge.png" })
            File.Copy(Path.Combine(Pack01ADir, @"01_Tiles\" + fn), Path.Combine(sharedTiles, fn), true);

        // Remapped sheets per palette (Cliffs, CliffsGrass, Water, Tufts)
        foreach (var kv in palettes)
        {
            string pDir = Path.Combine(artRoot, kv.Key);
            foreach (var fn in new[] { "wildernessTilesCliffs.png", "wildernessTilesCliffsGrass.png", "wildernessTilesCliffsWater.png", "wildernessTilesGrass_Tufts01A.png" })
                RemapFile(Path.Combine(Pack01ADir, @"01_Tiles\" + fn), Path.Combine(pDir, fn), kv.Value, false);
        }

        // Filter RM20 v2 binary down to ONLY our 3 preview patches + copy ONLY needed props!
        string srcBin = Path.Combine(CompiledDir, "WorldData_448x320_20Layer.bin");
        string dstBin = Path.Combine(dataRoot, "PatchSlices.bin");
        var neededProps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        using (var br = new BinaryReader(File.OpenRead(srcBin)))
        using (var bw = new BinaryWriter(File.Open(dstBin, FileMode.Create)))
        {
            int magic = br.ReadInt32(), ver = br.ReadInt32(), mw = br.ReadInt32(), mh = br.ReadInt32(), lc = br.ReadInt32();
            bw.Write(magic); bw.Write(ver); bw.Write(mw); bw.Write(mh); bw.Write(lc);
            for (int l = 0; l < lc; l++)
            {
                string lname = br.ReadString(); int lorder = br.ReadInt32(); int cnt = br.ReadInt32();
                var kept = new List<Tuple<ushort, ushort, byte, byte, byte, byte>>();
                for (int i = 0; i < cnt; i++)
                {
                    ushort ux = br.ReadUInt16(), uy = br.ReadUInt16();
                    byte sh = br.ReadByte(), c = br.ReadByte(), r = br.ReadByte(), fl = br.ReadByte();
                    if (InAnyPatch(ux, uy)) kept.Add(Tuple.Create(ux, uy, sh, c, r, fl));
                }
                bw.Write(lname); bw.Write(lorder); bw.Write(kept.Count);
                foreach (var t in kept) { bw.Write(t.Item1); bw.Write(t.Item2); bw.Write(t.Item3); bw.Write(t.Item4); bw.Write(t.Item5); bw.Write(t.Item6); }
            }
            int cellCnt = br.ReadInt32();
            br.ReadBytes(cellCnt); // skip cellFlags for preview
            bw.Write(0);

            int propCnt = br.ReadInt32();
            var keptProps = new List<Tuple<string, float, float, string, int, bool, bool>>();
            for (int i = 0; i < propCnt; i++)
            {
                string rel = br.ReadString(); float ux = br.ReadSingle(), uy = br.ReadSingle();
                string sl = br.ReadString(); int so = br.ReadInt32(); bool a4 = br.ReadBoolean(), fx = br.ReadBoolean();
                if (InAnyPatch(ux, uy))
                {
                    keptProps.Add(Tuple.Create(rel, ux, uy, sl, so, a4, fx));
                    neededProps.Add(rel);
                }
            }
            bw.Write(keptProps.Count);
            foreach (var p in keptProps) { bw.Write(p.Item1); bw.Write(p.Item2); bw.Write(p.Item3); bw.Write(p.Item4); bw.Write(p.Item5); bw.Write(p.Item6); bw.Write(p.Item7); }
            Console.WriteLine("Filtered PatchSlices.bin: props=" + keptProps.Count + ", uniqueSprites=" + neededProps.Count);
        }

        // Copy needed props (using PalB Granite Grey rocks so boulders match cliffs!)
        var rockPal = palettes["PalB_WarmNaturalEarth"];
        string propsDst = Path.Combine(artRoot, "Props");
        foreach (var rel in neededProps)
        {
            string src = Path.Combine(Pack01ADir, rel);
            if (!File.Exists(src)) src = Path.Combine(CompiledDir, rel);
            if (!File.Exists(src)) continue;
            string dst = Path.Combine(propsDst, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(dst));
            string rl = rel.ToLowerInvariant();
            bool isShadow = rl.Contains("shadow");
            bool is01ARock = !isShadow && (rl.Contains("04_rocks_and_cliffs") || rl.Contains("modular_stairs"));
            bool isRawGeo  = !isShadow && (rl.Contains("geological") || rl.Contains("outcroppings"));
            if (is01ARock || isRawGeo) RemapFile(src, dst, rockPal, isRawGeo);
            else File.Copy(src, dst, true);
        }
        Console.WriteLine("PREP_UNITY6_PATCH_PREVIEW_OK");
    }
}
