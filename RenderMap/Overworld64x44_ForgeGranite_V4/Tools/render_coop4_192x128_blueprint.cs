using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

class RenderCoop4Blueprint192x128Clean
{
    // Clean, Open 4-Player Co-op Overworld: 192 x 128 tiles = 3 x 2 = 6 Chunks (64x64) = 12 x 8 WindGrass 512px Chunks!
    // ZERO mountains/plateaus, 1 clean central emerald river + 1 open valley lake + 1 cozy farm pond!
    const int MW = 192, MH = 128;
    const int CORE_X0 = 64, CORE_Y0 = 24, CORE_W = 64, CORE_H = 44;

    static readonly string ArtDir  = @"C:\Users\JARVIS\.gemini\antigravity\brain\13b5728b-f5b0-49c1-a0ab-f0abe1bde573";
    static readonly string CoreMap = @"C:\Users\JARVIS\.gemini\antigravity\brain\13b5728b-f5b0-49c1-a0ab-f0abe1bde573\scratch\V2_FullRiver_Map.png";

    static double Clamp(double v, double lo, double hi) { return v < lo ? lo : (v > hi ? hi : v); }
    static double Lerp(double a, double b, double t) { return a + (b - a) * t; }
    static double Smoothstep(double e0, double e1, double x)
    {
        double t = Clamp((x - e0) / (e1 - e0), 0.0, 1.0);
        return t * t * (3.0 - 2.0 * t);
    }
    static double Hash2(double x, double y, int seed)
    {
        unchecked
        {
            long ix = (long)Math.Floor(x), iy = (long)Math.Floor(y);
            ulong h = (ulong)(ix * 374761393L + iy * 668265263L + seed * 1442695041L);
            h = (h ^ (h >> 13)) * 1274126177UL;
            h = h ^ (h >> 16);
            return (h & 0xFFFFUL) / 65535.0;
        }
    }
    static double SNoise(double x, double y, int seed)
    {
        double xi = Math.Floor(x), yi = Math.Floor(y);
        double fx = x - xi, fy = y - yi;
        double ux = fx * fx * (3.0 - 2.0 * fx);
        double uy = fy * fy * (3.0 - 2.0 * fy);
        double a = Hash2(xi, yi, seed), b = Hash2(xi + 1, yi, seed);
        double c = Hash2(xi, yi + 1, seed), d = Hash2(xi + 1, yi + 1, seed);
        return Lerp(Lerp(a, b, ux), Lerp(c, d, ux), uy);
    }
    static double Fbm(double x, double y, int seed)
    {
        return SNoise(x * 0.08, y * 0.08, seed) * 0.55
             + SNoise(x * 0.18, y * 0.18, seed + 31) * 0.30
             + SNoise(x * 0.36, y * 0.36, seed + 79) * 0.15;
    }

    // Evenly distributed tilted morning sunlight across the entire open valley (no hardcoded tree-shadow clearings!)
    static double SunPatchesEven(double wx, double wy)
    {
        double phase = 0.20;
        double ax = 0.94, ay = 0.26 + 0.48 * phase;
        double alen = Math.Sqrt(ax * ax + ay * ay);
        ax /= alen; ay /= alen;
        double gx = wx * ax + wy * ay;
        double gy = -wx * ay + wy * ax;
        double field = 0.68 * SNoise(gx * 0.15 + 7.1, gy * 0.30 + 7.1, 901)
                     + 0.24 * SNoise(gx * 0.36 + 22.4, gy * 0.68 + 22.4, 902)
                     + 0.08 * SNoise(wx * 1.1, wy * 1.1, 903);
        return Smoothstep(0.42, 0.74, field) * 0.85;
    }

    struct Pt { public double x, y; public Pt(double x, double y) { this.x = x; this.y = y; } }

    static List<Pt> SampleSpline(Pt[] ctrl, int segs)
    {
        var res = new List<Pt>();
        for (int i = 0; i < ctrl.Length - 1; i++)
        {
            Pt p0 = ctrl[Math.Max(0, i - 1)], p1 = ctrl[i], p2 = ctrl[i + 1], p3 = ctrl[Math.Min(ctrl.Length - 1, i + 2)];
            for (int s = 0; s < segs; s++)
            {
                double t = (double)s / segs, t2 = t * t, t3 = t2 * t;
                double x = 0.5 * ((2 * p1.x) + (-p0.x + p2.x) * t + (2 * p0.x - 5 * p1.x + 4 * p2.x - p3.x) * t2 + (-p0.x + 3 * p1.x - 3 * p2.x + p3.x) * t3);
                double y = 0.5 * ((2 * p1.y) + (-p0.y + p2.y) * t + (2 * p0.y - 5 * p1.y + 4 * p2.y - p3.y) * t2 + (-p0.y + 3 * p1.y - 3 * p2.y + p3.y) * t3);
                res.Add(new Pt(x, y));
            }
        }
        res.Add(ctrl[ctrl.Length - 1]);
        return res;
    }

    static float[] ChamferDist(bool[] src, int w, int h)
    {
        float[] d = new float[w * h];
        const float INF = 1e6f;
        for (int i = 0; i < w * h; i++) d[i] = src[i] ? 0f : INF;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x; float v = d[i]; if (v == 0f) continue;
                if (x > 0 && d[i - 1] + 1f < v) v = d[i - 1] + 1f;
                if (y > 0 && d[i - w] + 1f < v) v = d[i - w] + 1f;
                if (x > 0 && y > 0 && d[i - w - 1] + 1.414f < v) v = d[i - w - 1] + 1.414f;
                if (x + 1 < w && y > 0 && d[i - w + 1] + 1.414f < v) v = d[i - w + 1] + 1.414f;
                d[i] = v;
            }
        for (int y = h - 1; y >= 0; y--)
            for (int x = w - 1; x >= 0; x--)
            {
                int i = y * w + x; float v = d[i]; if (v == 0f) continue;
                if (x + 1 < w && d[i + 1] + 1f < v) v = d[i + 1] + 1f;
                if (y + 1 < h && d[i + w] + 1f < v) v = d[i + w] + 1f;
                if (x + 1 < w && y + 1 < h && d[i + w + 1] + 1.414f < v) v = d[i + w + 1] + 1.414f;
                if (x > 0 && y + 1 < h && d[i + w - 1] + 1.414f < v) v = d[i + w - 1] + 1.414f;
                d[i] = v;
            }
        return d;
    }

    static byte[] LoadRgba(string path, out int w, out int h)
    {
        using (var bmp = new Bitmap(path))
        {
            w = bmp.Width; h = bmp.Height;
            var px = new byte[w * h * 4];
            var bd = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var raw = new byte[w * h * 4];
            Marshal.Copy(bd.Scan0, raw, 0, raw.Length);
            bmp.UnlockBits(bd);
            for (int i = 0; i < w * h; i++)
            {
                px[i * 4] = raw[i * 4 + 2]; px[i * 4 + 1] = raw[i * 4 + 1];
                px[i * 4 + 2] = raw[i * 4]; px[i * 4 + 3] = raw[i * 4 + 3];
            }
            return px;
        }
    }

    static Bitmap FromRgba(byte[] px, int w, int h)
    {
        var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        var bd = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        var raw = new byte[w * h * 4];
        for (int i = 0; i < w * h; i++)
        {
            raw[i * 4] = px[i * 4 + 2]; raw[i * 4 + 1] = px[i * 4 + 1];
            raw[i * 4 + 2] = px[i * 4]; raw[i * 4 + 3] = px[i * 4 + 3];
        }
        Marshal.Copy(raw, 0, bd.Scan0, raw.Length);
        bmp.UnlockBits(bd);
        return bmp;
    }

    struct BridgeDef { public double Cx, Cy, Len, Wid; public bool Vert; }
    struct DockDef   { public double X0, Y0, W, H; public bool Horiz; }

    static void Main()
    {
        const int S = 12; // 2304 x 1536 px!
        int W = MW * S, H = MH * S;
        bool[] isWater   = new bool[W * H];
        bool[] isRoad    = new bool[W * H];
        bool[] isFarm    = new bool[W * H];
        byte[] flowerMap = new byte[W * H];

        Action<double, double, double, double, int, bool, bool[]> paintLobe = (cx, cy, rx, ry, seed, val, target) => {
            int x0 = Math.Max(0, (int)((cx - rx * 1.6) * S)), x1 = Math.Min(W - 1, (int)((cx + rx * 1.6) * S));
            int y0 = Math.Max(0, (int)((MH - (cy + ry * 1.6)) * S)), y1 = Math.Min(H - 1, (int)((MH - (cy - ry * 1.6)) * S));
            for (int py = y0; py <= y1; py++)
            {
                double uy = MH - py / (double)S;
                for (int px = x0; px <= x1; px++)
                {
                    double ux = px / (double)S;
                    double wx = ux + (SNoise(ux * 0.11, uy * 0.11, seed) - 0.5) * rx * 0.44;
                    double wy = uy + (SNoise(ux * 0.11, uy * 0.11, seed + 17) - 0.5) * ry * 0.44;
                    double dx = (wx - cx) / rx, dy = (wy - cy) / ry;
                    double d = Math.Sqrt(dx * dx + dy * dy) + (SNoise(ux * 0.22, uy * 0.22, seed + 41) - 0.5) * 0.22;
                    if (d <= 1.0) target[py * W + px] = val;
                }
            }
        };

        Action<Pt[], double, int, bool[]> paintRibbon = (ctrl, halfW, seed, target) => {
            var pts = SampleSpline(ctrl, 44);
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Pt a = pts[i], b = pts[i + 1];
                int steps = Math.Max(1, (int)Math.Ceiling(Math.Sqrt((b.x - a.x) * (b.x - a.x) + (b.y - a.y) * (b.y - a.y)) * 3.0));
                for (int k = 0; k <= steps; k++)
                {
                    double t = (double)k / steps;
                    double ux = Lerp(a.x, b.x, t), uy = Lerp(a.y, b.y, t);
                    double rw = halfW + (SNoise(ux * 0.14, uy * 0.14, seed) - 0.5) * Math.Max(0.45, halfW * 0.24);
                    int x0 = Math.Max(0, (int)((ux - rw - 1) * S)), x1 = Math.Min(W - 1, (int)((ux + rw + 1) * S));
                    int y0 = Math.Max(0, (int)((MH - (uy + rw + 1)) * S)), y1 = Math.Min(H - 1, (int)((MH - (uy - rw - 1)) * S));
                    for (int py = y0; py <= y1; py++)
                    {
                        double ty = MH - py / (double)S;
                        for (int px = x0; px <= x1; px++)
                        {
                            double tx = px / (double)S;
                            if ((tx - ux) * (tx - ux) + (ty - uy) * (ty - uy) <= rw * rw)
                                target[py * W + px] = true;
                        }
                    }
                }
            }
        };

        // =========================================================================
        // 1. SIMPLIFIED, BREATHING WATER SYSTEM (ZERO MOUNTAINS! 1 MAIN RIVER + 1 OPEN LAKE + 1 COZY FARM POND!)
        // =========================================================================
        // A) Hồ Thung Lũng Bắc — 1 clean, open asymmetric emerald lake (NO World Tree Island!)
        paintLobe(96, 94, 21, 11.5, 101, true, isWater);
        paintLobe(116, 92, 11, 7.5, 103, true, isWater); // Gentle East cove shoulder
        paintLobe(78, 97, 10, 7.0, 105, true, isWater);  // Gentle NW inlet cove

        // B) Thượng Nguồn Bắc — single gentle river feeding the lake from North-West!
        paintRibbon(new[] { new Pt(76, 128), new Pt(80, 116), new Pt(86, 104), new Pt(90, 96) }, 3.4, 201, isWater);

        // C) Trục Sông Chính — flows seamlessly from Hồ Thung Lũng right through Overworld64x44 Core (x=94.5, y=68 -> x=95.5, y=24 -> South Exit!)
        paintRibbon(new[] { new Pt(96, 86), new Pt(96, 76), new Pt(94.5, 67) }, 3.1, 205, isWater);
        paintRibbon(new[] { new Pt(95.5, 25), new Pt(98, 14), new Pt(104, 0) }, 3.6, 209, isWater);
        paintLobe(99, 12, 9.0, 5.5, 210, true, isWater); // Bến Sông Nam (cozy South landing basin!)

        // D) Ao Nông Trại Tây Nam (1 small cozy watering/fishing pond near the 4-Player Farm — keeps West meadow wide & open!)
        paintLobe(30, 38, 10.0, 6.8, 217, true, isWater);

        // =========================================================================
        // 2. WIDE-OPEN 4-PLAYER FARM HOMESTEAD + EAST VILLAGE + CLEAN ORGANIC DIRT TRAILS (0 MOUNTAINS!)
        // =========================================================================
        // 4-Player Co-op Farm Homestead (spacious flat sunlit clearing West of Core, right above Farm Pond!)
        paintLobe(42, 60, 12.5, 9.5, 330, true, isFarm);
        // East Village / Crafting Square (open sunny clearing East of Core!)
        paintLobe(148, 46, 10.0, 7.5, 335, true, isFarm);

        // Clean zero-dead-end organic trails (matching Overworld64x44's exact trail thickness & breaking oval symmetry!)
        //  - Core upper-West hook (74, 57) -> West Farm Homestead (42, 60) -> West Exit (0, 62)
        paintRibbon(new[] { new Pt(74, 57), new Pt(60, 56), new Pt(42, 60), new Pt(22, 64), new Pt(0, 58) }, 1.25, 401, isRoad);
        //  - Core lower-SW road (66, 28) -> curves organically past Farm Pond -> Farm Homestead (42, 60)
        paintRibbon(new[] { new Pt(66, 28), new Pt(56, 32), new Pt(46, 44), new Pt(42, 60) }, 1.25, 402, isRoad);
        //  - Asymmetric North Scenic Trail (organic S-bends, NOT an oval ring!)
        paintRibbon(new[] { new Pt(42, 60), new Pt(38, 82), new Pt(50, 102), new Pt(64, 114), new Pt(82, 114), new Pt(106, 116), new Pt(128, 108), new Pt(148, 92), new Pt(154, 68), new Pt(148, 46) }, 1.25, 403, isRoad);
        //  - North Exit Road (to Boss Arena / North Road, ux=104 -> uy=128)
        paintRibbon(new[] { new Pt(104, 116), new Pt(108, 122), new Pt(106, 128) }, 1.35, 407, isRoad);
        //  - Core East road (128, 40) -> East Village Clearing (148, 46) -> East Exit (192, 42)
        paintRibbon(new[] { new Pt(127, 40), new Pt(138, 42), new Pt(148, 46), new Pt(170, 48), new Pt(192, 42) }, 1.25, 404, isRoad);
        //  - South Loop: Core SE spur (116, 24) -> South Bridge (101, 7) -> SW Farm Trail -> South Exit (114, 0)
        paintRibbon(new[] { new Pt(116, 25), new Pt(124, 15), new Pt(108, 7), new Pt(84, 8), new Pt(64, 18), new Pt(56, 32) }, 1.20, 410, isRoad);
        paintRibbon(new[] { new Pt(124, 15), new Pt(136, 28), new Pt(148, 46) }, 1.20, 412, isRoad);
        paintRibbon(new[] { new Pt(112, 7), new Pt(116, 0) }, 1.30, 411, isRoad);

        // Load exact V4 Overworld64x44 map (2048 x 1408)
        int cwImg, chImg;
        var corePx = LoadRgba(CoreMap, out cwImg, out chImg);

        bool[] notWater = new bool[W * H];
        for (int i = 0; i < W * H; i++) notWater[i] = !isWater[i];
        float[] waterDepth  = ChamferDist(notWater, W, H);
        float[] distToWater = ChamferDist(isWater, W, H);

        // 4-color wildflower meadows scattered naturally across the wide open sunlit valley!
        var rng = new Random(20261205);
        int[][] flowerCenters = new int[][] {
            new[]{22,82,4}, new[]{58,82,1}, new[]{22,50,2}, new[]{46,24,3},
            new[]{76,76,4}, new[]{116,78,2}, new[]{136,76,3}, new[]{166,86,1},
            new[]{134,22,4}, new[]{168,26,2}, new[]{68,116,1}, new[]{128,114,4},
            new[]{18,108,3}, new[]{172,110,1}, new[]{72,14,2}, new[]{172,62,4},
            new[]{20,16,1}, new[]{166,10,3}
        };
        foreach (var fc in flowerCenters)
        {
            for (int k = 0; k < 46; k++)
            {
                double ang = rng.NextDouble() * Math.PI * 2;
                double rad = Math.Sqrt(rng.NextDouble()) * 9.0;
                int fx = (int)((fc[0] + Math.Cos(ang) * rad) * S);
                int fy = (int)((MH - (fc[1] + Math.Sin(ang) * rad)) * S);
                if (fx < 3 || fx >= W - 3 || fy < 3 || fy >= H - 3) continue;
                int idx = fy * W + fx;
                if (isWater[idx] || isRoad[idx] || isFarm[idx] || distToWater[idx] < 10f) continue;
                flowerMap[idx] = (byte)fc[2];
                flowerMap[idx + 1] = (byte)fc[2];
                flowerMap[idx + W] = (byte)fc[2];
            }
        }

        // 3. RENDER ULTRA-CRISP 2304 x 1536 OPEN SUNLIT VALLEY WITH ZERO SEAM AROUND EMBEDDED 64x44 CORE!
        byte[] worldPx = new byte[W * H * 4];
        for (int py = 0; py < H; py++)
        {
            double uy = MH - py / (double)S;
            for (int px = 0; px < W; px++)
            {
                double ux = px / (double)S;
                int i = py * W + px;
                int o = i * 4;
                double sun = SunPatchesEven(ux, uy);
                double r, g, b;

                if (isWater[i])
                {
                    double d = waterDepth[i] / (double)S;
                    double tShallow = Smoothstep(0.0, 1.8, d);
                    double tDeep = Smoothstep(1.0, 4.2, d);
                    r = Lerp(70 / 255.0, 40 / 255.0, tShallow);
                    g = Lerp(110 / 255.0, 72 / 255.0, tShallow);
                    b = Lerp(96 / 255.0, 56 / 255.0, tShallow);
                    r = Lerp(r, 29 / 255.0, tDeep);
                    g = Lerp(g, 62 / 255.0, tDeep);
                    b = Lerp(b, 48 / 255.0, tDeep);
                    double wave = Math.Sin(uy * 2.2 + SNoise(ux * 0.4, uy * 0.35, 701) * 4.5);
                    if (wave > 0.87 && d > 0.45) { double gl = (wave - 0.87) * 2.0; r += gl * 0.14; g += gl * 0.22; b += gl * 0.19; }
                    if (d < 0.55) { double ao = (1.0 - d / 0.55) * 0.25; r *= (1 - ao); g *= (1 - ao); b *= (1 - ao); }
                    r = Clamp(r * (0.86 + sun * 0.30) + sun * 0.03, 0, 1);
                    g = Clamp(g * (0.89 + sun * 0.28) + sun * 0.035, 0, 1);
                    b = Clamp(b * (0.84 + sun * 0.22) + sun * 0.02, 0, 1);
                }
                else
                {
                    bool shoreRim = distToWater[i] <= 6.2f;
                    if (shoreRim)
                    {
                        double n = Fbm(ux * 4.5, uy * 4.5, 511);
                        double cr = SNoise(ux * 7.5, uy * 7.5, 521);
                        double t = Clamp(0.32 + n * 0.40 - (1.0 - distToWater[i] / 6.5) * 0.18 - (cr < 0.22 ? 0.14 : 0.0), 0.20, 0.72);
                        r = t * 0.94; g = t * 0.97; b = t * 1.03;
                        r = Clamp(r * (0.86 + sun * 0.24), 0, 1);
                        g = Clamp(g * (0.88 + sun * 0.22), 0, 1);
                        b = Clamp(b * (0.86 + sun * 0.18), 0, 1);
                    }
                    else
                    {
                        double vDense = Fbm(ux * 0.50, uy * 0.50, 811);
                        double vWarm  = Fbm(ux * 0.34, uy * 0.34, 823);
                        double blade  = SNoise(ux * 6.5, uy * 3.0, 839);
                        r = Lerp(0.30, 0.38, vWarm) * Lerp(0.90, 1.06, blade);
                        g = Lerp(0.45, 0.53, vDense) * Lerp(0.91, 1.05, blade);
                        b = Lerp(0.18, 0.23, 1.0 - vWarm) * Lerp(0.90, 1.04, blade);

                        if (isRoad[i] || isFarm[i])
                        {
                            double dn = Fbm(ux * 3.0, uy * 3.0, 877);
                            r = Lerp(0.56, 0.68, dn);
                            g = Lerp(0.42, 0.52, dn);
                            b = Lerp(0.20, 0.27, dn);
                        }
                        r = Clamp(r * (0.85 + sun * 0.36) + sun * 0.04, 0, 1);
                        g = Clamp(g * (0.86 + sun * 0.34) + sun * 0.032, 0, 1);
                        b = Clamp(b * (0.78 + sun * 0.22) + sun * 0.01, 0, 1);
                    }

                    byte fl = flowerMap[i];
                    if (fl > 0)
                    {
                        if (fl == 1) { r = 0.94; g = 0.93; b = 0.80; }
                        else if (fl == 2) { r = 0.68; g = 0.56; b = 0.90; }
                        else if (fl == 3) { r = 0.92; g = 0.54; b = 0.60; }
                        else { r = 0.96; g = 0.78; b = 0.28; }
                    }
                }

                // Seamlessly blend embedded Overworld64x44 Core (exact river & bridges inside!)
                if (ux >= CORE_X0 && ux < CORE_X0 + CORE_W && uy >= CORE_Y0 && uy < CORE_Y0 + CORE_H)
                {
                    int sx = (int)Clamp(((ux - CORE_X0) / CORE_W) * cwImg, 0, cwImg - 1);
                    int sy = (int)Clamp(((CORE_Y0 + CORE_H - uy) / CORE_H) * chImg, 0, chImg - 1);
                    int si = (sy * cwImg + sx) * 4;
                    double rC = corePx[si] / 255.0, gC = corePx[si + 1] / 255.0, bC = corePx[si + 2] / 255.0;
                    double lum = 0.85 + sun * 0.35;
                    rC = Clamp(rC * (lum * 1.02) + sun * 0.04, 0, 1);
                    gC = Clamp(gC * (lum * 1.00) + sun * 0.032, 0, 1);
                    bC = Clamp(bC * (lum * 0.90) + sun * 0.01, 0, 1);

                    double dEdge = Math.Min(Math.Min(ux - CORE_X0, CORE_X0 + CORE_W - ux), Math.Min(uy - CORE_Y0, CORE_Y0 + CORE_H - uy));
                    bool isCoreFeature = (ux > CORE_X0 + 22 && ux < CORE_X0 + 44) || isRoad[i];
                    double alpha = isCoreFeature ? 1.0 : Smoothstep(0.0, 3.0, dEdge);
                    if (isRoad[i] && ux < CORE_X0 + 11 && uy > CORE_Y0 + 28 && uy < CORE_Y0 + 38) alpha = 0.0;
                    r = Lerp(r, rC, alpha); g = Lerp(g, gC, alpha); b = Lerp(b, bC, alpha);
                }

                worldPx[o] = (byte)Clamp(r * 255, 0, 255);
                worldPx[o + 1] = (byte)Clamp(g * 255, 0, 255);
                worldPx[o + 2] = (byte)Clamp(b * 255, 0, 255);
                worldPx[o + 3] = 255;
            }
        }

        // ONLY 2 Expansion Bridges (+ 2 exact bridges inside Overworld64x44 = 4 clean wooden bridges total!)
        var bridges = new[] {
            new BridgeDef { Cx = 81,  Cy = 114, Len = 10, Wid = 3.2, Vert = false }, // North River Bridge
            new BridgeDef { Cx = 101, Cy = 7,   Len = 11, Wid = 3.2, Vert = false }, // South Harbor Bridge
        };

        // 3 Cozy Wooden Fishing Piers / Boat Docks projecting cleanly from shore into water!
        var docks = new[] {
            new DockDef { X0 = 84, Y0 = 89, W = 3.5, H = 5.5, Horiz = false }, // Bến Hồ Bắc (projects cleanly into South shore of lake!)
            new DockDef { X0 = 36, Y0 = 40, W = 5.0, H = 3.0, Horiz = true  }, // Cầu Gỗ Câu Cá Ao Nông Trại
            new DockDef { X0 = 89, Y0 = 14, W = 5.0, H = 3.0, Horiz = true  }, // Bến Sông Nam
        };

        using (var worldBmp = FromRgba(worldPx, W, H))
        using (var g = Graphics.FromImage(worldBmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;

            foreach (var dk in docks)
            {
                float x = (float)(dk.X0 * S), y = (float)((MH - dk.Y0) * S);
                float dw = (float)(dk.W * S), dh = (float)(dk.H * S);
                using (var sh = new SolidBrush(Color.FromArgb(100, 10, 26, 22))) g.FillRectangle(sh, x + 3, y + 5, dw, dh);
                using (var wood = new SolidBrush(Color.FromArgb(182, 134, 78))) g.FillRectangle(wood, x, y, dw, dh);
                using (var edge = new Pen(Color.FromArgb(104, 68, 36), 2.2f)) g.DrawRectangle(edge, x, y, dw, dh);
                using (var pl = new Pen(Color.FromArgb(136, 94, 50), 1.2f))
                {
                    if (dk.Horiz) for (float px = x + 6; px < x + dw - 2; px += 6) g.DrawLine(pl, px, y + 1, px, y + dh - 1);
                    else          for (float py = y + 6; py < y + dh - 2; py += 6) g.DrawLine(pl, x + 1, py, x + dw - 1, py);
                }
            }

            foreach (var br in bridges)
            {
                float bw = (float)((br.Vert ? br.Wid : br.Len) * S);
                float bh = (float)((br.Vert ? br.Len : br.Wid) * S);
                float bx = (float)(br.Cx * S - bw * 0.5f);
                float by = (float)((MH - br.Cy) * S - bh * 0.5f);
                using (var sh = new SolidBrush(Color.FromArgb(115, 10, 26, 22))) g.FillRectangle(sh, bx + 3, by + 6, bw, bh);
                using (var wood = new SolidBrush(Color.FromArgb(202, 150, 88))) g.FillRectangle(wood, bx, by, bw, bh);
                using (var rail = new Pen(Color.FromArgb(116, 74, 38), 3f)) g.DrawRectangle(rail, bx, by, bw, bh);
                using (var plank = new Pen(Color.FromArgb(150, 104, 54), 1.3f))
                {
                    if (!br.Vert) for (float x = bx + 7; x < bx + bw - 2; x += 7) g.DrawLine(plank, x, by + 1, x, by + bh - 1);
                    else          for (float y = by + 7; y < by + bh - 2; y += 7) g.DrawLine(plank, bx + 1, y, bx + bw - 1, y);
                }
            }

            worldBmp.Save(Path.Combine(ArtDir, "COOP4_192x128_FullWorld_Painterly.png"), ImageFormat.Png);

            using (var ann = (Bitmap)worldBmp.Clone())
            using (var ga = Graphics.FromImage(ann))
            using (var chunkPen = new Pen(Color.FromArgb(78, 255, 255, 255), 1.8f) { DashStyle = DashStyle.Dot })
            using (var corePen  = new Pen(Color.FromArgb(255, 255, 215, 64), 5f) { DashStyle = DashStyle.Dash })
            using (var titleFont = new Font("Segoe UI", 16.5f, FontStyle.Bold))
            using (var subFont   = new Font("Segoe UI", 12.5f, FontStyle.Bold))
            {
                ga.SmoothingMode = SmoothingMode.AntiAlias;
                for (int cx = 64; cx < MW; cx += 64) ga.DrawLine(chunkPen, cx * S, 0, cx * S, H);
                for (int cy = 64; cy < MH; cy += 64) ga.DrawLine(chunkPen, 0, (MH - cy) * S, W, (MH - cy) * S);

                float rx = CORE_X0 * S, ry = (MH - (CORE_Y0 + CORE_H)) * S, rw = CORE_W * S, rh = CORE_H * S;
                ga.DrawRectangle(corePen, rx, ry, rw, rh);

                Action<string, double, double, Color> drawTag = (txt, ux, uy, col) => {
                    float tx = (float)(ux * S), ty = (float)((MH - uy) * S);
                    var sz = ga.MeasureString(txt, subFont);
                    var rect = new RectangleF(tx - sz.Width * 0.5f - 8, ty - sz.Height * 0.5f - 3, sz.Width + 16, sz.Height + 6);
                    using (var bg = new SolidBrush(Color.FromArgb(205, 14, 20, 24))) ga.FillRectangle(bg, rect);
                    using (var brd = new Pen(col, 2f)) ga.DrawRectangle(brd, rect.X, rect.Y, rect.Width, rect.Height);
                    using (var tb = new SolidBrush(col)) ga.DrawString(txt, subFont, tb, rect.X + 8, rect.Y + 3);
                };

                drawTag("LÕI MAP 64×44 (GIỮ NGUYÊN 100% + CHÍ THẮM)", CORE_X0 + 32, CORE_Y0 + 46.5, Color.Gold);
                drawTag("HỒ THUNG LŨNG (MẶT HỒ THOÁNG + BẾN THUYỀN)", 98, 95, Color.FromArgb(130, 255, 220));
                drawTag("BẾN THUYỀN HỒ BẮC", 79, 79, Color.FromArgb(255, 224, 150));
                drawTag("NÔNG TRẠI CO-OP 4 NGƯỜI (ĐẤT RỘNG THOÁNG)", 42, 60, Color.FromArgb(255, 228, 128));
                drawTag("AO NÔNG TRẠI (TƯỚI CÂY & CÂU CÁ)", 30, 38, Color.FromArgb(145, 240, 255));
                drawTag("KHU LÀNG / CHẾ TẠO ĐÔNG", 148, 46, Color.FromArgb(195, 245, 155));
                drawTag("ĐỒNG CỎ ĐÔNG BẮC (TRỒNG RỪNG / MỞ RỘNG)", 156, 98, Color.FromArgb(195, 245, 155));
                drawTag("ĐỒNG CỎ TÂY BẮC (MỞ RỘNG RUỘNG / CHUỒNG)", 34, 100, Color.FromArgb(195, 245, 155));
                drawTag("BẾN SÔNG NAM & CẦU NAM", 98, 15, Color.FromArgb(145, 240, 255));
                drawTag("LỐI RA CỔNG BOSS BẮC ↑", 106, 121, Color.FromArgb(255, 195, 120));

                using (var bg = new SolidBrush(Color.FromArgb(220, 14, 19, 24))) ga.FillRectangle(bg, 14, 12, 1260, 42);
                using (var brd = new Pen(Color.Gold, 1.8f)) ga.DrawRectangle(brd, 14, 12, 1260, 42);
                ga.DrawString("BẢN VẼ OVERWORLD 192×128 (CO-OP 4 NGƯỜI · ĐỒNG BẰNG THOÁNG — BỎ NÚI, GỌN 1 TRỤC SÔNG HỒ)", titleFont, Brushes.Gold, 24, 19);

                ann.Save(Path.Combine(ArtDir, "COOP4_192x128_ZoneMap_Annotated.png"), ImageFormat.Png);
            }
        }
        Console.WriteLine("Saved clean open COOP4_192x128 blueprints (0 mountains, 1 clean river+lake)!");
    }
}
