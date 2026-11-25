using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

public static class BatchRecolorOverworld01A
{
    public enum Mode
    {
        CopyVerbatim,
        GrassAndCliffGrass,
        DirtAndCliff,
        WaterAndCliffs,
        PureLimestone,
        OakWood,
        TreeOakPine,
        TreeAutumnal,
        FlowersAndPlants,
        CaveEntranceWaterCliff,
        BogLakeDecor,
        InteractiveProp
    }

    static int Hex(int r, int g, int b) { return (r << 16) | (g << 8) | b; }
    static int FromHex(uint h) { return (int)(h & 0xFFFFFF); }
    static Color ToColor(int rgb, byte a = 255) { return Color.FromArgb(a, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }
    static byte ClampByte(double v) { int i = (int)Math.Round(v); return (byte)(i < 0 ? 0 : (i > 255 ? 255 : i)); }

    static Color LerpColor(Color a, Color b, double t)
    {
        t = Math.Max(0, Math.Min(1, t));
        return Color.FromArgb(255,
            ClampByte(a.R * (1 - t) + b.R * t),
            ClampByte(a.G * (1 - t) + b.G * t),
            ClampByte(a.B * (1 - t) + b.B * t));
    }

    static Color EvalRamp(Tuple<double, Color>[] ramp, double t)
    {
        t = Math.Max(0.0, Math.Min(1.0, t));
        for (int i = 0; i < ramp.Length - 1; i++)
        {
            if (t >= ramp[i].Item1 && t <= ramp[i + 1].Item1)
            {
                double f = (t - ramp[i].Item1) / Math.Max(0.0001, ramp[i + 1].Item1 - ramp[i].Item1);
                return LerpColor(ramp[i].Item2, ramp[i + 1].Item2, f);
            }
        }
        return ramp[ramp.Length - 1].Item2;
    }

    static readonly Tuple<double, Color>[] StoneRamp01A = {
        Tuple.Create(0.00, Color.FromArgb(19, 25, 50)),
        Tuple.Create(0.14, Color.FromArgb(35, 38, 60)),
        Tuple.Create(0.28, Color.FromArgb(55, 55, 74)),
        Tuple.Create(0.42, Color.FromArgb(82, 77, 88)),
        Tuple.Create(0.56, Color.FromArgb(114, 106, 106)),
        Tuple.Create(0.70, Color.FromArgb(148, 139, 129)),
        Tuple.Create(0.83, Color.FromArgb(175, 165, 148)),
        Tuple.Create(0.92, Color.FromArgb(201, 191, 174)),
        Tuple.Create(1.00, Color.FromArgb(223, 214, 197))
    };

    static readonly Tuple<double, Color>[] SapphireWaterRamp01A = {
        Tuple.Create(0.00, Color.FromArgb(17, 38, 71)),
        Tuple.Create(0.22, Color.FromArgb(24, 65, 110)),
        Tuple.Create(0.42, Color.FromArgb(33, 98, 145)),
        Tuple.Create(0.62, Color.FromArgb(51, 138, 168)),
        Tuple.Create(0.80, Color.FromArgb(107, 196, 214)),
        Tuple.Create(1.00, Color.FromArgb(230, 247, 255))
    };

    static readonly Tuple<double, Color>[] OakWoodRamp01A = {
        Tuple.Create(0.00, Color.FromArgb(43, 23, 20)),
        Tuple.Create(0.22, Color.FromArgb(77, 42, 30)),
        Tuple.Create(0.50, Color.FromArgb(120, 69, 42)),
        Tuple.Create(0.78, Color.FromArgb(166, 104, 60)),
        Tuple.Create(1.00, Color.FromArgb(209, 146, 88))
    };

    static readonly Dictionary<int, int> GrassLut = new Dictionary<int, int> {
        { FromHex(0xD3C042), FromHex(0xC0DC78) },
        { FromHex(0xBDBC5F), FromHex(0xA4CE64) },
        { FromHex(0x969B47), FromHex(0x88BA56) },
        { FromHex(0x7A8E4F), FromHex(0x6FA64E) },
        { FromHex(0x6B834E), FromHex(0x5E9448) },
        { FromHex(0x58704B), FromHex(0x4B7D42) },
        { FromHex(0x4F6249), FromHex(0x3C6B3F) },
        { FromHex(0x435649), FromHex(0x315A3E) },
        { FromHex(0x384751), FromHex(0x264A3B) },
        { FromHex(0x31423F), FromHex(0x1E3D34) },
        { FromHex(0x23282B), FromHex(0x142928) }
    };

    static Dictionary<int, int> BuildStoneLut(bool warmDirtTops)
    {
        var d = new Dictionary<int, int> {
            { FromHex(0x210E2C), FromHex(0x131932) },
            { FromHex(0x221C1E), FromHex(0x1C213B) },
            { FromHex(0x311F32), FromHex(0x232740) },
            { FromHex(0x352037), FromHex(0x2A2D46) },
            { FromHex(0x402C3F), FromHex(0x3C3C52) },
            { FromHex(0x4B2B3F), FromHex(0x49485D) },
            { FromHex(0x4F2A3F), FromHex(0x524F61) },
            { FromHex(0x4E414D), FromHex(0x5A5767) },
            { FromHex(0x4F3949), FromHex(0x605B6A) },
            { FromHex(0x593445), FromHex(0x6C656E) },
            { FromHex(0x5C3747), FromHex(0x756D70) },
            { FromHex(0x654F54), FromHex(0x88807C) },
            { FromHex(0x6F4951), FromHex(0x988E84) },
            { FromHex(0x857B85), FromHex(0xBCB3A4) },
            { FromHex(0x90827B), FromHex(0xC9BFAE) },
            { FromHex(0xAE9B6D), FromHex(0xD3C9B6) },
            { FromHex(0xC7B27C), FromHex(0xDFD6C5) },
            { FromHex(0x3E3875), FromHex(0x4A4E6A) },
            { FromHex(0x504A92), FromHex(0x696D85) },
            { FromHex(0x655EAD), FromHex(0x9698A8) },
            { FromHex(0x9186D9), FromHex(0xD2D0CC) }
        };
        if (warmDirtTops)
        {
            d[FromHex(0x7C5B50)] = FromHex(0x88745E);
            d[FromHex(0x896C50)] = FromHex(0xA28D73);
            d[FromHex(0x9F8763)] = FromHex(0xBCA88C);
        }
        else
        {
            d[FromHex(0x7C5B50)] = FromHex(0xA69C8E);
            d[FromHex(0x896C50)] = FromHex(0xBEB4A3);
            d[FromHex(0x9F8763)] = FromHex(0xD5CBB8);
        }
        return d;
    }

    static readonly Dictionary<int, int> StonePure = BuildStoneLut(false);
    static readonly Dictionary<int, int> StoneDirt = BuildStoneLut(true);

    static Dictionary<int, int> BuildOakPineLut()
    {
        var d = new Dictionary<int, int>(GrassLut);
        d[FromHex(0xE9ED97)] = FromHex(0xDCEB8E);
        d[FromHex(0xD3C042)] = FromHex(0xB4D466);
        d[FromHex(0xCBAE44)] = FromHex(0x98C258);
        d[FromHex(0xAE9236)] = FromHex(0x7DAE4C);
        d[FromHex(0x8D9E59)] = FromHex(0x78B45A);
        d[FromHex(0x797A3F)] = FromHex(0x5E9348);
        d[FromHex(0x62643B)] = FromHex(0x477944);
        d[FromHex(0x545331)] = FromHex(0x3B6740);
        d[FromHex(0x3E4633)] = FromHex(0x2D563B);
        d[FromHex(0x3E3F28)] = FromHex(0x274B36);
        d[FromHex(0x508375)] = FromHex(0x4E8E5A);
        d[FromHex(0x3F615F)] = FromHex(0x32694A);
        d[FromHex(0x494E5A)] = FromHex(0x36594C);
        d[FromHex(0x2F3644)] = FromHex(0x1D3F36);
        d[FromHex(0x282137)] = FromHex(0x15312B);
        d[FromHex(0x221C1E)] = FromHex(0x112420);
        d[FromHex(0x2C2A1C)] = FromHex(0x243628);
        d[FromHex(0x9B5E57)] = FromHex(0xAC7248);
        d[FromHex(0x947434)] = FromHex(0x9F6D42);
        d[FromHex(0x7C6633)] = FromHex(0x865938);
        d[FromHex(0x6A5B33)] = FromHex(0x6F4A30);
        d[FromHex(0x5A4C32)] = FromHex(0x5B3B28);
        d[FromHex(0x443429)] = FromHex(0x452A1F);
        d[FromHex(0x6F4951)] = FromHex(0x7E5035);
        d[FromHex(0x5C3747)] = FromHex(0x613B28);
        d[FromHex(0x4D2B31)] = FromHex(0x4C2C20);
        d[FromHex(0x331A21)] = FromHex(0x311B18);
        return d;
    }

    static Dictionary<int, int> BuildAutumnLut()
    {
        var d = new Dictionary<int, int>(GrassLut);
        d[FromHex(0x3D1B3D)] = FromHex(0x3D1118);
        d[FromHex(0x352037)] = FromHex(0x4A151B);
        d[FromHex(0x221C1E)] = FromHex(0x2E1116);
        d[FromHex(0x4F2A3F)] = FromHex(0x631A1E);
        d[FromHex(0x4D2B31)] = FromHex(0x751D20);
        d[FromHex(0x5C3747)] = FromHex(0x8A2622);
        d[FromHex(0x654F54)] = FromHex(0x963226);
        d[FromHex(0x6F4951)] = FromHex(0xA43424);
        d[FromHex(0x6C3B3D)] = FromHex(0xB03622);
        d[FromHex(0xA33E39)] = FromHex(0xC64626);
        d[FromHex(0x8D5251)] = FromHex(0xD45428);
        d[FromHex(0xB05636)] = FromHex(0xDE6228);
        d[FromHex(0xBE6F5D)] = FromHex(0xE87A30);
        d[FromHex(0xCC9348)] = FromHex(0xF5AA3B);
        d[FromHex(0xD3C042)] = FromHex(0xFAD058);
        d[FromHex(0xE9ED97)] = FromHex(0xFFF0A8);
        d[FromHex(0x2C2A1C)] = FromHex(0x2D1B17);
        d[FromHex(0x443429)] = FromHex(0x4B2B1F);
        d[FromHex(0x5A4C32)] = FromHex(0x663E28);
        d[FromHex(0x7C6633)] = FromHex(0x845433);
        d[FromHex(0x947434)] = FromHex(0x9D683D);
        d[FromHex(0xAE9236)] = FromHex(0xBA824A);
        return d;
    }

    static readonly Dictionary<int, int> OakPineLut = BuildOakPineLut();
    static readonly Dictionary<int, int> AutumnLut  = BuildAutumnLut();

    static Color RemapWaterFallback(Color c)
    {
        float h = c.GetHue(), s = c.GetSaturation();
        double luma = (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0;
        if (h >= 180 && h <= 242 && s >= 0.12)
        {
            double t = (luma - 0.16) / 0.72;
            if (luma >= 0.28 && luma <= 0.36 && h >= 228) t = 0.36 + (luma - 0.28) * 1.4;
            return EvalRamp(SapphireWaterRamp01A, t);
        }
        if (h > 242 && h <= 285 && s >= 0.10)
        {
            double t = Math.Max(0.0, Math.Min(1.0, (luma - 0.14) / 0.48));
            return LerpColor(Color.FromArgb(20, 50, 88), Color.FromArgb(72, 128, 158), t);
        }
        if (h > 285 || h < 12)
        {
            double t = Math.Max(0.0, Math.Min(1.0, (luma - 0.08) / 0.55));
            return EvalRamp(StoneRamp01A, t);
        }
        return c;
    }

    static Color RemapOakWood(Color c)
    {
        float h = c.GetHue(), s = c.GetSaturation();
        double luma = (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0;
        if (h >= 55 && h <= 165 && s >= 0.12)
        {
            double tg = Math.Max(0.0, Math.Min(1.0, (luma - 0.14) / 0.48));
            return LerpColor(Color.FromArgb(36, 68, 46), Color.FromArgb(124, 168, 80), tg);
        }
        double t = Math.Pow(Math.Max(0.0, Math.Min(1.0, (luma - 0.10) / 0.46)), 0.90);
        return EvalRamp(OakWoodRamp01A, t);
    }

    static Bitmap RecolorBitmap(Bitmap src, Mode mode)
    {
        if (mode == Mode.CopyVerbatim) return new Bitmap(src);
        var dst = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
        var sbd = src.LockBits(new Rectangle(0, 0, src.Width, src.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var dbd = dst.LockBits(new Rectangle(0, 0, dst.Width, dst.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        int len = Math.Abs(sbd.Stride) * src.Height;
        byte[] sb = new byte[len], db = new byte[len];
        Marshal.Copy(sbd.Scan0, sb, 0, len);
        src.UnlockBits(sbd);

        for (int i = 0; i < len; i += 4)
        {
            byte a = sb[i + 3];
            if (a == 0) { db[i] = db[i + 1] = db[i + 2] = db[i + 3] = 0; continue; }
            byte b = sb[i], g = sb[i + 1], r = sb[i + 2];
            int key = Hex(r, g, b);
            Color outC = Color.FromArgb(a, r, g, b);
            int mapped;

            switch (mode)
            {
                case Mode.GrassAndCliffGrass:
                    if (GrassLut.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
                    else if (StonePure.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
                    else outC = RemapWaterFallback(outC);
                    break;

                case Mode.DirtAndCliff:
                    if (StoneDirt.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
                    else if (GrassLut.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
                    else outC = RemapWaterFallback(outC);
                    break;

                case Mode.PureLimestone:
                    if (StonePure.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
                    else if (GrassLut.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
                    else outC = RemapWaterFallback(outC);
                    break;

                case Mode.WaterAndCliffs:
                    if (StoneDirt.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
                    else if (key == FromHex(0x424B8D) || key == FromHex(0x414989) || key == FromHex(0x424989) || key == FromHex(0x404987))
                        outC = ToColor(FromHex(0x216291), a);
                    else if (key == FromHex(0x5161A6)) outC = ToColor(FromHex(0x2B77A6), a);
                    else if (key == FromHex(0x5874B9)) outC = ToColor(FromHex(0x368FB0), a);
                    else if (key == FromHex(0x679ACC)) outC = ToColor(FromHex(0x5EBDD2), a);
                    else if (key == FromHex(0xC7EAF1)) outC = ToColor(FromHex(0xE6F7FF), a);
                    else outC = RemapWaterFallback(outC);
                    break;

                case Mode.CaveEntranceWaterCliff:
                    if (GrassLut.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
                    else if (StonePure.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
                    else if (OakPineLut.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
                    else outC = RemapWaterFallback(outC);
                    break;

                case Mode.OakWood:
                    outC = RemapOakWood(outC);
                    break;

                case Mode.TreeOakPine:
                    if (OakPineLut.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
                    else if (StonePure.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
                    break;

                case Mode.TreeAutumnal:
                    if (AutumnLut.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
                    break;

                case Mode.FlowersAndPlants:
                    if (GrassLut.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
                    else if (OakPineLut.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
                    break;

                case Mode.BogLakeDecor:
                    // Bog uses exact same 32px master green/water/rock palette (preserve lily flower petals!)
                    if (GrassLut.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
                    else if (OakPineLut.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
                    else if (StonePure.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
                    else
                    {
                        float h = outC.GetHue(), s = outC.GetSaturation();
                        if (h >= 195 && h <= 275 && s >= 0.14) outC = RemapWaterFallback(outC);
                    }
                    break;

                case Mode.InteractiveProp:
                    // Keep vivid red berries / white lilies / gold trim, clean dark purple shadows & leaves!
                    if (GrassLut.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
                    else if (OakPineLut.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
                    else if (key == FromHex(0x352037) || key == FromHex(0x3D1B3D) || key == FromHex(0x25122F))
                        outC = ToColor(FromHex(0x2B1714), a);
                    break;
            }
            db[i] = outC.B; db[i + 1] = outC.G; db[i + 2] = outC.R; db[i + 3] = a;
        }

        Marshal.Copy(db, 0, dbd.Scan0, len);
        dst.UnlockBits(dbd);
        return dst;
    }

    static Bitmap SwapToOptionC(Bitmap src)
    {
        var dst = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
        var sbd = src.LockBits(new Rectangle(0, 0, src.Width, src.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var dbd = dst.LockBits(new Rectangle(0, 0, dst.Width, dst.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        int len = Math.Abs(sbd.Stride) * src.Height;
        byte[] sb = new byte[len], db = new byte[len];
        Marshal.Copy(sbd.Scan0, sb, 0, len);
        src.UnlockBits(sbd);

        for (int i = 0; i < len; i += 4)
        {
            byte a = sb[i + 3];
            if (a == 0) continue;
            double b = sb[i], g = sb[i + 1], r = sb[i + 2];
            double luma = 0.299 * r + 0.587 * g + 0.114 * b;
            double nr, ng, nb;
            if (g > r + 10 && g > b + 6)
            {
                double sat = (g - Math.Max(r, b)) / 255.0;
                nr = luma * 0.44 + 10 - sat * 10;
                ng = luma * 0.74 + 14 + sat * 18;
                nb = luma * 0.78 + 22 + sat * 12;
            }
            else if (b > r + 18 && b > g)
            {
                nr = r * 0.74 + 22; ng = g * 0.56 + 12; nb = b * 0.88 + 20;
            }
            else
            {
                double t = Math.Max(0, Math.Min(1, luma / 225.0));
                nr = r * 0.76 + 18 * (1 - t) + 6 * t;
                ng = g * 0.65 + 10 * (1 - t) + 4 * t;
                nb = b * 0.92 + 30 * (1 - t) + 12 * t;
            }
            db[i] = ClampByte(nb); db[i + 1] = ClampByte(ng); db[i + 2] = ClampByte(nr); db[i + 3] = a;
        }
        Marshal.Copy(db, 0, dbd.Scan0, len);
        dst.UnlockBits(dbd);
        return dst;
    }

    static Bitmap BuildModularStairs(Bitmap cliffsGrass, int extraSteps)
    {
        int w = 96, h = 64 + extraSteps * 12;
        var dst = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(dst))
        {
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            int sy = 7 * 32;
            g.DrawImage(cliffsGrass, new Rectangle(0, 0, w, 28), new Rectangle(0, sy, w, 28), GraphicsUnit.Pixel);
            int curY = 28;
            for (int i = 0; i < extraSteps; i++)
            {
                int srcStepY = (i % 2 == 0) ? (sy + 28) : (sy + 16);
                g.DrawImage(cliffsGrass, new Rectangle(0, curY, w, 12), new Rectangle(0, srcStepY, w, 12), GraphicsUnit.Pixel);
                curY += 12;
            }
            g.DrawImage(cliffsGrass, new Rectangle(0, curY, w, 36), new Rectangle(0, sy + 28, w, 36), GraphicsUnit.Pixel);
        }
        return dst;
    }

    static void DrawText(Graphics g, string text, float x, float y, float size, Color color, bool bold = true)
    {
        using (var font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
        using (var shBr = new SolidBrush(Color.FromArgb(225, 8, 12, 22)))
        using (var fgBr = new SolidBrush(color))
        {
            g.DrawString(text, font, shBr, x + 1, y + 1);
            g.DrawString(text, font, fgBr, x, y);
        }
    }

    static void DrawFitNearest(Graphics g, string path, Rectangle dst, Rectangle? crop = null)
    {
        if (!File.Exists(path)) return;
        using (var bmp = new Bitmap(path))
        {
            Rectangle src = crop ?? new Rectangle(0, 0, bmp.Width, bmp.Height);
            double sc = Math.Min((double)dst.Width / src.Width, (double)dst.Height / src.Height);
            int dw = Math.Max(1, (int)Math.Round(src.Width * sc)), dh = Math.Max(1, (int)Math.Round(src.Height * sc));
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(bmp, new Rectangle(dst.X + (dst.Width - dw) / 2, dst.Y + (dst.Height - dh) / 2, dw, dh), src, GraphicsUnit.Pixel);
        }
    }

    public static void RunBatch(string rawRoot, string outPackDir, string artifactDir)
    {
        if (Directory.Exists(outPackDir)) Directory.Delete(outPackDir, true);
        Directory.CreateDirectory(outPackDir);
        Directory.CreateDirectory(artifactDir);

        string wRoot   = Path.Combine(rawRoot, @"01_Tilesets\01_Tilesets\Wilderness");
        string bogObj  = Path.Combine(rawRoot, @"01_Tilesets\01_Tilesets\Bog\Objects");
        string interRt = Path.Combine(rawRoot, @"02_MapProps_Interactive\02_MapProps_Interactive");

        int totalCount = 0;
        var countsByFolder = new Dictionary<string, int>();

        Action<string, string, Mode> ProcessFile = (srcPath, relOutFolder, mode) =>
        {
            if (!File.Exists(srcPath)) return;
            string dstFolder = Path.Combine(outPackDir, relOutFolder);
            Directory.CreateDirectory(dstFolder);
            string dstPath = Path.Combine(dstFolder, Path.GetFileName(srcPath));
            using (var src = new Bitmap(srcPath))
            using (var res = RecolorBitmap(src, mode))
            {
                res.Save(dstPath, ImageFormat.Png);
            }
            totalCount++;
            if (!countsByFolder.ContainsKey(relOutFolder)) countsByFolder[relOutFolder] = 0;
            countsByFolder[relOutFolder]++;
        };

        // 1. 01_Tiles (Core 32x32 Autotiles + Modular Tall Stairs!)
        string wTiles = Path.Combine(wRoot, "Tiles");
        ProcessFile(Path.Combine(wTiles, "wildernessTilesGrass.png"),           "01_Tiles", Mode.GrassAndCliffGrass);
        ProcessFile(Path.Combine(wTiles, "wildernessTilesCliffsGrass.png"),     "01_Tiles", Mode.GrassAndCliffGrass);
        ProcessFile(Path.Combine(wTiles, "wildernessTilesCliffs.png"),          "01_Tiles", Mode.DirtAndCliff);
        ProcessFile(Path.Combine(wTiles, "wildernessTilesCliffsWater.png"),     "01_Tiles", Mode.WaterAndCliffs);
        ProcessFile(Path.Combine(wTiles, "wildernessTilesCliffsWaterMask.png"), "01_Tiles", Mode.CopyVerbatim);
        ProcessFile(Path.Combine(wTiles, "wildernessTilesFlowers.png"),         "01_Tiles", Mode.FlowersAndPlants);
        ProcessFile(Path.Combine(wTiles, "wildernessTilesBridge.png"),          "01_Tiles", Mode.OakWood);

        // Build & save Modular 01A Limestone Stairs (Standard 3T ~72px & Grand 4T ~102px!)
        using (var cg01A = new Bitmap(Path.Combine(outPackDir, @"01_Tiles\wildernessTilesCliffsGrass.png")))
        {
            using (var st5 = BuildModularStairs(cg01A, 2)) st5.Save(Path.Combine(outPackDir, @"01_Tiles\MODULAR_Stairs_01A_Standard3T_96x88.png"), ImageFormat.Png);
            using (var st7 = BuildModularStairs(cg01A, 4)) st7.Save(Path.Combine(outPackDir, @"01_Tiles\MODULAR_Stairs_01A_Grand4T_96x112.png"), ImageFormat.Png);
            totalCount += 2;
            countsByFolder["01_Tiles"] += 2;
        }

        // 2-6. Wilderness/Objects classified cleanly by filename!
        foreach (var f in Directory.GetFiles(Path.Combine(wRoot, "Objects"), "*.png"))
        {
            string name = Path.GetFileName(f);
            string low = name.ToLowerInvariant();
            if (low.Contains("buildingfiorasworkshop")) continue; // Skewed 3/4 workshop kept in raw/later only!

            if (low.Contains("tree"))
            {
                ProcessFile(f, "02_Trees", low.Contains("autumnal") ? Mode.TreeAutumnal : Mode.TreeOakPine);
            }
            else if (low.Contains("bridge"))
            {
                ProcessFile(f, "03_Bridges", Mode.OakWood);
            }
            else if (low.Contains("rockwater"))
            {
                ProcessFile(f, "04_Rocks_And_Cliffs", Mode.WaterAndCliffs);
            }
            else if (low.Contains("rocks") || low.Contains("cliffoutcropping"))
            {
                ProcessFile(f, "04_Rocks_And_Cliffs", low.Contains("shadow") ? Mode.CopyVerbatim : Mode.PureLimestone);
            }
            else if (low.Contains("plants") || low.Contains("mushroom"))
            {
                ProcessFile(f, "05_Plants_Flowers_Mushrooms", Mode.FlowersAndPlants);
            }
            else if (low.Contains("barrel") || low.Contains("crate") || low.Contains("signpost"))
            {
                ProcessFile(f, "06_SetPieces_Campsite_CaveEntrance", Mode.OakWood);
            }
        }

        // JumpPoints -> 04_Rocks_And_Cliffs/JumpPoints
        foreach (var f in Directory.GetFiles(Path.Combine(wRoot, "JumpPoints"), "*.png"))
            ProcessFile(f, @"04_Rocks_And_Cliffs\JumpPoints", Mode.GrassAndCliffGrass);

        // Campsite, CaveEntrance (8f) & SecludedGrove -> 06_SetPieces_Campsite_CaveEntrance
        foreach (var f in Directory.GetFiles(Path.Combine(wRoot, "Campsite"), "*.png"))
        {
            string low = Path.GetFileName(f).ToLowerInvariant();
            ProcessFile(f, @"06_SetPieces_Campsite_CaveEntrance\Campsite",
                low.Contains("firepit") ? Mode.PureLimestone : Mode.OakWood);
        }
        foreach (var f in Directory.GetFiles(Path.Combine(wRoot, "CaveEntrance"), "*.png"))
            ProcessFile(f, @"06_SetPieces_Campsite_CaveEntrance\CaveEntrance", Mode.CaveEntranceWaterCliff);
        foreach (var f in Directory.GetFiles(Path.Combine(wRoot, "SetPieces"), "*.png"))
        {
            string low = Path.GetFileName(f).ToLowerInvariant();
            ProcessFile(f, @"06_SetPieces_Campsite_CaveEntrance\SetPieces",
                low.Contains("lighting") ? Mode.CopyVerbatim : Mode.CaveEntranceWaterCliff);
        }

        // 7. Bog/Objects (32 files — Lake Islands, Lilypads, Water Flowers, Moss, Bog Trees!)
        foreach (var f in Directory.GetFiles(bogObj, "*.png"))
            ProcessFile(f, "07_Bog_LakeDecor", Mode.BogLakeDecor);

        // 8. 02_MapProps_Interactive (Harvestables, Chests & Lighting/Atmosphere VFX!)
        foreach (var f in Directory.GetFiles(Path.Combine(interRt, "Treasures_And_Harvestables"), "*.png"))
            ProcessFile(f, @"08_Interactive_And_VFX\Harvestables_Chests", Mode.InteractiveProp);
        foreach (var f in Directory.GetFiles(Path.Combine(interRt, "Lighting_And_Atmosphere"), "*.png"))
            ProcessFile(f, @"08_Interactive_And_VFX\Lighting_VFX", Mode.CopyVerbatim);

        // 9. BONUS: 1-Click Boss Arena Option C Core Tileset Pack!
        string optCDir = Path.Combine(outPackDir, "09_BossArena_OptionC_Tiles");
        Directory.CreateDirectory(optCDir);
        foreach (var coreTile in new[] {
            "wildernessTilesGrass.png", "wildernessTilesCliffsGrass.png", "wildernessTilesCliffs.png",
            "wildernessTilesCliffsWater.png", "MODULAR_Stairs_01A_Standard3T_96x88.png", "MODULAR_Stairs_01A_Grand4T_96x112.png"
        })
        {
            string src01A = Path.Combine(outPackDir, "01_Tiles", coreTile);
            if (!File.Exists(src01A)) continue;
            string optCName = coreTile.Contains("_01A_")
                ? coreTile.Replace("_01A_", "_OptionC_")
                : coreTile.Replace(".png", "_OptionC.png");
            using (var src = new Bitmap(src01A))
            using (var optC = SwapToOptionC(src))
                optC.Save(Path.Combine(optCDir, optCName), ImageFormat.Png);
            totalCount++;
        }
        countsByFolder["09_BossArena_OptionC_Tiles"] = 6;

        Console.WriteLine("BATCH RECOLOR 01A COMPLETE! Total exported PNGs: " + totalCount);
        foreach (var kv in countsByFolder.OrderBy(k => k.Key))
            Console.WriteLine(string.Format("  {0,-44} : {1,3} files", kv.Key, kv.Value));

        // ====================================================================
        // RENDER PREVIEW 29: COMPLETE BATCH VERIFICATION SHEET!
        // ====================================================================
        int W = 1860, H = 1080;
        using (var sheet = new Bitmap(W, H, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(sheet))
        {
            g.Clear(Color.FromArgb(255, 14, 18, 30));
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            using (var hdr = new SolidBrush(Color.FromArgb(255, 22, 28, 44))) g.FillRectangle(hdr, 0, 0, W, 64);
            DrawText(g, string.Format("HOAN TAT BATCH DOI MAU CHUAN 01A (OPTION B) — {0} FILE 32x32 PX SAN SANG DAY LEN GITHUB!", totalCount), 22, 12, 19, Color.FromArgb(255, 240, 192));
            DrawText(g, "Thu muc chuan: ArtSource/CleanSlate_V2/Pack_Overworld_01A_32px/  |  Chua dung Unity — San sang cho phien tiep theo!", 22, 38, 12.5f, Color.FromArgb(164, 226, 255), false);

            Action<int, int, int, int, string, string[], Rectangle?[]> DrawBox = (x, y, w, h, title, paths, crops) =>
            {
                using (var bg = new SolidBrush(Color.FromArgb(255, 22, 28, 42))) g.FillRectangle(bg, x, y, w, h);
                using (var bd = new Pen(Color.FromArgb(255, 62, 78, 110), 1)) g.DrawRectangle(bd, x, y, w, h);
                DrawText(g, title, x + 10, y + 6, 12.5f, Color.FromArgb(250, 242, 204));
                var inner = new Rectangle(x + 8, y + 28, w - 16, h - 36);
                using (var ibg = new SolidBrush(Color.FromArgb(255, 15, 19, 29))) g.FillRectangle(ibg, inner);
                int n = paths.Length, cw = inner.Width / n;
                for (int i = 0; i < n; i++)
                    DrawFitNearest(g, paths[i], new Rectangle(inner.X + i * cw + 4, inner.Y + 4, cw - 8, inner.Height - 8), crops != null ? crops[i] : null);
            };

            DrawBox(20,  78, 900, 310, "01_TILES (9 FILES): Grass, CliffsGrass, CliffsDirt, Water 4f, Flowers + Cau Thang 5/7 Bac!",
                new[] {
                    Path.Combine(outPackDir, @"01_Tiles\wildernessTilesCliffsGrass.png"),
                    Path.Combine(outPackDir, @"01_Tiles\wildernessTilesCliffsWater.png"),
                    Path.Combine(outPackDir, @"01_Tiles\MODULAR_Stairs_01A_Standard3T_96x88.png"),
                    Path.Combine(outPackDir, @"01_Tiles\MODULAR_Stairs_01A_Grand4T_96x112.png")
                },
                new Rectangle?[] { new Rectangle(0, 0, 480, 288), new Rectangle(0, 0, 672, 288), null, null });

            DrawBox(940, 78, 900, 310, "02_TREES (22 FILES) + 03_BRIDGES (32 FILES): Oak/Pine/Autumnal (+*Above) & Cau Go Soi 4 Huong",
                new[] {
                    Path.Combine(outPackDir, @"02_Trees\wildernessObjectTreeOakElder.png"),
                    Path.Combine(outPackDir, @"02_Trees\wildernessObjectTreePineElder.png"),
                    Path.Combine(outPackDir, @"02_Trees\wildernessObjectsTreesAutumnalElderA.png"),
                    Path.Combine(outPackDir, @"03_Bridges\wildernessObjectsBridgeWoodenArchHorizontalBase.png"),
                    Path.Combine(outPackDir, @"03_Bridges\wildernessObjectsBridgeWoodenArchSoutheastBase.png")
                }, null);

            DrawBox(20,  404, 900, 310, "04_ROCKS_AND_CLIFFS (87 FILES) + 05_PLANTS (27 FILES): Da Voi, Da Nuoc 4f, Mom Vach, Bui/Hoa/Nam",
                new[] {
                    Path.Combine(outPackDir, @"04_Rocks_And_Cliffs\wildernessObjectsRocks00.png"),
                    Path.Combine(outPackDir, @"04_Rocks_And_Cliffs\wildernessRockWater03a.png"),
                    Path.Combine(outPackDir, @"04_Rocks_And_Cliffs\wildernessObjectsCliffOutcroppingsLargeGroundS1.png"),
                    Path.Combine(outPackDir, @"05_Plants_Flowers_Mushrooms\wildernessObjectsPlantsBushHuge.png"),
                    Path.Combine(outPackDir, @"05_Plants_Flowers_Mushrooms\wildernessObjectsPlantsFlower03.png")
                }, null);

            DrawBox(940, 404, 900, 310, "06_SETPIECES (64 FILES): Cua Hang Thac 8f, Khu Cam Trai, Rung Thieng, Thung/Bien Chi Duong",
                new[] {
                    Path.Combine(outPackDir, @"06_SetPieces_Campsite_CaveEntrance\CaveEntrance\wildernessCaveRight.png"),
                    Path.Combine(outPackDir, @"06_SetPieces_Campsite_CaveEntrance\Campsite\wildernessCampsiteTent.png"),
                    Path.Combine(outPackDir, @"06_SetPieces_Campsite_CaveEntrance\Campsite\wildernessCampsiteFirepit.png"),
                    Path.Combine(outPackDir, @"06_SetPieces_Campsite_CaveEntrance\SetPieces\wildernessSetPieceSecludedGrove01.png"),
                    Path.Combine(outPackDir, @"06_SetPieces_Campsite_CaveEntrance\wildernessSignPost.png")
                }, null);

            DrawBox(20,  730, 900, 326, "07_BOG_LAKEDECOR (32 FILES) + 08_INTERACTIVE_VFX (27 FILES): Dao Noi Ho, La Sen, Qua Mong, Ruong",
                new[] {
                    Path.Combine(outPackDir, @"07_Bog_LakeDecor\bogIslandLarge_a.png"),
                    Path.Combine(outPackDir, @"07_Bog_LakeDecor\bogLilypadsGroupLargeWater_a.png"),
                    Path.Combine(outPackDir, @"07_Bog_LakeDecor\bogTreeMature01.png"),
                    Path.Combine(outPackDir, @"08_Interactive_And_VFX\Harvestables_Chests\treasureBerriesClosed.png"),
                    Path.Combine(outPackDir, @"08_Interactive_And_VFX\Harvestables_Chests\charsetTreasureSouthClosed.png")
                }, null);

            DrawBox(940, 730, 900, 326, "09_BOSSARENA_OPTIONC_TILES (6 FILES BONUS): San Sang 1-Click Map Boss (Bazan Tim + Ho Cham!)",
                new[] {
                    Path.Combine(outPackDir, @"09_BossArena_OptionC_Tiles\wildernessTilesCliffsGrass_OptionC.png"),
                    Path.Combine(outPackDir, @"09_BossArena_OptionC_Tiles\wildernessTilesCliffsWater_OptionC.png"),
                    Path.Combine(outPackDir, @"09_BossArena_OptionC_Tiles\MODULAR_Stairs_OptionC_Standard3T_96x88.png")
                },
                new Rectangle?[] { new Rectangle(0, 0, 480, 288), new Rectangle(0, 0, 672, 288), null });

            string p29 = Path.Combine(outPackDir, "PREVIEW_29_Pack_Overworld_01A_32px_CompleteAtlas.png");
            sheet.Save(p29, ImageFormat.Png);
            sheet.Save(Path.Combine(artifactDir, "PREVIEW_29_Pack_Overworld_01A_32px_CompleteAtlas.png"), ImageFormat.Png);
            Console.WriteLine("Saved " + p29);
        }
    }
}
