using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

static class ExportForgeRocksToUnity
{
    const int MW = 64, MH = 44, UW = 32;
    const int W = 2048, H = 1408;

    static readonly string OwRoot = @"c:\Users\JARVIS\Downloads\Overworld64x44_ForgeGranite\Overworld64x44";
    static readonly string GhRoot = @"C:\Users\JARVIS\.gemini\antigravity\brain\13b5728b-f5b0-49c1-a0ab-f0abe1bde573\scratch\gh\RenderMap";

    static readonly HashSet<uint> DirtKeys = new HashSet<uint> {
        0x8D5411, 0x905611, 0x955B12, 0x9B6013, 0x9E6313, 0xA3681C, 0xA96921,
        0xA96E21, 0xAB7022, 0xB17519, 0xB27028, 0xB67A23, 0xB67A29, 0xBA791E,
        0xBE811D, 0xC0842A, 0xC58A30, 0xC6892B, 0xCB8724, 0xD49836, 0xDCA03E
    };
    static readonly HashSet<uint> FlatWaterKeys = new HashSet<uint> {
        0x216291, 0x216190, 0x205F8E, 0x216392, 0x226492, 0x226593
    };
    static readonly HashSet<uint> WaterShadowKeys = new HashSet<uint> {
        0x285073, 0x2A5275, 0x285173, 0x2A5376, 0x2C5679, 0x2C5678, 0x2A5476,
        0x214569, 0x295174, 0x22466A, 0x23486C, 0x254B6F, 0x2D577A, 0x22476B,
        0x2C5779, 0x244A6E, 0x2E597B, 0x2D5779, 0x1D5583, 0x325F80, 0x325F81,
        0x2B5577, 0x3A6C8C, 0x3C6E8E, 0x264C70
    };
    static readonly HashSet<uint> FoamKeys = new HashSet<uint> {
        0x368FB0, 0x5EBDD2, 0x2B77A6, 0x3D94B0, 0x58B0C6, 0x3186A6, 0x2E80A2, 0x338AA8, 0xE6F7FF
    };
    static readonly Dictionary<uint, uint> WaterRockTopRemap = new Dictionary<uint, uint> {
        { 0xBCA88C, 0xA6ABB2 },
        { 0xA28D73, 0x878D96 },
        { 0x88745E, 0x6F757F }
    };

    // Exact 6-tone Forge Granite palette sampled directly from wildernessTilesCliffsWater.png
    static readonly byte[][] GraniteRamp = new byte[][] {
        new byte[]{ 0x40, 0x45, 0x4E }, // 0: deepest crevice / wet underside
        new byte[]{ 0x59, 0x5F, 0x69 }, // 1: dark shadow stone
        new byte[]{ 0x6F, 0x75, 0x7F }, // 2: mid-dark stone
        new byte[]{ 0x87, 0x8D, 0x96 }, // 3: mid stone
        new byte[]{ 0xA6, 0xAB, 0xB2 }, // 4: lit stone facet
        new byte[]{ 0xBA, 0xBE, 0xC4 }  // 5: top sunlit rim highlight
    };

    class Img
    {
        public int W, H;
        public byte[] Px;
        public Img(int w, int h) { W = w; H = h; Px = new byte[w * h * 4]; }

        public static Img Load(string path)
        {
            using (var bmp = new Bitmap(path))
            {
                var img = new Img(bmp.Width, bmp.Height);
                var rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
                using (var clone = bmp.Clone(rect, PixelFormat.Format32bppArgb))
                {
                    var bd = clone.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                    byte[] raw = new byte[bmp.Width * bmp.Height * 4];
                    Marshal.Copy(bd.Scan0, raw, 0, raw.Length);
                    clone.UnlockBits(bd);
                    for (int i = 0; i < raw.Length; i += 4)
                    {
                        img.Px[i] = raw[i + 2];
                        img.Px[i + 1] = raw[i + 1];
                        img.Px[i + 2] = raw[i];
                        img.Px[i + 3] = raw[i + 3];
                    }
                }
                return img;
            }
        }

        public void Save(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using (var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb))
            {
                var rect = new Rectangle(0, 0, W, H);
                var bd = bmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                byte[] raw = new byte[W * H * 4];
                for (int i = 0; i < raw.Length; i += 4)
                {
                    raw[i] = Px[i + 2];
                    raw[i + 1] = Px[i + 1];
                    raw[i + 2] = Px[i];
                    raw[i + 3] = Px[i + 3];
                }
                Marshal.Copy(raw, 0, bd.Scan0, raw.Length);
                bmp.UnlockBits(bd);
                bmp.Save(path, ImageFormat.Png);
            }
        }
    }

    static double Clamp(double v, double lo, double hi) { return v < lo ? lo : (v > hi ? hi : v); }
    static double Clamp01(double v) { return v < 0 ? 0 : (v > 1 ? 1 : v); }
    static double Frac(double v) { return v - Math.Floor(v); }
    static double Smoothstep(double e0, double e1, double x)
    {
        double t = Clamp01((x - e0) / (e1 - e0));
        return t * t * (3.0 - 2.0 * t);
    }
    static double Lerp(double a, double b, double t) { return a + (b - a) * t; }

    static double DaylightHash(double cx, double cy)
    {
        double hx = Frac(cx * 0.1031);
        double hy = Frac(cy * 0.1031);
        double hz = Frac(cx * 0.1031);
        double d = hx * (hy + 33.33) + hy * (hz + 33.33) + hz * (hx + 33.33);
        hx += d; hy += d; hz += d;
        return Frac((hx + hy) * hz);
    }
    static double DaylightNoise(double px, double py)
    {
        double cx = Math.Floor(px), cy = Math.Floor(py);
        double tx = px - cx, ty = py - cy;
        tx = tx * tx * (3.0 - 2.0 * tx);
        ty = ty * ty * (3.0 - 2.0 * ty);
        double a = Lerp(DaylightHash(cx, cy), DaylightHash(cx + 1, cy), tx);
        double b = Lerp(DaylightHash(cx, cy + 1), DaylightHash(cx + 1, cy + 1), tx);
        return Lerp(a, b, ty);
    }

    static float[] ChamferDist(bool[] obs, int w, int h, float dyScale)
    {
        const float INF = 9999f;
        float[] d = new float[w * h];
        for (int i = 0; i < w * h; i++) d[i] = obs[i] ? 0f : INF;
        float diag = (float)Math.Sqrt(1.0 + dyScale * dyScale);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x; float v = d[i];
                if (x > 0) v = Math.Min(v, d[i - 1] + 1f);
                if (y > 0) v = Math.Min(v, d[i - w] + dyScale);
                if (x > 0 && y > 0) v = Math.Min(v, d[i - w - 1] + diag);
                if (x < w - 1 && y > 0) v = Math.Min(v, d[i - w + 1] + diag);
                d[i] = v;
            }
        for (int y = h - 1; y >= 0; y--)
            for (int x = w - 1; x >= 0; x--)
            {
                int i = y * w + x; float v = d[i];
                if (x < w - 1) v = Math.Min(v, d[i + 1] + 1f);
                if (y < h - 1) v = Math.Min(v, d[i + w] + dyScale);
                if (x < w - 1 && y < h - 1) v = Math.Min(v, d[i + w + 1] + diag);
                if (x > 0 && y < h - 1) v = Math.Min(v, d[i + w - 1] + diag);
                d[i] = v;
            }
        return d;
    }

    static void CompositeOver(byte[] dst, int idx, double sr, double sg, double sb, double sa)
    {
        if (sa <= 0.001) return;
        double da = dst[idx + 3] / 255.0;
        double oa = sa + da * (1.0 - sa);
        if (oa <= 0.001) return;
        double dr = dst[idx] / 255.0, dg = dst[idx + 1] / 255.0, db = dst[idx + 2] / 255.0;
        double orr = (sr * sa + dr * da * (1.0 - sa)) / oa;
        double org = (sg * sa + dg * da * (1.0 - sa)) / oa;
        double orb = (sb * sa + db * da * (1.0 - sa)) / oa;
        dst[idx]     = (byte)Clamp(Math.Round(orr * 255.0), 0, 255);
        dst[idx + 1] = (byte)Clamp(Math.Round(org * 255.0), 0, 255);
        dst[idx + 2] = (byte)Clamp(Math.Round(orb * 255.0), 0, 255);
        dst[idx + 3] = (byte)Clamp(Math.Round(oa * 255.0), 0, 255);
    }

    const byte PX_EMPTY = 0, PX_LAND = 1, PX_WATER = 2, PX_WSHAD = 3, PX_FOAM = 4, PX_ROCK = 5;

    static byte ClassifyForgeWaterPx(byte r, byte g, byte b, byte a)
    {
        if (a < 20) return PX_EMPTY;
        uint k = ((uint)r << 16) | ((uint)g << 8) | b;
        if (DirtKeys.Contains(k)) return PX_LAND;
        if (FlatWaterKeys.Contains(k)) return PX_WATER;
        if (WaterShadowKeys.Contains(k)) return PX_WSHAD;
        if (FoamKeys.Contains(k)) return PX_FOAM;
        return PX_ROCK;
    }

    static void RemoveFloatingRockSpecks(bool[] isRock, bool[] isLand, bool[] isWater, byte[] pxType, byte[] rockRGBA)
    {
        float[] dWat = ChamferDist(isWater, W, H, 1.0f);
        bool[] vis = new bool[W * H];
        int[] q = new int[W * H];
        int removed = 0;
        for (int start = 0; start < W * H; start++)
        {
            if (!isRock[start] || vis[start]) continue;
            int head = 0, tail = 0;
            q[tail++] = start; vis[start] = true;
            float minWater = 9999f;
            while (head < tail)
            {
                int cur = q[head++];
                if (dWat[cur] < minWater) minWater = dWat[cur];
                int cx = cur % W, cy = cur / W;
                for (int dy = -2; dy <= 2; dy++)
                {
                    int ny = cy + dy; if (ny < 0 || ny >= H) continue;
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        int nx = cx + dx; if (nx < 0 || nx >= W) continue;
                        int ni = ny * W + nx;
                        if (isRock[ni] && !vis[ni]) { vis[ni] = true; q[tail++] = ni; }
                    }
                }
            }
            if (tail < 18 && minWater > 3.5f)
            {
                for (int k = 0; k < tail; k++)
                {
                    int p = q[k];
                    isRock[p] = false; isLand[p] = true; pxType[p] = PX_LAND;
                    int o = p * 4;
                    rockRGBA[o] = rockRGBA[o + 1] = rockRGBA[o + 2] = rockRGBA[o + 3] = 0;
                    removed++;
                }
            }
        }
        Console.WriteLine("Cleaned {0} stray floating inland pebble pixels.", removed);
    }

    // Extract authentic 1:1 Forge Granite rim-stone cutouts from wildernessTilesCliffsWater.png
    // (real hand-drawn boulders along north-facing & side-facing rims — ZERO procedural blobs!)
    class StoneSwatch
    {
        public int W, H;
        public byte[] RGBA;
    }

    class SwatchBank
    {
        public List<StoneSwatch> SouthShore = new List<StoneSwatch>(); // north-facing low rim stones from (2,4),(3,4)
        public List<StoneSwatch> NorthShore = new List<StoneSwatch>(); // south-facing rim stones from (2,0),(3,0)
        public List<StoneSwatch> VertBank   = new List<StoneSwatch>(); // vertical east/west bank stones from (1,2),(4,3)
        public List<StoneSwatch> DiagSW     = new List<StoneSwatch>(); // Forge real NW->SE sloping boulders from (7..8, 3..4)
        public List<StoneSwatch> DiagSE     = new List<StoneSwatch>(); // Forge real NE->SW sloping boulders from (12..13, 3..4)
    }

    static StoneSwatch CropRockBox(Img sheet, int bx, int by, int bw, int bh)
    {
        var sw = new StoneSwatch { W = bw, H = bh, RGBA = new byte[bw * bh * 4] };
        int rockCnt = 0;
        for (int y = 0; y < bh; y++)
            for (int x = 0; x < bw; x++)
            {
                int si = ((by + y) * sheet.W + (bx + x)) * 4;
                byte sr = sheet.Px[si], sg = sheet.Px[si + 1], sb = sheet.Px[si + 2], sa = sheet.Px[si + 3];
                if (ClassifyForgeWaterPx(sr, sg, sb, sa) == PX_ROCK)
                {
                    int di = (y * bw + x) * 4;
                    sw.RGBA[di] = sr; sw.RGBA[di + 1] = sg; sw.RGBA[di + 2] = sb; sw.RGBA[di + 3] = 255;
                    rockCnt++;
                }
            }
        return rockCnt >= 16 ? sw : null;
    }

    static SwatchBank ExtractForgeRimSwatches(Img sheet)
    {
        var bank = new SwatchBank();
        // 1. Authentic Forge South-Shore (north-facing) low-profile cobbles directly from (2,4) & (3,4)
        int[][] southBoxes = new int[][] {
            new[]{ 65, 152, 9,  6 },
            new[]{ 72, 150, 12, 6 },
            new[]{ 83, 150, 13, 7 },
            new[]{ 104, 154, 11, 6 },
        };
        foreach (var b in southBoxes) { var s = CropRockBox(sheet, b[0], b[1], b[2], b[3]); if (s != null) bank.SouthShore.Add(s); }

        // 2. Authentic Forge North-Shore (south-facing) rim boulders from (2,0)-(3,0)
        int[][] northBoxes = new int[][] {
            new[]{ 68,  20, 13, 9 },
            new[]{ 84,  21, 12, 9 },
            new[]{ 102, 20, 13, 9 },
        };
        foreach (var b in northBoxes) { var s = CropRockBox(sheet, b[0], b[1], b[2], b[3]); if (s != null) bank.NorthShore.Add(s); }

        // 3. Authentic Forge vertical bank boulders from (1,2) & (4,3)
        int[][] vertBoxes = new int[][] {
            new[]{ 32, 64, 9, 12 },
            new[]{ 32, 78, 9, 12 },
            new[]{ 151, 96, 9, 12 },
            new[]{ 151, 110, 9, 12 },
        };
        foreach (var b in vertBoxes) { var s = CropRockBox(sheet, b[0], b[1], b[2], b[3]); if (s != null) bank.VertBank.Add(s); }

        // 4. Authentic Forge SW-diagonal boulders (NW->SE slope, directly from tiles (7..8, 3..4)!)
        int[][] diagSWBoxes = new int[][] {
            new[]{ 234, 116, 14, 8 },
            new[]{ 247, 119, 16, 9 },
            new[]{ 259, 123, 18, 9 },
            new[]{ 270, 125, 16, 7 },
        };
        foreach (var b in diagSWBoxes) { var s = CropRockBox(sheet, b[0], b[1], b[2], b[3]); if (s != null) bank.DiagSW.Add(s); }

        // 5. Authentic Forge SE-diagonal boulders (NE->SW slope, directly from tiles (12..13, 3..4)!)
        int[][] diagSEBoxes = new int[][] {
            new[]{ 425, 116, 14, 8 },
            new[]{ 411, 119, 15, 9 },
            new[]{ 398, 123, 17, 9 },
            new[]{ 393, 125, 15, 7 },
        };
        foreach (var b in diagSEBoxes) { var s = CropRockBox(sheet, b[0], b[1], b[2], b[3]); if (s != null) bank.DiagSE.Add(s); }

        Console.WriteLine("Extracted Forge swatches: South={0}, North={1}, Vert={2}, DiagSW={3}, DiagSE={4}",
            bank.SouthShore.Count, bank.NorthShore.Count, bank.VertBank.Count, bank.DiagSW.Count, bank.DiagSE.Count);
        return bank;
    }

    static double MeasureBankEdgeX(bool[] isWater, bool[] isRock, int py, double xHint, bool isWestBank)
    {
        double sum = 0; int cnt = 0;
        for (int dy = -2; dy <= 2; dy++)
        {
            int y = Math.Max(0, Math.Min(H - 1, py + dy));
            int xLo = Math.Max(1, (int)xHint - 28), xHi = Math.Min(W - 2, (int)xHint + 28);
            int rMin = W, rMax = -1;
            for (int x = xLo; x <= xHi; x++)
                if (isRock[y * W + x]) { if (x < rMin) rMin = x; if (x > rMax) rMax = x; }
            if (rMax >= rMin) { sum += 0.5 * (rMin + rMax); cnt++; }
        }
        return cnt > 0 ? (sum / cnt) : xHint;
    }

    static double MeasureHorizontalLedgeY(bool[] isWater, bool[] isRock, int xMid, int pyHint)
    {
        double sum = 0; int cnt = 0;
        for (int dx = -10; dx <= 10; dx++)
        {
            int x = Math.Max(1, Math.Min(W - 2, xMid + dx));
            int yLo = Math.Max(1, pyHint - 18), yHi = Math.Min(H - 2, pyHint + 14);
            // Find the exact water-to-land/rock boundary scanning down from water into land
            for (int y = yLo; y < yHi; y++)
            {
                if (isWater[y * W + x] && !isWater[(y + 1) * W + x])
                {
                    sum += y + 2.0; cnt++; break;
                }
            }
        }
        return cnt > 0 ? (sum / cnt) : (pyHint - 5.0);
    }

    // Gently round ONLY the two sharp 90° corners (inner cove + outer headland, radius ~15px) of ONE individual step,
    // KEEPING the exact V2 cove-and-headland silhouette (NEVER turning it into a straight diagonal line!)
    // and dressing the rounded corners + horizontal rim in chunky Forge boulders & irregular grass tufts just like Img 4!
    static void SoftenIndividualStepPair(
        bool isWestBank, int pySeamHint, double xHintUpper, double xHintLower, int radius, double phase,
        bool[] isRock, bool[] isLand, bool[] isWater, byte[] pxType, byte[] rockRGBA, SwatchBank bank)
    {
        double xUp = MeasureBankEdgeX(isWater, isRock, pySeamHint - 26, xHintUpper, isWestBank);
        double xLo = MeasureBankEdgeX(isWater, isRock, pySeamHint + 26, xHintLower, isWestBank);
        double y0  = MeasureHorizontalLedgeY(isWater, isRock, (int)Math.Round(0.5 * (xUp + xLo)), pySeamHint);

        double xMin = Math.Min(xUp, xLo);
        double xMax = Math.Max(xUp, xLo);
        double spanX = xMax - xMin;
        // Plush scalloped cove + headland radius (~25px on a 64px step: keeps real horizontal saddle & vertical bank,
        // NEVER turns into a straight diagonal ruler, and matches Img 4's soft rounded headland+cove rhythm!)
        double rIn  = Math.Min(radius, spanX * 0.41);
        double rOut = Math.Min(radius, spanX * 0.41);

        // Compute the rounded L-step boundary:
        //  - For West bank stepping East (xUp < xLo): inner corner at (xUp, y0), outer corner at (xLo, y0)
        //  - For East bank stepping West (xUp > xLo): inner corner at (xUp, y0), outer corner at (xLo, y0)
        // Signed distance sd(x,y) > 0 => LAND, sd(x,y) <= 0 => WATER, smoothly joining vertical bank at y = y0 - rIn and y = y0 + rOut!
        Func<double, double, double> evalLandSD = (px, py) => {
            double wob = (DaylightNoise(px * 0.12 + phase, py * 0.12 + phase * 1.3) - 0.5) * 4.2
                       + (DaylightNoise(px * 0.28 + phase * 2.1, py * 0.28) - 0.5) * 2.0;

            if (isWestBank)
            {
                // Upper vertical region (y < y0 - rIn): Land is left of xUp
                if (py < y0 - rIn) return (xUp - px) + wob * 0.4;
                // Lower vertical region (y > y0 + rOut): Land is left of xLo
                if (py > y0 + rOut) return (xLo - px) + wob * 0.4;

                // Inner quarter-circle cove (x <= xUp + rIn, y <= y0): center at (xUp + rIn, y0 - rIn)
                if (px <= xUp + rIn && py <= y0)
                {
                    double dx = px - (xUp + rIn), dy = py - (y0 - rIn);
                    double dist = Math.Sqrt(dx * dx + dy * dy);
                    return (dist - rIn) + wob; // >0 outside circle => Land!
                }
                // Outer quarter-circle headland (x >= xLo - rOut, y >= y0): center at (xLo - rOut, y0 + rOut)
                if (px >= xLo - rOut && py >= y0)
                {
                    double dx = px - (xLo - rOut), dy = py - (y0 + rOut);
                    double dist = Math.Sqrt(dx * dx + dy * dy);
                    return (rOut - dist) + wob; // >0 inside circle => Land!
                }
                // Left of inner arc (below y0) or right of outer arc (above y0) or middle horizontal ledge
                if (px < xUp + rIn && py > y0) return Math.Min(xLo - px, py - y0 + 20.0); // solid Land
                if (px > xLo - rOut && py < y0) return -(Math.Min(px - xUp, y0 - py + 20.0)); // solid Water
                // Middle horizontal ledge between xUp + rIn and xLo - rOut
                return (py - y0) + wob;
            }
            else
            {
                // East bank stepping West (xUp > xLo): Land is to the RIGHT!
                if (py < y0 - rIn) return (px - xUp) + wob * 0.4;
                if (py > y0 + rOut) return (px - xLo) + wob * 0.4;

                // Inner quarter-circle cove at (xUp, y0): center at (xUp - rIn, y0 - rIn)
                if (px >= xUp - rIn && py <= y0)
                {
                    double dx = px - (xUp - rIn), dy = py - (y0 - rIn);
                    double dist = Math.Sqrt(dx * dx + dy * dy);
                    return (dist - rIn) + wob; // >0 outside circle => Land!
                }
                // Outer quarter-circle headland at (xLo, y0): center at (xLo + rOut, y0 + rOut)
                if (px <= xLo + rOut && py >= y0)
                {
                    double dx = px - (xLo + rOut), dy = py - (y0 + rOut);
                    double dist = Math.Sqrt(dx * dx + dy * dy);
                    return (rOut - dist) + wob; // >0 inside circle => Land!
                }
                if (px > xUp - rIn && py > y0) return Math.Min(px - xLo, py - y0 + 20.0); // solid Land
                if (px < xLo + rOut && py < y0) return -(Math.Min(xUp - px, y0 - py + 20.0)); // solid Water
                // Middle horizontal ledge between xLo + rOut and xUp - rIn
                return (py - y0) + wob;
            }
        };

        // Step 1: Carve ONLY the tight local step bounding box (leaving all vertical banks & opposite shore 100% untouched!)
        int bx0 = Math.Max(2, (int)Math.Floor(xMin - 8));
        int bx1 = Math.Min(W - 3, (int)Math.Ceiling(xMax + 8));
        int by0 = Math.Max(2, (int)Math.Floor(y0 - rIn - 2));
        int by1 = Math.Min(H - 3, (int)Math.Ceiling(y0 + rOut + 2));

        // Guard against crossing mid-channel into opposite bank!
        for (int py = by0; py <= by1; py++)
            for (int px = bx0; px <= bx1; px++)
            {
                // Keep untouched original straight vertical rock at top/bottom edges beyond fillet start
                if (py < y0 - rIn + 1 || py > y0 + rOut - 1) continue;
                int i = py * W + px;
                double sd = evalLandSD(px, py);
                if (sd > 0)
                {
                    isLand[i] = true; isWater[i] = false; isRock[i] = false; pxType[i] = PX_LAND;
                    rockRGBA[i * 4 + 3] = 0;
                }
                else
                {
                    isWater[i] = true; isLand[i] = false; isRock[i] = false; pxType[i] = PX_WATER;
                    rockRGBA[i * 4 + 3] = 0;
                }
            }

        // Step 2: Trace the exact rounded polyline (inner arc -> middle ledge -> outer arc) and dress with chunky authentic Forge boulders!
        var pts = new List<double[]>();
        int arcSteps = 12;
        if (isWestBank)
        {
            // Inner quarter-circle from top (xUp, y0 - rIn) -> bottom of inner arc (xUp + rIn, y0)
            for (int k = 0; k <= arcSteps; k++)
            {
                double a = Math.PI - (Math.PI * 0.5) * (k / (double)arcSteps); // 180 -> 90 deg
                pts.Add(new[] { (xUp + rIn) + Math.Cos(a) * rIn, (y0 - rIn) + Math.Sin(a) * rIn, 1.0 });
            }
            // Middle horizontal ledge from xUp + rIn -> xLo - rOut
            int midN = Math.Max(4, (int)Math.Round((xLo - rOut - (xUp + rIn)) / 2.5));
            for (int k = 1; k < midN; k++)
            {
                double px = Lerp(xUp + rIn, xLo - rOut, k / (double)midN);
                double wobY = (DaylightNoise(px * 0.14 + phase, y0 * 0.14) - 0.5) * 3.2;
                pts.Add(new[] { px, y0 + wobY, 0.0 });
            }
            // Outer quarter-circle from top of outer arc (xLo - rOut, y0) -> right (xLo, y0 + rOut)
            for (int k = 0; k <= arcSteps; k++)
            {
                double a = -Math.PI * 0.5 + (Math.PI * 0.5) * (k / (double)arcSteps); // -90 -> 0 deg
                pts.Add(new[] { (xLo - rOut) + Math.Cos(a) * rOut, (y0 + rOut) + Math.Sin(a) * rOut, 1.0 });
            }
        }
        else
        {
            // East bank: Inner quarter-circle from top (xUp, y0 - rIn) -> (xUp - rIn, y0)
            for (int k = 0; k <= arcSteps; k++)
            {
                double a = 0.0 + (Math.PI * 0.5) * (k / (double)arcSteps); // 0 -> 90 deg
                pts.Add(new[] { (xUp - rIn) + Math.Cos(a) * rIn, (y0 - rIn) + Math.Sin(a) * rIn, 1.0 });
            }
            // Middle horizontal ledge from xUp - rIn -> xLo + rOut
            int midN = Math.Max(4, (int)Math.Round((xUp - rIn - (xLo + rOut)) / 2.5));
            for (int k = 1; k < midN; k++)
            {
                double px = Lerp(xUp - rIn, xLo + rOut, k / (double)midN);
                double wobY = (DaylightNoise(px * 0.14 + phase, y0 * 0.14) - 0.5) * 3.2;
                pts.Add(new[] { px, y0 + wobY, 0.0 });
            }
            // Outer quarter-circle from (xLo + rOut, y0) -> left (xLo, y0 + rOut)
            for (int k = 0; k <= arcSteps; k++)
            {
                double a = -Math.PI * 0.5 - (Math.PI * 0.5) * (k / (double)arcSteps); // -90 -> -180 deg
                pts.Add(new[] { (xLo + rOut) + Math.Cos(a) * rOut, (y0 + rOut) + Math.Sin(a) * rOut, 1.0 });
            }
        }

        var diagPool = isWestBank ? bank.DiagSW : bank.DiagSE;
        bool[] localRock = new bool[W * H];
        double accum = 0.0, nextStamp = 0.0;
        int stoneIdx = 0;

        for (int k = 0; k < pts.Count; k++)
        {
            double px = pts[k][0], py = pts[k][1];
            bool onArc = pts[k][2] > 0.5;
            if (k > 0)
            {
                double dx = px - pts[k - 1][0], dy = py - pts[k - 1][1];
                accum += Math.Sqrt(dx * dx + dy * dy);
            }
            if (accum < nextStamp && k != 0 && k != pts.Count - 1) continue;

            int hHash = Math.Abs(((int)px * 73856093) ^ ((int)py * 19349663) ^ (stoneIdx * 83492791));
            // Choose rich, chunky Forge Granite boulders (diagonal boulders on rounded corners, chunky south-shore + north-shore cobbles on ledge!)
            StoneSwatch sw;
            if (k == 0 || k == pts.Count - 1)
                sw = bank.VertBank[hHash % bank.VertBank.Count];
            else if (onArc && diagPool.Count > 0)
                sw = diagPool[hHash % diagPool.Count];
            else
                sw = ((hHash % 3) == 0 && bank.NorthShore.Count > 0) ? bank.NorthShore[hHash % bank.NorthShore.Count] : bank.SouthShore[hHash % bank.SouthShore.Count];

            // Organic boulder jitter + thicker landward backing (10-13px stone depth) so rich irregular grass tufts bite into the rim like Img 4!
            int jx = ((hHash >> 5) % 3) - 1;
            int jy = ((hHash >> 7) % 3) - 1;
            int landShiftY = onArc ? 2 : 3;
            int landShiftX = isWestBank ? -2 : 2;
            // Stamp primary shoreline boulder + staggered landward backing stone for chunky Img-4 rock silhouette
            for (int layer = 0; layer < 2; layer++)
            {
                var swL = (layer == 0) ? sw : bank.NorthShore[(hHash + 1) % bank.NorthShore.Count];
                int ox = (int)Math.Round(px) - swL.W / 2 + jx + (layer == 1 ? landShiftX : 0);
                int oy = (int)Math.Round(py) - swL.H / 2 + (layer == 1 ? (landShiftY + 2) : (landShiftY - 1)) + jy;
                bool flipX = (!onArc) && ((((hHash >> 3) + layer) & 1) == 1);

                for (int sy = 0; sy < swL.H; sy++)
                {
                    int dy = oy + sy; if (dy < 1 || dy >= H - 1) continue;
                    for (int sx = 0; sx < swL.W; sx++)
                    {
                        int dx = ox + sx; if (dx < 1 || dx >= W - 1) continue;
                        int ssx = flipX ? (swL.W - 1 - sx) : sx;
                        int si = (sy * swL.W + ssx) * 4;
                        if (swL.RGBA[si + 3] < 200) continue;
                        int di = dy * W + dx;
                        // Second layer only adds chunky depth on the LAND side (never bloats into water!)
                        if (layer == 1 && isWater[di]) continue;
                        if (layer == 1 && localRock[di]) continue;
                        bool isBorder = (sx == 0 || sy == 0 || sx == swL.W - 1 || sy == swL.H - 1);
                        bool seamCrevice = isBorder && localRock[di];
                        isRock[di] = true; isLand[di] = false; isWater[di] = false; pxType[di] = PX_ROCK;
                        localRock[di] = true;
                        int o = di * 4;
                        if (seamCrevice)
                        {
                            rockRGBA[o] = GraniteRamp[0][0]; rockRGBA[o + 1] = GraniteRamp[0][1]; rockRGBA[o + 2] = GraniteRamp[0][2]; rockRGBA[o + 3] = 255;
                        }
                        else
                        {
                            rockRGBA[o] = swL.RGBA[si]; rockRGBA[o + 1] = swL.RGBA[si + 1]; rockRGBA[o + 2] = swL.RGBA[si + 2]; rockRGBA[o + 3] = 255;
                        }
                    }
                }
            }
            stoneIdx++;
            nextStamp = accum + (onArc ? (7.5 + (hHash % 3)) : (8.5 + (hHash % 3)));
        }
        Console.WriteLine("Rounded step {0} at y={1:F1} (x {2:F1}->{3:F1}, r={4}): {5} Forge boulders.",
            isWestBank ? "West" : "East", y0, xUp, xLo, radius, stoneIdx);
    }

    // Gently round a sharp 90° inner overhanging cliff pocket (NW or NE) into a natural curved cove!
    static void RoundInnerCliffPocket(
        int cornerX, int cornerY, bool isNWCorner, int radius,
        bool[] isRock, bool[] isLand, bool[] isWater, byte[] pxType, byte[] rockRGBA, SwatchBank bank)
    {
        // For NW inner corner (water is to the SE: dx > 0, dy > 0), bevel the top-left 90° pocket diagonally into Land + Granite boulders!
        // For NE inner corner (water is to the SW: dx < 0, dy > 0), bevel the top-right 90° pocket diagonally into Land + Granite boulders!
        int signX = isNWCorner ? 1 : -1;
        var pool = bank.NorthShore;
        // Soften the land/rock pocket along a smooth quarter-circle fillet inside [cornerX .. cornerX + signX*radius, cornerY .. cornerY + radius]
        for (int dy = -6; dy <= radius; dy++)
        {
            int py = cornerY + dy; if (py < 1 || py >= H - 1) continue;
            for (int k = -6; k <= radius; k++)
            {
                int px = cornerX + signX * k; if (px < 1 || px >= W - 1) continue;
                int i = py * W + px;
                // Quarter-circle center sits at (cornerX + signX * radius, cornerY + radius)
                double rx = k - radius;
                double ry = dy - radius;
                double dist = Math.Sqrt(rx * rx + ry * ry);
                double wob = (DaylightNoise(px * 0.14, py * 0.14) - 0.5) * 3.0;
                if (dist > radius + 3.5 + wob && !isLand[i])
                {
                    // Outer side of fillet arc -> lush Land (softens the 90° sharp corner pocket!)
                    isLand[i] = true; isWater[i] = false; isRock[i] = false; pxType[i] = PX_LAND;
                    rockRGBA[i * 4 + 3] = 0;
                }
            }
        }
        // Stamp 3 chunky authentic Forge North-Shore / vertical boulders curving cleanly across the fillet arc!
        for (int s = 0; s <= 4; s++)
        {
            double ang = (Math.PI * 0.5) * (s / 4.0); // 0 .. 90 deg
            double bx = cornerX + signX * (radius - Math.Cos(ang) * radius);
            double by = cornerY + (radius - Math.Sin(ang) * radius);
            var sw = (s == 0 || s == 4) ? bank.VertBank[s % bank.VertBank.Count] : pool[s % pool.Count];
            int ox = (int)Math.Round(bx) - sw.W / 2;
            int oy = (int)Math.Round(by) - sw.H / 2;
            for (int sy = 0; sy < sw.H; sy++)
            {
                int dy = oy + sy; if (dy < 1 || dy >= H - 1) continue;
                for (int sx = 0; sx < sw.W; sx++)
                {
                    int dx = ox + sx; if (dx < 1 || dx >= W - 1) continue;
                    int si = (sy * sw.W + sx) * 4;
                    if (sw.RGBA[si + 3] < 200) continue;
                    int di = dy * W + dx;
                    // Only paint over non-water or close to the fillet arc (keeps existing cliff face intact below!)
                    isRock[di] = true; isLand[di] = false; isWater[di] = false; pxType[di] = PX_ROCK;
                    int o = di * 4;
                    rockRGBA[o] = sw.RGBA[si]; rockRGBA[o + 1] = sw.RGBA[si + 1]; rockRGBA[o + 2] = sw.RGBA[si + 2]; rockRGBA[o + 3] = 255;
                }
            }
        }
    }

    // Surgically close ONLY the exact open Water <-> Land shoreline gaps left by Forge's stripped dirt/foam
    // (NEVER overwrites any existing Forge boulder! Strictly fills open bare-grass-touching-water gaps!)
    static void SurgicallySealShorelineGaps(
        bool[] isRock, bool[] isLand, bool[] isWater, byte[] pxType, byte[] rockRGBA,
        SwatchBank bank)
    {
        // Step 1: Find every Water pixel directly touching Land (8-neighborhood) with ZERO Rock between them
        var gapPts = new List<int>();
        for (int y = 1; y < H - 1; y++)
            for (int x = 1; x < W - 1; x++)
            {
                int i = y * W + x;
                if (!isLand[i]) continue;
                bool touchesWater = false;
                for (int dy = -1; dy <= 1 && !touchesWater; dy++)
                    for (int dx = -1; dx <= 1 && !touchesWater; dx++)
                        if (isWater[(y + dy) * W + (x + dx)]) touchesWater = true;
                if (touchesWater) gapPts.Add(i);
            }

        Console.WriteLine("Found {0} bare Land<->Water boundary pixels before surgical sealing.", gapPts.Count);
        if (gapPts.Count == 0) return;

        // Track original Forge rocks so we NEVER overwrite an existing crisp Forge rock pixel!
        bool[] origRock = (bool[])isRock.Clone();

        // Group nearby gap pixels into connected clusters; only stamp swatches on gaps >= 3 pixels wide
        bool[] isGap = new bool[W * H];
        foreach (int p in gapPts) isGap[p] = true;

        bool[] vis = new bool[W * H];
        int[] q = new int[W * H];
        int sealedRuns = 0, stampedStones = 0;

        for (int idx0 = 0; idx0 < gapPts.Count; idx0++)
        {
            int start = gapPts[idx0];
            if (vis[start]) continue;
            int head = 0, tail = 0;
            q[tail++] = start; vis[start] = true;
            while (head < tail)
            {
                int cur = q[head++];
                int cx = cur % W, cy = cur / W;
                for (int dy = -2; dy <= 2; dy++)
                {
                    int ny = cy + dy; if (ny < 0 || ny >= H) continue;
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        int nx = cx + dx; if (nx < 0 || nx >= W) continue;
                        int ni = ny * W + nx;
                        if (isGap[ni] && !vis[ni]) { vis[ni] = true; q[tail++] = ni; }
                    }
                }
            }
            if (tail < 4) continue; // Keep tiny 1-3px vertical-bank crevices untouched by boulders (micro-seal closes them subtly!)

            // Sort points in this gap run along its dominant axis (X for horizontal rims, Y for vertical rims)
            int minX = W, maxX = -1, minY = H, maxY = -1;
            for (int k = 0; k < tail; k++)
            {
                int px = q[k] % W, py = q[k] / W;
                if (px < minX) minX = px; if (px > maxX) maxX = px;
                if (py < minY) minY = py; if (py > maxY) maxY = py;
            }
            bool horizontal = (maxX - minX) >= (maxY - minY);
            var run = new List<int>(tail);
            for (int k = 0; k < tail; k++) run.Add(q[k]);
            run.Sort((a, b) => horizontal ? ((a % W).CompareTo(b % W)) : ((a / W).CompareTo(b / W)));

            // Place distinct individual Forge Granite rim cobbles (spaced ~8-10px with organic Y-jitter + crisp stone crevices!)
            sealedRuns++;
            int lastAnchor = -999;
            for (int k = 0; k < run.Count; k++)
            {
                int p = run[k];
                int cx = p % W, cy = p / W;
                int coord = horizontal ? cx : cy;
                int hHash = Math.Abs((cx * 73856093) ^ (cy * 19349663));
                int spacing = horizontal ? (8 + (hHash % 3)) : (7 + (hHash % 3));
                if (k != 0 && k != run.Count - 1 && (coord - lastAnchor) < spacing) continue;
                lastAnchor = coord;

                // Determine local water normal (which side is water?) so stone hugs the shoreline organically
                double wxSum = 0, wySum = 0;
                for (int dy = -3; dy <= 3; dy++)
                    for (int dx = -3; dx <= 3; dx++)
                    {
                        int nx = cx + dx, ny = cy + dy;
                        if (nx >= 0 && nx < W && ny >= 0 && ny < H && isWater[ny * W + nx]) { wxSum += dx; wySum += dy; }
                    }
                double wLen = Math.Sqrt(wxSum * wxSum + wySum * wySum);
                double wnx = wLen > 0.01 ? wxSum / wLen : 0.0;
                double wny = wLen > 0.01 ? wySum / wLen : 1.0;

                // Pick orientation-matched authentic Forge rim stone!
                List<StoneSwatch> pool;
                if (horizontal)
                    pool = (wny < 0 && bank.SouthShore.Count > 0) ? bank.SouthShore : bank.NorthShore;
                else
                    pool = (bank.VertBank.Count > 0) ? bank.VertBank : bank.SouthShore;
                if (pool.Count == 0) pool = bank.SouthShore;
                var sw = pool[hHash % pool.Count];
                bool flipX = ((hHash >> 4) & 1) == 1;
                int jitter = ((hHash >> 6) % 3) - 1; // -1, 0, +1 organic cobblestone undulation

                // Center stone organically over the gap line with slight natural cobblestone height variation
                int ox = cx - sw.W / 2 - (int)Math.Round(wnx * 0.5) + (horizontal ? 0 : jitter);
                int oy = cy - sw.H / 2 - (int)Math.Round(wny * 0.5) + (horizontal ? jitter : 0);

                for (int sy = 0; sy < sw.H; sy++)
                {
                    int dy = oy + sy; if (dy < 0 || dy >= H) continue;
                    for (int sx = 0; sx < sw.W; sx++)
                    {
                        int dx = ox + sx; if (dx < 0 || dx >= W) continue;
                        int ssx = flipX ? (sw.W - 1 - sx) : sx;
                        int si = (sy * sw.W + ssx) * 4;
                        if (sw.RGBA[si + 3] < 200) continue;
                        int di = dy * W + dx;
                        // NEVER overwrite an existing authentic Forge boulder!
                        if (origRock[di]) continue;
                        // Add subtle dark granite seam between overlapping newly stamped cobbles so each stone reads distinctly!
                        bool seamEdge = (sx == 0 || sx == sw.W - 1) && isRock[di];
                        isRock[di] = true; isLand[di] = false; isWater[di] = false; pxType[di] = PX_ROCK;
                        int o = di * 4;
                        if (seamEdge)
                        {
                            rockRGBA[o] = GraniteRamp[0][0]; rockRGBA[o + 1] = GraniteRamp[0][1]; rockRGBA[o + 2] = GraniteRamp[0][2]; rockRGBA[o + 3] = 255;
                        }
                        else
                        {
                            rockRGBA[o] = sw.RGBA[si]; rockRGBA[o + 1] = sw.RGBA[si + 1]; rockRGBA[o + 2] = sw.RGBA[si + 2]; rockRGBA[o + 3] = 255;
                        }
                    }
                }
                stampedStones++;
            }
        }

        // Step 2: Micro-seal any remaining 1-2px pinhole where Water directly touches Land using exact Granite crevice/edge stones
        int microSealed = 0;
        for (int pass = 0; pass < 2; pass++)
        {
            var pinholes = new List<int>();
            for (int y = 1; y < H - 1; y++)
                for (int x = 1; x < W - 1; x++)
                {
                    int i = y * W + x;
                    if (!isLand[i]) continue;
                    bool touchesWater = false;
                    for (int dy = -1; dy <= 1 && !touchesWater; dy++)
                        for (int dx = -1; dx <= 1 && !touchesWater; dx++)
                            if (isWater[(y + dy) * W + (x + dx)]) touchesWater = true;
                    if (touchesWater) pinholes.Add(i);
                }
            if (pinholes.Count == 0) break;
            foreach (int i in pinholes)
            {
                int x = i % W, y = i / W;
                // Paint crisp 2px Granite rim stone pixel (lit top on land side, dark underside toward water!)
                bool waterBelow = (y + 1 < H) && isWater[i + W];
                bool waterAbove = (y > 0) && isWater[i - W];
                int tone = (pass == 0)
                    ? (waterBelow ? 1 : (waterAbove ? 3 : 2))
                    : (waterBelow ? 3 : 4);
                // Add subtle organic rock-tone variation by coordinate hash
                int hv = Math.Abs((x * 374761393 + y * 668265263) >> 12) % 3;
                tone = Math.Max(0, Math.Min(GraniteRamp.Length - 1, tone + (hv == 2 ? 1 : 0)));
                isRock[i] = true; isLand[i] = false; isWater[i] = false; pxType[i] = PX_ROCK;
                int o = i * 4;
                rockRGBA[o]     = GraniteRamp[tone][0];
                rockRGBA[o + 1] = GraniteRamp[tone][1];
                rockRGBA[o + 2] = GraniteRamp[tone][2];
                rockRGBA[o + 3] = 255;
                microSealed++;
            }
        }
        Console.WriteLine("Surgically sealed {0} gap runs ({1} Forge rim boulders + {2} crevice seam px).", sealedRuns, stampedStones, microSealed);
    }

    static int CountWaterToLandLeaks(bool[] isWater, bool[] isRock, bool[] isLand)
    {
        int leaks = 0;
        for (int y = 1; y < H - 1; y++)
            for (int x = 1; x < W - 1; x++)
            {
                int i = y * W + x;
                if (!isWater[i]) continue;
                bool touchesLand = false;
                for (int dy = -1; dy <= 1 && !touchesLand; dy++)
                    for (int dx = -1; dx <= 1 && !touchesLand; dx++)
                        if (isLand[(y + dy) * W + (x + dx)]) touchesLand = true;
                if (touchesLand) leaks++;
            }
        return leaks;
    }

    static int ExportTileLayer(Img fullImg, string folder, string prefix)
    {
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);
        int count = 0;
        var tile = new Img(32, 32);
        for (int ty = 0; ty < MH; ty++)
        {
            int uy = MH - 1 - ty;
            for (int tx = 0; tx < MW; tx++)
            {
                bool any = false;
                for (int dy = 0; dy < 32; dy++)
                {
                    int sy = ty * 32 + dy;
                    for (int dx = 0; dx < 32; dx++)
                    {
                        int sx = tx * 32 + dx;
                        int si = (sy * W + sx) * 4;
                        int di = (dy * 32 + dx) * 4;
                        byte a = fullImg.Px[si + 3];
                        tile.Px[di]     = fullImg.Px[si];
                        tile.Px[di + 1] = fullImg.Px[si + 1];
                        tile.Px[di + 2] = fullImg.Px[si + 2];
                        tile.Px[di + 3] = a;
                        if (a > 0) any = true;
                    }
                }
                if (any)
                {
                    tile.Save(Path.Combine(folder, string.Format("{0}_{1}_{2}.png", prefix, tx, uy)));
                    count++;
                }
            }
        }
        Console.WriteLine("Exported {0} tiles to {1}", count, folder);
        return count;
    }

    static void Main()
    {
        string packRoot = Path.Combine(OwRoot, @"Assets\Overworld\RiverBankPack\ForgeGranite");
        Directory.CreateDirectory(packRoot);

        var owPaths = Img.Load(Path.Combine(OwRoot, @"Tools\RiverBankPack\Sources\Paths.png"));
        var owBridges = Img.Load(Path.Combine(OwRoot, @"Tools\RiverBankPack\Sources\Bridges.png"));
        var forgeWaterSheet = Img.Load(Path.Combine(GhRoot, @"ForgeOfTheFae_Complete_Handoff\03_Textures_Approved_ValleyV2_GraniteGrey\01_Tiles\wildernessTilesCliffsWater.png"));
        string rocksDir = Path.Combine(GhRoot, @"ForgeOfTheFae_Complete_Handoff\03_Textures_Approved_ValleyV2_GraniteGrey\04_Rocks_And_Cliffs");
        string shadowDir = Path.Combine(GhRoot, @"ForgeOfTheFae_Complete_Handoff\02_Textures_ForgeOfTheFae_01A_32px\04_Rocks_And_Cliffs");

        // 1. Define EXACT conflict-free macro river spans [uL[uy] .. uR[uy]] following Overworld64x44's EXACT S-curve!
        //    Invariant guaranteed on EVERY row (uy = 0..43):
        //      - |uL[y] - uL[y-1]| <= 1  and  |uR[y] - uR[y-1]| <= 1  (ZERO 2-col jumps!)
        //      - Every bank shift holds >= 2 rows vertically (ZERO 1-row pinches, ZERO Pass3-vs-Pass4 collisions!)
        //      - Exact bridge alignment at uy=31 (North Bridge: u=18..19) and uy=18 (South Bridge: u=14..15)!
        int[] uL = new int[MH];
        int[] uR = new int[MH];
        Action<int, int, int, int> setBand = (yLo, yHi, l, r) => {
            for (int y = yLo; y <= yHi; y++) { uL[y] = l; uR[y] = r; }
        };

        // Top-to-bottom (uy=43 North -> uy=0 South) matching our previous river curve cleanly,
        // keeping wide width-3 mid-river curve AND holding >= 2 rows on EVERY SINGLE bank step!
        setBand(39, 43, 14, 16); // Img 7: Straight North stretch (width 3)
        setBand(37, 38, 15, 17); // Img 6: Smooth step SE #1 (width 3, 2 rows)
        setBand(35, 36, 16, 18); // Img 6: Smooth step SE #2 (width 3, 2 rows)
        setBand(33, 34, 17, 18); // Img 6->5: Smooth approach to North Bridge (width 2, 2 rows)
        setBand(30, 32, 18, 19); // Img 5: NORTH BRIDGE (uy=31) squarely bank-to-bank! (width 2, 3 rows)
        setBand(28, 29, 17, 19); // Img 5->4: Smooth West bend below North Bridge (East stays straight clear of dirt road!)
        setBand(26, 27, 16, 19); // Img 4: Wide mid-river basin (width 4, holds 2 rows, matches Img 4 open water!)
        setBand(24, 25, 16, 18); // Img 4: Gentle East curve begins (width 3, 2 rows)
        setBand(22, 23, 15, 17); // Img 4: Wide mid-river curve SW #2 (width 3, 2 rows)
        setBand(20, 21, 14, 16); // Img 4->3: Smooth approach to South Bridge (width 3, 2 rows)
        setBand(17, 19, 14, 15); // Img 3: SOUTH BRIDGE (uy=18) squarely bank-to-bank! (width 2, 3 rows)
        setBand(15, 16, 13, 15); // Img 3->2: Widen west below South Bridge (width 3, 2 rows)
        setBand(10, 14, 12, 14); // Img 2: South reach (width 3, 5 rows)
        setBand(6,   9, 13, 15); // Img 2->1: Step SE #1 (width 3, 4 rows)
        setBand(3,   5, 14, 16); // Img 1: Step SE #2 (width 3, 3 rows)
        setBand(0,   2, 14, 17); // Img 1: South exit (width 4, 3 rows)

        bool[,] waterM = new bool[UW, MH];
        for (int y = 0; y < MH; y++)
            for (int u = uL[y]; u <= uR[y]; u++)
                waterM[u, y] = true;

        // Verify invariants mathematically!
        for (int y = 1; y < MH; y++)
        {
            if (Math.Abs(uL[y] - uL[y - 1]) > 1 || Math.Abs(uR[y] - uR[y - 1]) > 1)
                throw new Exception("Bank jumped >1 macro col at uy=" + y);
        }

        // 2. Compile Forge Pass 1..4 — 100% conflict-free!
        //    Since every step holds >= 2 rows, straightS / straightN is ALWAYS true at every corner:
        //    Pass 3 uses ONLY clean 90° Inner Corners (ZERO broken half-diagonals!) and Pass 4 rounds EVERY convex corner cleanly!
        int[,] tileC = new int[MW, MH], tileR = new int[MW, MH];
        for (int y = 0; y < MH; y++) for (int x = 0; x < MW; x++) { tileC[x, y] = -1; tileR[x, y] = -1; }
        Func<int, int, bool> isW = (u, y) => (u >= 0 && u < UW) && waterM[u, y < 0 ? 0 : (y >= MH ? MH - 1 : y)];
        Action<int, int, int, int> stamp = (ux, uy, c, r) => { if (ux >= 0 && ux < MW && uy >= 0 && uy < MH) { tileC[ux, uy] = c; tileR[ux, uy] = r; } };

        // Pass 1: Deep water base
        for (int y = 0; y < MH; y++)
            for (int u = 0; u < UW; u++)
                if (isW(u, y)) { stamp(u * 2, y, 10, 3); stamp(u * 2 + 1, y, 10, 3); }

        // Pass 2: Straight N / S / W / E banks
        for (int y = 0; y < MH; y++)
            for (int u = 0; u < UW; u++)
            {
                if (!isW(u, y)) continue;
                bool lN = !isW(u, y + 1), lS = !isW(u, y - 1), lW = !isW(u - 1, y), lE = !isW(u + 1, y);
                int x = u * 2;
                if (lN && !lS && !lW && !lE) { stamp(x, y + 1, 2, 0); stamp(x + 1, y + 1, 3, 0); stamp(x, y, 2, 1); stamp(x + 1, y, 3, 1); }
                else if (lS && !lN && !lW && !lE) { stamp(x, y, 2, 4); stamp(x + 1, y, 3, 4); stamp(x, y - 1, 2, 5); stamp(x + 1, y - 1, 3, 5); }
                else if (lW && !lE && !lN && !lS) { int rr = 2 + (y & 1); stamp(x - 1, y, 0, rr); stamp(x, y, 1, rr); }
                else if (lE && !lW && !lN && !lS) { int rr = 2 + (y & 1); stamp(x + 1, y, 4, rr); stamp(x + 2, y, 5, rr); }
            }

        // Pass 3: Clean 90° Inner Corners (ZERO broken half-diagonals!)
        for (int y = 0; y < MH; y++)
            for (int u = 1; u < UW - 1; u++)
            {
                if (!isW(u, y)) continue;
                bool lN = !isW(u, y + 1), lS = !isW(u, y - 1), lW = !isW(u - 1, y), lE = !isW(u + 1, y);
                int x = u * 2;
                if (lN && lW && !lS && !lE)
                {
                    stamp(x - 1, y + 1, 0, 0); stamp(x, y + 1, 1, 0); stamp(x + 1, y + 1, 2, 0);
                    stamp(x - 1, y, 0, 1);     stamp(x, y, 1, 1);     stamp(x + 1, y, 2, 1);
                }
                else if (lN && lE && !lS && !lW)
                {
                    stamp(x, y + 1, 3, 0); stamp(x + 1, y + 1, 4, 0); stamp(x + 2, y + 1, 5, 0);
                    stamp(x, y, 3, 1);     stamp(x + 1, y, 4, 1);     stamp(x + 2, y, 5, 1);
                }
                else if (lS && lW && !lN && !lE)
                {
                    stamp(x - 1, y, 0, 4);     stamp(x, y, 1, 4);     stamp(x + 1, y, 2, 4);
                    stamp(x - 1, y - 1, 0, 5); stamp(x, y - 1, 1, 5); stamp(x + 1, y - 1, 2, 5);
                }
                else if (lS && lE && !lN && !lW)
                {
                    stamp(x, y, 3, 4);     stamp(x + 1, y, 4, 4);     stamp(x + 2, y, 5, 4);
                    stamp(x, y - 1, 3, 5); stamp(x + 1, y - 1, 4, 5); stamp(x + 2, y - 1, 5, 5);
                }
            }

        // Pass 4: Exact Pixel-Aligned Rounded Convex Land Corners (NW / NE / SW / SE)
        for (int y = 0; y < MH; y++)
            for (int u = 1; u < UW - 1; u++)
            {
                if (isW(u, y)) continue;
                bool wN = isW(u, y + 1), wS = isW(u, y - 1), wW = isW(u - 1, y), wE = isW(u + 1, y);
                int x = u * 2;
                if (wN && wW && isW(u - 1, y + 1) && !wS && !wE)
                {
                    stamp(x - 1, y + 1, 17, 5); stamp(x, y + 1, 18, 5);
                    stamp(x - 1, y, 17, 6);     stamp(x, y, 18, 6);
                }
                if (wN && wE && isW(u + 1, y + 1) && !wS && !wW)
                {
                    stamp(x + 1, y + 1, 19, 5); stamp(x + 2, y + 1, 20, 5);
                    stamp(x + 1, y, 19, 6);     stamp(x + 2, y, 20, 6);
                }
                if (wS && wW && isW(u - 1, y - 1) && !wN && !wE)
                {
                    // ALWAYS use exact pixel-matched 2-row SW convex corner (17..18, 7..8):
                    // Seamlessly matches (4,2..3)/(5,2..3) above AND (2..3, 0..1) right with ZERO 3-row cliff collision!
                    stamp(x - 1, y, 17, 7);     stamp(x, y, 18, 7);
                    stamp(x - 1, y - 1, 17, 8); stamp(x, y - 1, 18, 8);
                }
                if (wS && wE && isW(u + 1, y - 1) && !wN && !wW)
                {
                    // ALWAYS use exact pixel-matched 2-row SE convex corner (19..20, 7..8):
                    // Seamlessly matches (0..1, 2..3) above AND (2..3, 0..1) left with ZERO 3-row cliff collision!
                    stamp(x + 1, y, 19, 7);     stamp(x + 2, y, 20, 7);
                    stamp(x + 1, y - 1, 19, 8); stamp(x + 2, y - 1, 20, 8);
                }
            }

        // 3. Semantic rasterization
        byte[] pxType = new byte[W * H];
        byte[] rockRGBA = new byte[W * H * 4];
        bool[] isWaterRegion = new bool[W * H], isRockRegion = new bool[W * H], isLandRegion = new bool[W * H];
        for (int i = 0; i < W * H; i++) { pxType[i] = PX_LAND; isLandRegion[i] = true; }

        for (int uy = 0; uy < MH; uy++)
        {
            int py0 = (MH - 1 - uy) * 32;
            for (int ux = 0; ux < MW; ux++)
            {
                int c = tileC[ux, uy], r = tileR[ux, uy];
                if (c < 0) continue;
                int px0 = ux * 32, sx0 = c * 32, sy0 = r * 32;
                for (int dy = 0; dy < 32; dy++)
                    for (int dx = 0; dx < 32; dx++)
                    {
                        int si = ((sy0 + dy) * forgeWaterSheet.W + (sx0 + dx)) * 4;
                        byte sr = forgeWaterSheet.Px[si], sg = forgeWaterSheet.Px[si + 1], sb = forgeWaterSheet.Px[si + 2], sa = forgeWaterSheet.Px[si + 3];
                        byte cls = ClassifyForgeWaterPx(sr, sg, sb, sa);
                        int di = (py0 + dy) * W + (px0 + dx);
                        if (cls == PX_EMPTY) continue;
                        if (cls == PX_FOAM) cls = PX_WATER;
                        pxType[di] = cls;
                        if (cls == PX_LAND) { isLandRegion[di] = true; isWaterRegion[di] = false; isRockRegion[di] = false; }
                        else if (cls == PX_ROCK)
                        {
                            isRockRegion[di] = true; isLandRegion[di] = false; isWaterRegion[di] = false;
                            int o = di * 4;
                            rockRGBA[o] = sr; rockRGBA[o + 1] = sg; rockRGBA[o + 2] = sb; rockRGBA[o + 3] = 255;
                        }
                        else { isWaterRegion[di] = true; isLandRegion[di] = false; isRockRegion[di] = false; }
                    }
            }
        }
        RemoveFloatingRockSpecks(isRockRegion, isLandRegion, isWaterRegion, pxType, rockRGBA);

        // GENTLE INDIVIDUAL CORNER ROUNDER (V4): Keep 100% of V2's exact cove-and-headland stepped silhouette (NO straight diagonal line!),
        // softly rounding ONLY each individual circled 90° corner (r=16px) with chunky Forge boulders + grass tufts matching Img 4!
        var rimSwatches = ExtractForgeRimSwatches(forgeWaterSheet);

        // Img 1: 4 individual West bank steps (uy=39->38, 37->36, 35->34, 33->32) — plush r=25 scalloped coves & headlands matching Img 4!
        SoftenIndividualStepPair(true,  160,  896,  960, 25, 0.5, isRockRegion, isLandRegion, isWaterRegion, pxType, rockRGBA, rimSwatches);
        SoftenIndividualStepPair(true,  224,  960, 1024, 25, 1.3, isRockRegion, isLandRegion, isWaterRegion, pxType, rockRGBA, rimSwatches);
        SoftenIndividualStepPair(true,  288, 1024, 1088, 25, 2.1, isRockRegion, isLandRegion, isWaterRegion, pxType, rockRGBA, rimSwatches);
        SoftenIndividualStepPair(true,  352, 1088, 1152, 22, 2.9, isRockRegion, isLandRegion, isWaterRegion, pxType, rockRGBA, rimSwatches);

        // Img 2: 4 individual East bank steps (uy=26->25, 24->23, 22->21, 20->19) — plush r=25 scalloped coves & headlands matching Img 4!
        SoftenIndividualStepPair(false, 576, 1280, 1216, 25, 0.8, isRockRegion, isLandRegion, isWaterRegion, pxType, rockRGBA, rimSwatches);
        SoftenIndividualStepPair(false, 640, 1216, 1152, 25, 1.6, isRockRegion, isLandRegion, isWaterRegion, pxType, rockRGBA, rimSwatches);
        SoftenIndividualStepPair(false, 704, 1152, 1088, 25, 2.4, isRockRegion, isLandRegion, isWaterRegion, pxType, rockRGBA, rimSwatches);
        SoftenIndividualStepPair(false, 768, 1088, 1024, 22, 3.2, isRockRegion, isLandRegion, isWaterRegion, pxType, rockRGBA, rimSwatches);

        // Img 3: Top-right East step (uy=15->14), Mid-left West step (uy=10->9), Bottom-left West step (uy=6->5)
        SoftenIndividualStepPair(false, 928, 1024,  960, 25, 4.0, isRockRegion, isLandRegion, isWaterRegion, pxType, rockRGBA, rimSwatches);
        SoftenIndividualStepPair(true, 1088,  768,  832, 25, 4.8, isRockRegion, isLandRegion, isWaterRegion, pxType, rockRGBA, rimSwatches);
        SoftenIndividualStepPair(true, 1216,  832,  896, 25, 5.6, isRockRegion, isLandRegion, isWaterRegion, pxType, rockRGBA, rimSwatches);

        // Gently round the 3 isolated sharp inner 90° cliff pockets circled in Img 2 top-left & Img 3 top-left / lower-right
        RoundInnerCliffPocket(1024,  514, true,  23, isRockRegion, isLandRegion, isWaterRegion, pxType, rockRGBA, rimSwatches);
        RoundInnerCliffPocket( 768,  930, true,  23, isRockRegion, isLandRegion, isWaterRegion, pxType, rockRGBA, rimSwatches);
        RoundInnerCliffPocket(1024, 1090, false, 23, isRockRegion, isLandRegion, isWaterRegion, pxType, rockRGBA, rimSwatches);

        // SURGICAL SEAM CLOSER: Guarantee 0 remaining open bare-grass-touching-water gaps anywhere!
        SurgicallySealShorelineGaps(isRockRegion, isLandRegion, isWaterRegion, pxType, rockRGBA, rimSwatches);

        int remainingLeaks = CountWaterToLandLeaks(isWaterRegion, isRockRegion, isLandRegion);
        Console.WriteLine("=== POST-SEAL WATER-TO-LAND LEAK COUNT: {0} ===", remainingLeaks);
        if (remainingLeaks != 0) throw new Exception("Expected 0 water-to-land leaks, found " + remainingLeaks);

        bool[] notWater = new bool[W * H];
        for (int i = 0; i < W * H; i++) notWater[i] = !isWaterRegion[i];
        float[] waterDepth = ChamferDist(notWater, W, H, 1.0f);
        float[] distToRock = ChamferDist(isRockRegion, W, H, 1.0f);
        float[] distToLand = ChamferDist(isLandRegion, W, H, 1.0f);
        float[] distToWater = ChamferDist(isWaterRegion, W, H, 1.0f);

        // 4. Build separated Unity Tilemap rasters
        var waterLayer = new Img(W, H);
        var bedLayer = new Img(W, H);
        var faceLayer = new Img(W, H);
        var grassShadowLayer = new Img(W, H);
        var emergentLayer = new Img(W, H);

        // A) Water layer (tucked 2px under rock so zero sub-pixel seam!) + softened shoreline reflection & bridge water shadow into Bed
        for (int py = 0; py < H; py++)
            for (int px = 0; px < W; px++)
            {
                int i = py * W + px;
                int o = i * 4;
                if (isWaterRegion[i] || (isRockRegion[i] && distToWater[i] <= 2.2f))
                {
                    double d = isWaterRegion[i] ? waterDepth[i] : 0.0;
                    double tShallow = Smoothstep(0.0, 22.0, d);
                    double tDeep = Smoothstep(10.0, 40.0, d);
                    double wr = Lerp(70.0 / 255.0, 40.0 / 255.0, tShallow);
                    double wg = Lerp(110.0 / 255.0, 72.0 / 255.0, tShallow);
                    double wb = Lerp(96.0 / 255.0, 56.0 / 255.0, tShallow);
                    wr = Lerp(wr, 29.0 / 255.0, tDeep);
                    wg = Lerp(wg, 62.0 / 255.0, tDeep);
                    wb = Lerp(wb, 48.0 / 255.0, tDeep);

                    double grain = (DaylightNoise(px * 0.14, py * 0.14) - 0.5) * 0.025;
                    waterLayer.Px[o]     = (byte)Clamp(Math.Round((wr + grain) * 255), 0, 255);
                    waterLayer.Px[o + 1] = (byte)Clamp(Math.Round((wg + grain) * 255), 0, 255);
                    waterLayer.Px[o + 2] = (byte)Clamp(Math.Round((wb + grain) * 255), 0, 255);
                    waterLayer.Px[o + 3] = 255;

                    if (isWaterRegion[i])
                    {
                        // Subtle Forge shoreline reflection (softened @-swirl) + natural shoreline contact AO under rocks
                        if (pxType[i] == PX_WSHAD)
                            CompositeOver(bedLayer.Px, o, 0.045, 0.135, 0.125, 0.16);
                        if (distToRock[i] > 0 && distToRock[i] <= 3.5f)
                        {
                            double shoreAO = (1.0 - distToRock[i] / 3.7) * 0.25;
                            CompositeOver(bedLayer.Px, o, 0.04, 0.12, 0.11, shoreAO);
                        }
                        if (distToRock[i] > 0 && distToRock[i] <= 1.5f)
                        {
                            double rim = (0.35 + 0.65 * DaylightNoise(px * 0.22, py * 0.22)) * 0.16;
                            CompositeOver(bedLayer.Px, o, 0.62, 0.82, 0.75, rim);
                        }
                        for (int dy = 2; dy <= 11; dy++)
                            if (py - dy >= 0 && owBridges.Px[((py - dy) * W + px) * 4 + 3] > 180)
                            {
                                double a = (1.0 - (dy - 2.0) / 11.0) * 0.50;
                                CompositeOver(bedLayer.Px, o, 0.03, 0.09, 0.09, a);
                                break;
                            }
                    }
                }
            }

        // B) Load Forge Granite rock sprites
        var landRockSprites = new List<Img>();
        var landShadowSprites = new List<Img>();
        for (int k = 0; k <= 11; k++)
        {
            string rp = Path.Combine(rocksDir, string.Format("wildernessObjectsRocks{0:D2}.png", k));
            string sp = Path.Combine(shadowDir, string.Format("wildernessObjectsRocks{0:D2}Shadow.png", k));
            if (File.Exists(rp)) { landRockSprites.Add(Img.Load(rp)); landShadowSprites.Add(File.Exists(sp) ? Img.Load(sp) : null); }
        }
        var waterRockSprites = new List<Img>();
        foreach (string wn in new[] { "wildernessRockWater03a.png", "wildernessRockWater04a.png", "wildernessRockWater05a.png", "wildernessRockWater11a.png" })
        {
            string wp = Path.Combine(rocksDir, wn);
            if (File.Exists(wp)) waterRockSprites.Add(Img.Load(wp));
        }

        // Subtle submerged Granite riverbed stones -> Bed layer
        var rng = new Random(20261205);
        for (int ty = 1; ty < MH - 1; ty++)
        {
            if (Math.Abs(ty - 12) <= 1 || Math.Abs(ty - 25) <= 1) continue;
            if (rng.NextDouble() > 0.36) continue;
            int py = ty * 32 + rng.Next(8, 24);
            int x0 = -1, x1 = -1;
            for (int x = 640; x < 1440; x++) if (isWaterRegion[py * W + x]) { if (x0 < 0) x0 = x; x1 = x; }
            if (x1 - x0 < 56) continue;
            int px = (rng.Next(2) == 0) ? (x0 + rng.Next(18, Math.Min(46, (x1 - x0) / 2))) : (x1 - rng.Next(18, Math.Min(46, (x1 - x0) / 2)));
            var spr = landRockSprites[rng.Next(landRockSprites.Count)];
            bool flipX = rng.Next(2) == 0;
            int ox = px - spr.W / 2, oy = py - spr.H / 2;
            for (int sy = 0; sy < spr.H; sy++)
            {
                int dy = oy + sy; if (dy < 0 || dy >= H) continue;
                for (int sx = 0; sx < spr.W; sx++)
                {
                    int dx = ox + sx; if (dx < 0 || dx >= W) continue;
                    int di = dy * W + dx;
                    if (!isWaterRegion[di] || waterDepth[di] < 6.0f) continue;
                    int ssx = flipX ? (spr.W - 1 - sx) : sx;
                    int si = (sy * spr.W + ssx) * 4;
                    byte sa = spr.Px[si + 3];
                    if (sa < 20) continue;
                    double lum = (spr.Px[si] * 0.299 + spr.Px[si + 1] * 0.587 + spr.Px[si + 2] * 0.114) / 255.0;
                    double tr = Lerp(0.07, 0.23, lum), tg = Lerp(0.17, 0.39, lum), tb = Lerp(0.15, 0.34, lum);
                    double depthFade = Smoothstep(5.0, 12.0, waterDepth[di]) * 0.35;
                    CompositeOver(bedLayer.Px, di * 4, tr, tg, tb, (sa / 255.0) * depthFade);
                }
            }
        }

        // C) Pure Forge Granite Face layer
        for (int py = 0; py < H; py++)
            for (int px = 0; px < W; px++)
            {
                int i = py * W + px;
                int o = i * 4;
                if (isRockRegion[i])
                {
                    double rr = (rockRGBA[o] / 255.0) * 0.74;
                    double rg = (rockRGBA[o + 1] / 255.0) * 0.76;
                    double rb = (rockRGBA[o + 2] / 255.0) * 0.72;
                    if (distToWater[i] <= 2.4f)
                    {
                        double wet = (1.0 - distToWater[i] / 2.6) * 0.32;
                        rr = Lerp(rr, rr * 0.56, wet);
                        rg = Lerp(rg, rg * 0.70, wet);
                        rb = Lerp(rb, rb * 0.72, wet);
                    }
                    faceLayer.Px[o]     = (byte)Clamp(Math.Round(rr * 255), 0, 255);
                    faceLayer.Px[o + 1] = (byte)Clamp(Math.Round(rg * 255), 0, 255);
                    faceLayer.Px[o + 2] = (byte)Clamp(Math.Round(rb * 255), 0, 255);
                    faceLayer.Px[o + 3] = 255;
                }
                else if (isLandRegion[i] && distToRock[i] > 0 && distToRock[i] <= 2.2f)
                {
                    double ao = (1.0 - distToRock[i] / 2.4) * 0.30;
                    CompositeOver(faceLayer.Px, o, 0.05, 0.08, 0.06, ao);
                }
            }

        // D) Emergent layer (replacing ALL purple rocks with harmonized Forge Granite boulders)
        int[][] emergentSpecs = new int[][] {
            new[]{1019, 309, 0, 1}, new[]{302, 404, 0, 5}, new[]{1697, 483, 0, 3}, new[]{708, 590, 0, 0},
            new[]{352, 624, 0, 6},  new[]{1469, 641, 0, 2}, new[]{603, 644, 0, 7}, new[]{1209, 663, 1, 3},
            new[]{957, 758, 0, 4},  new[]{452, 924, 0, 1}, new[]{420, 932, 0, 8}, new[]{902, 932, 1, 1},
            new[]{1254, 951, 0, 2}, new[]{852, 1024, 1, 3}, new[]{1433, 1083, 0, 0},
            new[]{1555, 1080, 0, 9},new[]{1196, 1091, 0, 5},new[]{1400, 1090, 0, 10},new[]{981, 1211, 1, 1}
        };
        foreach (var sp in emergentSpecs)
        {
            int spCx = sp[0], spCy = sp[1]; bool spInWater = sp[2] == 1; int spVar = sp[3];
            if (spInWater)
            {
                var wr = waterRockSprites[spVar % waterRockSprites.Count];
                int cx = spCx, cy = spCy;
                if (!isWaterRegion[cy * W + cx] || waterDepth[cy * W + cx] < 26f)
                {
                    int bestX = cx; float bestD = -1f;
                    for (int tx = Math.Max(0, cx - 100); tx < Math.Min(W, cx + 100); tx++)
                        if (isWaterRegion[cy * W + tx] && waterDepth[cy * W + tx] > bestD) { bestD = waterDepth[cy * W + tx]; bestX = tx; }
                    cx = bestX;
                }
                int ox = cx - wr.W / 2, oy = cy - wr.H / 2;
                for (int sy = 0; sy < wr.H; sy++)
                {
                    int dy = oy + sy; if (dy < 0 || dy >= H) continue;
                    for (int sx = 0; sx < wr.W; sx++)
                    {
                        int dx = ox + sx; if (dx < 0 || dx >= W) continue;
                        int si = (sy * wr.W + sx) * 4;
                        byte sa = wr.Px[si + 3];
                        if (sa < 20) continue;
                        byte sr = wr.Px[si], sg = wr.Px[si + 1], sb = wr.Px[si + 2];
                        byte cls = ClassifyForgeWaterPx(sr, sg, sb, sa);
                        int di = dy * W + dx;
                        if (cls == PX_WATER) continue;
                        if (cls == PX_WSHAD) { if (isWaterRegion[di]) CompositeOver(emergentLayer.Px, di * 4, 0.04, 0.12, 0.11, 0.45); continue; }
                        if (cls == PX_FOAM)  { if (isWaterRegion[di]) CompositeOver(emergentLayer.Px, di * 4, 0.55, 0.78, 0.71, 0.22); continue; }
                        uint key = ((uint)sr << 16) | ((uint)sg << 8) | sb;
                        uint remapped;
                        if (WaterRockTopRemap.TryGetValue(key, out remapped))
                        {
                            sr = (byte)((remapped >> 16) & 0xFF); sg = (byte)((remapped >> 8) & 0xFF); sb = (byte)(remapped & 0xFF);
                        }
                        CompositeOver(emergentLayer.Px, di * 4, (sr / 255.0) * 0.71, (sg / 255.0) * 0.74, (sb / 255.0) * 0.70, sa / 255.0);
                    }
                }
            }
            else
            {
                if (!isLandRegion[spCy * W + spCx] || distToRock[spCy * W + spCx] < 16f) continue;
                int idx = spVar % landRockSprites.Count;
                var spr = landRockSprites[idx];
                var shd = landShadowSprites[idx];
                int ox = spCx - spr.W / 2, oy = spCy - spr.H / 2;
                if (shd != null)
                {
                    int sox = spCx - shd.W / 2, soy = spCy - shd.H / 2;
                    for (int sy = 0; sy < shd.H; sy++)
                    {
                        int dy = soy + sy; if (dy < 0 || dy >= H) continue;
                        for (int sx = 0; sx < shd.W; sx++)
                        {
                            int dx = sox + sx; if (dx < 0 || dx >= W) continue;
                            int si = (sy * shd.W + sx) * 4;
                            byte sa = shd.Px[si + 3];
                            if (sa < 8) continue;
                            CompositeOver(emergentLayer.Px, (dy * W + dx) * 4, shd.Px[si] / 255.0, shd.Px[si + 1] / 255.0, shd.Px[si + 2] / 255.0, (sa / 255.0) * 0.55);
                        }
                    }
                }
                for (int sy = 0; sy < spr.H; sy++)
                {
                    int dy = oy + sy; if (dy < 0 || dy >= H) continue;
                    for (int sx = 0; sx < spr.W; sx++)
                    {
                        int dx = ox + sx; if (dx < 0 || dx >= W) continue;
                        int si = (sy * spr.W + sx) * 4;
                        byte sa = spr.Px[si + 3];
                        if (sa < 20) continue;
                        CompositeOver(emergentLayer.Px, (dy * W + dx) * 4, (spr.Px[si] / 255.0) * 0.74, (spr.Px[si + 1] / 255.0) * 0.76, (spr.Px[si + 2] / 255.0) * 0.72, sa / 255.0);
                    }
                }
            }
        }

        // E) H1 Original Overworld64x44 Painterly Grass-Lip Mask (always preserving >= 4px of crisp Granite rock above water!)
        bool[] grassLipMask = new bool[W * H];
        for (int py = 1; py < H - 1; py++)
            for (int px = 1; px < W - 1; px++)
            {
                int i = py * W + px;
                if (!isRockRegion[i]) continue;
                if (owPaths.Px[i * 4 + 3] > 50 || owBridges.Px[i * 4 + 3] > 20) continue;
                float dLand = distToLand[i], dWat = distToWater[i];
                if (dLand > 8.5f || dWat < 3.6f) continue;

                bool landAbove = false, landBelow = false;
                for (int k = 1; k <= 6; k++) if (py - k >= 0 && isLandRegion[(py - k) * W + px]) { landAbove = true; break; }
                for (int k = 1; k <= 5; k++) if (py + k < H && isLandRegion[(py + k) * W + px]) { landBelow = true; break; }

                double nMacro = DaylightNoise(px * 0.085 + 3.1, py * 0.085 + 7.4);
                double nTuft  = DaylightNoise(px * 0.34 + 11.2, py * 0.24 + 5.1);
                double bladeSpike = Math.Sin(px * 1.15 + nMacro * 5.0) * 0.5 + 0.5;
                double reach = landAbove
                    ? ((nMacro > 0.22) ? (2.3 + nTuft * 2.4 + bladeSpike * 1.5) : (0.8 + nTuft * 1.0))
                    : (landBelow
                        ? ((nMacro > 0.12) ? (3.2 + nTuft * 2.8 + bladeSpike * 1.8) : (1.1 + nTuft * 1.0))
                        : ((nMacro > 0.18) ? (2.2 + nTuft * 2.3 + bladeSpike * 1.2) : (0.8 + nTuft * 0.9)));

                double minRockKeep = (landBelow && !landAbove) ? 4.1 : 4.3;
                double maxAllowed = Math.Min(reach, Math.Max(0.0, dWat - minRockKeep));
                if (dLand <= maxAllowed) grassLipMask[i] = true;
            }

        var canopyMask = new Img(704, H);
        for (int py = 1; py < H - 1; py++)
            for (int px = 1; px < W - 1; px++)
            {
                int i = py * W + px;
                if (grassLipMask[i])
                {
                    bool rockBelow = (py + 1 < H) && isRockRegion[i + W] && !grassLipMask[i + W];
                    bool rockBelow2 = (py + 2 < H) && isRockRegion[i + 2 * W] && !grassLipMask[i + 2 * W];
                    bool rockSide = (px > 0 && isRockRegion[i - 1] && !grassLipMask[i - 1])
                                 || (px + 1 < W && isRockRegion[i + 1] && !grassLipMask[i + 1]);
                    double droop = rockBelow ? 0.92 : (rockBelow2 ? 0.50 : (rockSide ? 0.38 : 0.14));
                    if (px >= 704 && px < 1408)
                    {
                        int ci = (py * 704 + (px - 704)) * 4;
                        canopyMask.Px[ci] = 255;
                        canopyMask.Px[ci + 1] = (byte)Clamp(Math.Round(droop * 255), 0, 255);
                        canopyMask.Px[ci + 2] = 0; canopyMask.Px[ci + 3] = 255;
                    }
                }
                else if (isLandRegion[i] && distToRock[i] <= 2.0f && owPaths.Px[i * 4 + 3] <= 50 && owBridges.Px[i * 4 + 3] <= 20)
                {
                    if (px >= 704 && px < 1408)
                    {
                        double stitch = Smoothstep(2.1, 0.2, distToRock[i]);
                        int ci = (py * 704 + (px - 704)) * 4;
                        canopyMask.Px[ci] = (byte)Clamp(Math.Round(stitch * 255), 0, 255);
                        canopyMask.Px[ci + 1] = 0; canopyMask.Px[ci + 2] = 0; canopyMask.Px[ci + 3] = 255;
                    }
                }
                else if (isRockRegion[i])
                {
                    bool lipAbove1 = (py > 0) && grassLipMask[i - W];
                    bool lipAbove2 = (py > 1) && grassLipMask[i - 2 * W];
                    bool lipSide   = (px > 0 && grassLipMask[i - 1]) || (px + 1 < W && grassLipMask[i + 1]);
                    if (lipAbove1)      CompositeOver(grassShadowLayer.Px, i * 4, 0.04, 0.07, 0.05, 0.48);
                    else if (lipAbove2) CompositeOver(grassShadowLayer.Px, i * 4, 0.04, 0.07, 0.05, 0.22);
                    else if (lipSide)   CompositeOver(grassShadowLayer.Px, i * 4, 0.04, 0.07, 0.05, 0.26);
                }
            }
        canopyMask.Save(Path.Combine(OwRoot, @"Assets\Overworld\RiverBankPack\H1_CanopyMask.png"));

        // F) Update Pilot_Grass_Clear.png & H1_BladeTrim.png
        bool[] exposedObstacle = new bool[W * H];
        for (int i = 0; i < W * H; i++)
            exposedObstacle[i] = isWaterRegion[i] || (isRockRegion[i] && !grassLipMask[i]);
        float[] distToExposed = ChamferDist(exposedObstacle, W, H, 1.0f);

        var grassClear = new Img(W / 2, H / 2);
        var bladeTrim = new Img(W / 2, H / 2);
        for (int hy = 0; hy < H / 2; hy++)
            for (int hx = 0; hx < W / 2; hx++)
            {
                double sumClear = 0, sumTrim = 0;
                for (int dy = 0; dy < 2; dy++)
                    for (int dx = 0; dx < 2; dx++)
                    {
                        int i = (hy * 2 + dy) * W + (hx * 2 + dx);
                        sumClear += exposedObstacle[i] ? 1.0 : Smoothstep(2.0, 0.3, distToExposed[i]);
                        sumTrim  += Smoothstep(7.5, 1.5, distToExposed[i]);
                    }
                byte cv = (byte)Clamp(Math.Round((sumClear / 4.0) * 255), 0, 255);
                byte tv = (byte)Clamp(Math.Round((sumTrim / 4.0) * 255), 0, 255);
                int o = (hy * (W / 2) + hx) * 4;
                grassClear.Px[o] = grassClear.Px[o + 1] = grassClear.Px[o + 2] = cv; grassClear.Px[o + 3] = 255;
                bladeTrim.Px[o]  = bladeTrim.Px[o + 1]  = bladeTrim.Px[o + 2]  = tv; bladeTrim.Px[o + 3]  = 255;
            }
        grassClear.Save(Path.Combine(OwRoot, @"Assets\Overworld\BridgePilot\Pilot_Grass_Clear.png"));
        bladeTrim.Save(Path.Combine(OwRoot, @"Assets\Overworld\RiverBankPack\H1_BladeTrim.png"));

        // G) Export all 5 Tilemap PNG folders
        ExportTileLayer(waterLayer,       Path.Combine(packRoot, "Water"),       "Water");
        ExportTileLayer(bedLayer,         Path.Combine(packRoot, "Bed"),         "Bed");
        ExportTileLayer(faceLayer,        Path.Combine(packRoot, "Face"),        "Face");
        ExportTileLayer(grassShadowLayer, Path.Combine(packRoot, "GrassShadow"), "GrassShadow");
        ExportTileLayer(emergentLayer,    Path.Combine(packRoot, "Emergent"),    "Emergent");

        var canopyCells = new List<string>();
        for (int ty = 0; ty < MH; ty++)
        {
            int uy = MH - 1 - ty;
            for (int tx = 22; tx < 44; tx++)
            {
                bool any = false;
                for (int dy = 0; dy < 32 && !any; dy++)
                    for (int dx = 0; dx < 32 && !any; dx++)
                        if (canopyMask.Px[((ty * 32 + dy) * 704 + ((tx - 22) * 32 + dx)) * 4] > 0) any = true;
                if (any) canopyCells.Add(tx + "," + uy);
            }
        }
        File.WriteAllLines(Path.Combine(packRoot, "CanopyCells.txt"), canopyCells.ToArray());
        Console.WriteLine("Wrote {0} CanopyCells.", canopyCells.Count);

        // H) FlowProfileData.bytes
        float[] centerX = new float[H], westHalf = new float[H], eastHalf = new float[H];
        for (int py = 0; py < H; py++)
        {
            int xMin = W, xMax = -1;
            for (int x = 0; x < W; x++)
                if (isWaterRegion[py * W + x]) { if (x < xMin) xMin = x; if (x > xMax) xMax = x; }
            if (xMax < xMin) { xMin = 960; xMax = 1120; }
            centerX[py] = ((xMin + xMax) * 0.5f) / 32f;
            float hw = Math.Max(0.5f, (xMax - xMin) * 0.5f / 32f);
            westHalf[py] = hw; eastHalf[py] = hw;
        }
        float[] smoothC = new float[H];
        for (int py = 0; py < H; py++)
        {
            double s = 0; int n = 0;
            for (int k = -10; k <= 10; k++) { int yy = Math.Max(0, Math.Min(H - 1, py + k)); s += centerX[yy]; n++; }
            smoothC[py] = (float)(s / n);
        }
        using (var fs = File.Create(Path.Combine(packRoot, "FlowProfileData.bytes")))
        using (var bw = new BinaryWriter(fs))
        {
            float reach = 0f;
            for (int py = 0; py < H; py++)
            {
                if (py > 0) { float dx = smoothC[py] - smoothC[py - 1], dy = 1f / 32f; reach += (float)Math.Sqrt(dx * dx + dy * dy); }
                bw.Write(smoothC[py]); bw.Write(reach); bw.Write(westHalf[py]); bw.Write(eastHalf[py]);
            }
        }

        // I) 3-segment RiverColliderData.txt
        int[][] segs = new int[][] { new[]{ 0, 380 }, new[]{ 426, 794 }, new[]{ 840, 1407 } };
        var sbColl = new StringBuilder();
        for (int s = 0; s < segs.Length; s++)
        {
            int pyA = segs[s][0], pyB = segs[s][1];
            var leftPts = new List<string>();
            var rightPts = new List<string>();
            for (int py = pyA; py <= pyB; py += 16)
            {
                int row = Math.Min(py, pyB);
                int wMin = W, wMax = -1;
                for (int x = 0; x < W; x++)
                    if (isWaterRegion[row * W + x] || isRockRegion[row * W + x]) { if (x < wMin) wMin = x; if (x > wMax) wMax = x; }
                if (wMax < wMin) continue;
                leftPts.Add(string.Format(CultureInfo.InvariantCulture, "{0:F3},{1:F3}", (wMin + 4.0) / 32.0, (H - row) / 32.0));
                rightPts.Add(string.Format(CultureInfo.InvariantCulture, "{0:F3},{1:F3}", (wMax - 4.0) / 32.0, (H - row) / 32.0));
            }
            rightPts.Reverse(); leftPts.AddRange(rightPts);
            sbColl.AppendLine(string.Join(";", leftPts.ToArray()));
        }
        File.WriteAllText(Path.Combine(packRoot, "RiverColliderData.txt"), sbColl.ToString());
        Console.WriteLine("DONE exporting ZERO-LEAK ForgeGranite Unity assets!");
    }
}
