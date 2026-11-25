using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;

public static class WorldBlueprintV4
{
    struct RGBA
    {
        public byte r, g, b, a;
        public RGBA(byte r, byte g, byte b, byte a = 255) { this.r = r; this.g = g; this.b = b; this.a = a; }
    }

    struct Pt
    {
        public double x, y;
        public Pt(double x, double y) { this.x = x; this.y = y; }
    }

    class Img
    {
        public int w, h;
        public byte[] px; // BGRA order
        public Img(int w, int h, RGBA fill)
        {
            this.w = w; this.h = h;
            this.px = new byte[w * h * 4];
            for (int i = 0; i < w * h; i++)
            {
                int k = i * 4;
                px[k] = fill.b; px[k + 1] = fill.g; px[k + 2] = fill.r; px[k + 3] = fill.a;
            }
        }
        public void Set(int x, int y, RGBA c)
        {
            if (x < 0 || x >= w || y < 0 || y >= h) return;
            int k = (y * w + x) * 4;
            px[k] = c.b; px[k + 1] = c.g; px[k + 2] = c.r; px[k + 3] = c.a;
        }
        public void Blend(int x, int y, RGBA c)
        {
            if (x < 0 || x >= w || y < 0 || y >= h || c.a == 0) return;
            int k = (y * w + x) * 4;
            if (c.a == 255) { px[k] = c.b; px[k + 1] = c.g; px[k + 2] = c.r; px[k + 3] = 255; return; }
            double sa = c.a / 255.0;
            px[k]     = ClampByte(px[k]     * (1 - sa) + c.b * sa);
            px[k + 1] = ClampByte(px[k + 1] * (1 - sa) + c.g * sa);
            px[k + 2] = ClampByte(px[k + 2] * (1 - sa) + c.r * sa);
            px[k + 3] = 255;
        }
        public void FillRect(int x, int y, int rw, int rh, RGBA c)
        {
            for (int dy = 0; dy < rh; dy++)
                for (int dx = 0; dx < rw; dx++)
                    Blend(x + dx, y + dy, c);
        }
        public void StrokeRect(int x, int y, int rw, int rh, RGBA c, int thick = 1)
        {
            for (int t = 0; t < thick; t++)
            {
                for (int dx = 0; dx < rw; dx++) { Blend(x + dx, y + t, c); Blend(x + dx, y + rh - 1 - t, c); }
                for (int dy = 0; dy < rh; dy++) { Blend(x + t, y + dy, c); Blend(x + rw - 1 - t, y + dy, c); }
            }
        }
        public Bitmap ToBitmap()
        {
            var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            var bd = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(px, 0, bd.Scan0, px.Length);
            bmp.UnlockBits(bd);
            return bmp;
        }
    }

    static byte ClampByte(double v) { int i = (int)Math.Round(v); return (byte)(i < 0 ? 0 : (i > 255 ? 255 : i)); }
    static double Hypot(double a, double b) { return Math.Sqrt(a * a + b * b); }

    static double Hash2(int x, int y, int seed)
    {
        unchecked
        {
            int n = x * 374761393 + y * 668265263 + seed * 1442695041;
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n ^ (n >> 16)) & 0xFFFF) / 65535.0;
        }
    }

    static double SNoise(double x, double y, int seed)
    {
        int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
        double fx = x - xi, fy = y - yi;
        double ux = fx * fx * (3 - 2 * fx), uy = fy * fy * (3 - 2 * fy);
        return (Hash2(xi, yi, seed) * (1 - ux) + Hash2(xi + 1, yi, seed) * ux) * (1 - uy)
             + (Hash2(xi, yi + 1, seed) * (1 - ux) + Hash2(xi + 1, yi + 1, seed) * ux) * uy;
    }

    static double Fbm(double x, double y, int seed)
    {
        return SNoise(x * 0.016, y * 0.016, seed) * 0.58
             + SNoise(x * 0.042, y * 0.042, seed + 17) * 0.28
             + SNoise(x * 0.095, y * 0.095, seed + 37) * 0.14;
    }

    // Smooth Catmull-Rom spline sampling along hand-drawn contour points
    static List<Pt> SampleSpline(Pt[] ctrl, int samplesPerSeg = 14)
    {
        var res = new List<Pt>();
        int n = ctrl.Length;
        for (int i = 0; i < n - 1; i++)
        {
            Pt p0 = ctrl[Math.Max(0, i - 1)];
            Pt p1 = ctrl[i];
            Pt p2 = ctrl[i + 1];
            Pt p3 = ctrl[Math.Min(n - 1, i + 2)];
            for (int s = 0; s < samplesPerSeg; s++)
            {
                double t = (double)s / samplesPerSeg;
                double t2 = t * t, t3 = t2 * t;
                double x = 0.5 * ((2 * p1.x) + (-p0.x + p2.x) * t + (2 * p0.x - 5 * p1.x + 4 * p2.x - p3.x) * t2 + (-p0.x + 3 * p1.x - 3 * p2.x + p3.x) * t3);
                double y = 0.5 * ((2 * p1.y) + (-p0.y + p2.y) * t + (2 * p0.y - 5 * p1.y + 4 * p2.y - p3.y) * t2 + (-p0.y + 3 * p1.y - 3 * p2.y + p3.y) * t3);
                res.Add(new Pt(x, y));
            }
        }
        res.Add(ctrl[n - 1]);
        return res;
    }

    static bool PointInPoly(double px, double py, List<Pt> poly)
    {
        bool inside = false;
        int n = poly.Count;
        for (int i = 0, j = n - 1; i < n; j = i++)
        {
            double xi = poly[i].x, yi = poly[i].y;
            double xj = poly[j].x, yj = poly[j].y;
            bool intersect = ((yi > py) != (yj > py)) && (px < (xj - xi) * (py - yi) / (yj - yi + 1e-12) + xi);
            if (intersect) inside = !inside;
        }
        return inside;
    }

    static void DrawText(Graphics g, string text, int x, int y, float size, Color color, bool bold = true, Color? bgPill = null)
    {
        using (var font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
        {
            var sz = g.MeasureString(text, font);
            if (bgPill.HasValue)
            {
                using (var br = new SolidBrush(bgPill.Value))
                    g.FillRectangle(br, x - 6, y - 2, (float)Math.Ceiling(sz.Width) + 10, (float)Math.Ceiling(sz.Height) + 3);
            }
            using (var shBr = new SolidBrush(Color.FromArgb(225, 10, 14, 24)))
                g.DrawString(text, font, shBr, x + 1, y + 1);
            using (var fgBr = new SolidBrush(color))
                g.DrawString(text, font, fgBr, x, y);
        }
    }

    public static void Generate(string outDir, string artifactDir)
    {
        const int MW = 512, MH = 384;
        int[] elev = new int[MW * MH];
        int[] surf = new int[MW * MH];
        // Default: Lush open H2 Plains
        for (int i = 0; i < MW * MH; i++) { elev[i] = 2; surf[i] = 2; }

        Func<int, int, int> Idx = (x, y) => y * MW + x;

        Action<List<Pt>, double, int, int, int> FillOrganicPoly = (poly, wobble, seed, setE, setS) =>
        {
            for (int y = 0; y < MH; y++)
            {
                for (int x = 0; x < MW; x++)
                {
                    // Gentle natural pixel-art rock wobble along contour while staying true to user's hand-drawn shape!
                    double wx = x + (Fbm(x, y, seed) - 0.5) * 2.0 * wobble;
                    double wy = y + (Fbm(x, y, seed + 53) - 0.5) * 2.0 * wobble;
                    if (PointInPoly(wx, wy, poly))
                    {
                        elev[Idx(x, y)] = setE;
                        surf[Idx(x, y)] = setS;
                    }
                }
            }
        };

        Action<double, double, double, double, double, double, int, int?, int?> PaintRotBlob =
            (cx, cy, rx, ry, angleDeg, wobble, seed, setE, setS) =>
        {
            double rad = angleDeg * Math.PI / 180.0;
            double ca = Math.Cos(rad), sa = Math.Sin(rad);
            double maxR = Math.Max(rx, ry) + wobble + 4;
            int x0 = Math.Max(0, (int)Math.Floor(cx - maxR));
            int x1 = Math.Min(MW - 1, (int)Math.Ceiling(cx + maxR));
            int y0 = Math.Max(0, (int)Math.Floor(cy - maxR));
            int y1 = Math.Min(MH - 1, (int)Math.Ceiling(cy + maxR));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    double dx = x - cx, dy = y - cy;
                    double rxLocal = dx * ca + dy * sa;
                    double ryLocal = -dx * sa + dy * ca;
                    double n = (Fbm(x, y, seed) - 0.5) * 2.0 * wobble;
                    double d = Hypot(rxLocal / rx, ryLocal / ry);
                    if (d + n / Math.Min(rx, ry) <= 1.0)
                    {
                        if (setE.HasValue) elev[Idx(x, y)] = setE.Value;
                        if (setS.HasValue) surf[Idx(x, y)] = setS.Value;
                    }
                }
        };

        Action<double, double, double, double, double, int, int?, int?> PaintBlob =
            (cx, cy, rx, ry, wobble, seed, setE, setS) =>
                PaintRotBlob(cx, cy, rx, ry, 0.0, wobble, seed, setE, setS);

        Action<double[,], double, int, int?, bool> PaintWinding =
            (pts, radius, sVal, forceE, onlyLand) =>
        {
            int count = pts.GetLength(0);
            for (int i = 0; i < count - 1; i++)
            {
                double ax = pts[i, 0], ay = pts[i, 1];
                double bx = pts[i + 1, 0], by = pts[i + 1, 1];
                int steps = Math.Max(1, (int)Math.Ceiling(Hypot(bx - ax, by - ay) * 2.0));
                for (int k = 0; k <= steps; k++)
                {
                    double t = (double)k / steps;
                    double px = ax + (bx - ax) * t, py = ay + (by - ay) * t;
                    int r = (int)Math.Ceiling(radius);
                    for (int dy = -r; dy <= r; dy++)
                        for (int dx = -r; dx <= r; dx++)
                        {
                            int gx = (int)Math.Round(px) + dx, gy = (int)Math.Round(py) + dy;
                            if (gx < 0 || gx >= MW || gy < 0 || gy >= MH) continue;
                            if (Hypot(dx, dy) <= radius)
                            {
                                if (!onlyLand || elev[Idx(gx, gy)] >= 1)
                                {
                                    surf[Idx(gx, gy)] = sVal;
                                    if (forceE.HasValue) elev[Idx(gx, gy)] = forceE.Value;
                                }
                            }
                        }
                }
            }
        };

        // ====================================================================
        // STEP 1: EXACT USER HAND-DRAWN MOUNTAIN CONTOURS (SINGLE LAYER H3 ONLY!)
        // Traced directly from user's black lines on PREVIEW_21!
        // ====================================================================

        // 1A. NW-NORTH MASSIF (exact user curve from (0,196) sweeping up-east to (274,0))
        var nwCurve = SampleSpline(new Pt[] {
            new Pt(-12, 206),
            new Pt(0,   196),
            new Pt(14,  174),
            new Pt(36,  162),
            new Pt(72,  156),
            new Pt(112, 150),
            new Pt(154, 138),
            new Pt(188, 124),
            new Pt(206, 102),
            new Pt(216, 76),
            new Pt(236, 56),
            new Pt(266, 46),
            new Pt(288, 34),
            new Pt(284, 14),
            new Pt(272, 0),
            new Pt(270, -14)
        });
        nwCurve.Add(new Pt(-14, -14));
        FillOrganicPoly(nwCurve, 3.2, 101, 3, 7);

        // 1B. NE HIGHLAND MASSIF (exact user curve from (402,0) looping down-left to (356,60),
        //     curving gracefully above East Lake to (474,150) and out to East border (512,134)!)
        var neCurve = SampleSpline(new Pt[] {
            new Pt(406, -14),
            new Pt(400, 0),
            new Pt(374, 22),
            new Pt(356, 46),
            new Pt(356, 64),
            new Pt(374, 78),
            new Pt(394, 90),
            new Pt(404, 110),
            new Pt(422, 134),
            new Pt(448, 148),
            new Pt(476, 150),
            new Pt(500, 140),
            new Pt(512, 134),
            new Pt(526, 130)
        });
        neCurve.Add(new Pt(526, -14));
        FillOrganicPoly(neCurve, 3.2, 201, 3, 7);

        // 1C. SW MOUNTAIN BLOCK (exact user curve from (0,272) right to (68,278),
        //     curving smoothly down-right through (118,326) to bottom border (132,384)!)
        var swCurve = SampleSpline(new Pt[] {
            new Pt(-14, 272),
            new Pt(0,   272),
            new Pt(34,  273),
            new Pt(64,  276),
            new Pt(78,  286),
            new Pt(84,  304),
            new Pt(98,  314),
            new Pt(118, 324),
            new Pt(126, 344),
            new Pt(131, 366),
            new Pt(132, 384),
            new Pt(134, 398)
        });
        swCurve.Add(new Pt(-14, 398));
        FillOrganicPoly(swCurve, 3.0, 301, 3, 7);

        // ====================================================================
        // STEP 2: INNER MOUNTAIN VALLEY PLAIN (KHOANG DONG BANG TRONG NUI!)
        // Kept lush & spacious inside the NW Massif!
        // ====================================================================
        PaintRotBlob(92,  82, 66, 46, -8, 7.5, 451, 2, 2);
        PaintRotBlob(132, 64, 34, 24, 10, 4.5, 452, 2, 2);

        // Guarantee clean solid H3 mountain frame on North & West edges
        for (int y = 0; y < 175; y++)
            for (int x = 0; x < 20; x++)
                if (elev[Idx(x, y)] == 2) { elev[Idx(x, y)] = 3; surf[Idx(x, y)] = 7; }
        for (int y = 0; y < 20; y++)
            for (int x = 0; x < 185; x++)
                if (elev[Idx(x, y)] == 2) { elev[Idx(x, y)] = 3; surf[Idx(x, y)] = 7; }

        // Snapshot pure land elevation (H2 vs H3) BEFORE carving water
        int[] landElevSnapshot = (int[])elev.Clone();

        Func<double[,], Tuple<int, int>> FindExactCliffDrop = (pts) =>
        {
            int count = pts.GetLength(0);
            int prevE = -1;
            for (int i = 0; i < count - 1; i++)
            {
                double ax = pts[i, 0], ay = pts[i, 1];
                double bx = pts[i + 1, 0], by = pts[i + 1, 1];
                int steps = Math.Max(1, (int)Math.Ceiling(Hypot(bx - ax, by - ay) * 2.0));
                for (int k = 0; k <= steps; k++)
                {
                    double t = (double)k / steps;
                    int gx = Math.Max(1, Math.Min(MW - 2, (int)Math.Round(ax + (bx - ax) * t)));
                    int gy = Math.Max(1, Math.Min(MH - 2, (int)Math.Round(ay + (by - ay) * t)));
                    int curE = landElevSnapshot[Idx(gx, gy)];
                    if (prevE == 3 && curE == 2)
                        return Tuple.Create(gx, gy);
                    prevE = curE;
                }
            }
            return null;
        };

        // ====================================================================
        // STEP 3: WATER FEATURES — HONORING EVERY SINGLE X MARK!
        // KEPT:
        //   - Central Sacred World Tree Lake & 2-Tier Island (NO North creek — X'd out!)
        //   - NW Mountain Spring Creek -> Waterfall -> Inner Valley Lake (NO X!)
        //   - East Forest Lake standalone (NO East creek — X'd out!)
        //   - Small Central-South Farm Pond (NO X!)
        //   - Enlarged SE Ocean Bay & Sweeping Golden Beach + 01A Harbor Pier (NO island!)
        // REMOVED (all X'd out by user):
        //   - North creek + North waterfall
        //   - East creek + East waterfall
        //   - SW creek + SW waterfall + SW Forest Lake
        //   - ALL dirt trails & trail stairs ("duong dat cung xoa het di nhe, di sau")
        // ====================================================================

        // 3A. Central Sacred World Tree Lake (252, 186)
        PaintBlob(252, 186, 42, 34, 5.5, 601, 0, 0);
        PaintBlob(252, 184, 24, 19, 2.0, 602, 1, 2); // H1 lush outer ring
        PaintBlob(252, 182, 16, 13, 1.2, 603, 2, 4); // H2 cobble sanctuary

        // 3B. NW Mountain Spring -> Crisp Waterfall -> Inner Valley Lake (kept intact!)
        double[,] creekNW = { {120, 0}, {126, 20}, {130, 42}, {132, 64} };
        PaintWinding(creekNW, 2.2, 1, 0, false);
        PaintBlob(132, 68, 11.5, 9.0, 1.8, 610, 0, 0);

        // 3C. Standalone East Forest Lake (kept clean under the new curved NE mountain amphitheater!)
        PaintBlob(412, 174, 20, 14.5, 3.6, 613, 0, 0);

        // 3D. Small Central-South Farm Pond
        PaintBlob(214, 320, 9.5, 7.5, 1.8, 614, 0, 0);

        // 3E. Enlarged SE Ocean Bay & Golden Curved Beach (NO offshore island!)
        PaintBlob(472, 368, 160, 112, 7.0, 701, 1, 6);
        PaintBlob(482, 378, 138, 92,  5.5, 702, 0, 0);

        // 01A Cobble Harbor Pier on west rim of SE Ocean Bay
        for (int y = 326; y < 354; y++)
            for (int x = 314; x < 350; x++)
            {
                elev[Idx(x, y)] = 1;
                surf[Idx(x, y)] = (x >= 320 && y >= 330) ? 4 : 2;
            }

        // Starter Crop Patch right beside Starter Farmhouse (NO dirt trails anywhere!)
        for (int y = 248; y < 268; y++)
            for (int x = 188; x < 220; x++)
                if (elev[Idx(x, y)] == 2) surf[Idx(x, y)] = 5;

        // Bridges (World Tree Island bridges + SE Harbor Fishing Dock ONLY!)
        Action<int, int, int, int> DrawBridge = (x0, y0, bw, bh) =>
        {
            for (int y = y0; y < y0 + bh; y++)
                for (int x = x0; x < x0 + bw; x++)
                    if (x >= 0 && x < MW && y >= 0 && y < MH) surf[Idx(x, y)] = 10;
        };
        DrawBridge(249, 202, 7, 22); // South Wooden Bridge into World Tree Island
        DrawBridge(275, 182, 22, 6); // East Wooden Bridge into World Tree Island
        DrawBridge(348, 338, 24, 6); // SE Harbor Fishing Dock

        // Only World Tree Island terraced stairs + Harbor Pier stone steps (NO dirt-road stairs!)
        Action<int, int, int, int> DrawStairs = (x0, y0, sw, sh) =>
        {
            for (int y = y0; y < y0 + sh; y++)
                for (int x = x0; x < x0 + sw; x++)
                    if (x >= 0 && x < MW && y >= 0 && y < MH) surf[Idx(x, y)] = 11;
        };
        DrawStairs(249, 196, 7, 5); // World Tree Island terraced stairs
        DrawStairs(331, 323, 7, 6); // Harbor Pier entrance stairs

        // NW Valley Waterfall (only kept stream!)
        Action<int, int, int, int> DrawWaterfall = (cx, y0, wh, poolR) =>
        {
            for (int y = y0; y < y0 + wh; y++)
                for (int x = cx - 2; x <= cx + 2; x++)
                    if (x >= 0 && x < MW && y >= 0 && y < MH) surf[Idx(x, y)] = 12;
            int py = y0 + wh + poolR - 2;
            for (int dy = -poolR; dy <= poolR; dy++)
                for (int dx = -poolR; dx <= poolR; dx++)
                    if (Hypot(dx, dy) <= poolR)
                    {
                        int gx = cx + dx, gy = py + dy;
                        if (gx >= 0 && gx < MW && gy >= 0 && gy < MH) surf[Idx(gx, gy)] = 13;
                    }
        };
        var wfNW = FindExactCliffDrop(creekNW);
        if (wfNW != null) DrawWaterfall(wfNW.Item1, wfNW.Item2 - 1, 5, 4);

        // ====================================================================
        // COMPUTE EXACT AREA STATS
        // ====================================================================
        bool[] visCentral = new bool[MW * MH];
        var q = new Queue<int>();
        int startIdx = Idx(200, 240);
        visCentral[startIdx] = true; q.Enqueue(startIdx);
        while (q.Count > 0)
        {
            int cur = q.Dequeue();
            int cx = cur % MW, cy = cur / MW;
            int[] dxs = { -1, 1, 0, 0 }, dys = { 0, 0, -1, 1 };
            for (int d = 0; d < 4; d++)
            {
                int nx = cx + dxs[d], ny = cy + dys[d];
                if (nx < 0 || nx >= MW || ny < 0 || ny >= MH) continue;
                int ni = Idx(nx, ny);
                if (!visCentral[ni] && elev[ni] == 2) { visCentral[ni] = true; q.Enqueue(ni); }
            }
        }

        int totalLand = 0, centralPlains = 0, innerValley = 0, beachPierH1 = 0, mountainH3 = 0, waterTiles = 0, oceanTiles = 0;
        for (int ty = 0; ty < MH; ty++)
            for (int tx = 0; tx < MW; tx++)
            {
                int i = Idx(tx, ty), e = elev[i];
                if (e == 0)
                {
                    waterTiles++;
                    if (tx > 320 && ty > 260) oceanTiles++;
                }
                else
                {
                    totalLand++;
                    if (e == 1) beachPierH1++;
                    else if (e == 2) { if (visCentral[i]) centralPlains++; else innerValley++; }
                    else if (e == 3) mountainH3++;
                }
            }

        int totalPlainsH2 = centralPlains + innerValley;
        double totalCells = MW * MH;
        double plainsPct = totalPlainsH2 * 100.0 / totalCells;
        double plainsSixths = totalPlainsH2 * 6.0 / totalCells;
        double mtnPct = mountainH3 * 100.0 / totalCells;
        double waterBeachPct = (waterTiles + beachPierH1) * 100.0 / totalCells;

        Console.WriteLine("512x384 v4 Stats (User Hand-Drawn Contours, No Trails, Clean Water):");
        Console.WriteLine(string.Format("  TOTAL H2 PLAINS: {0} ({1:F1}% = {2:F2}/6 of map)", totalPlainsH2, plainsPct, plainsSixths));
        Console.WriteLine("    - Central Open Plains: " + centralPlains);
        Console.WriteLine("    - Inner Mountain Valley: " + innerValley);
        Console.WriteLine(string.Format("  SINGLE MOUNTAIN LAYER (H3): {0} ({1:F1}%)", mountainH3, mtnPct));
        Console.WriteLine(string.Format("  WATER + BEACH/PIER (H0+H1): {0} ({1:F1}% | SE Ocean Water: {2} = {3:F1}%)",
            waterTiles + beachPierH1, waterBeachPct, oceanTiles, oceanTiles * 100.0 / totalCells));
        Console.WriteLine(string.Format("  TOTAL PLAYABLE LAND (H1+H2+H3): {0} ({1:F1}%)", totalLand, totalLand * 100.0 / totalCells));

        // ====================================================================
        // EXPORT 1px/tile MASTER DATA MASK PNG (512 x 384)
        // ====================================================================
        Directory.CreateDirectory(outDir);
        Directory.CreateDirectory(artifactDir);

        var dataMask = new Img(MW, MH, new RGBA(0, 0, 0, 255));
        for (int ty = 0; ty < MH; ty++)
            for (int tx = 0; tx < MW; tx++)
            {
                int e = elev[Idx(tx, ty)], s = surf[Idx(tx, ty)];
                byte chunkCode = (byte)(((tx / 64) + (ty / 64) * 8) * 5);
                dataMask.Set(tx, ty, new RGBA((byte)(e * 50), (byte)(s * 16), chunkCode, 255));
            }
        using (var maskBmp = dataMask.ToBitmap())
            maskBmp.Save(Path.Combine(outDir, "WorldData_512x384_MasterMask.png"), ImageFormat.Png);

        // ====================================================================
        // RENDER HIGH-RES VISUAL BLUEPRINT AT 3 px/tile (1536 x 1152) + LEGEND
        // ====================================================================
        const int S = 3;
        int mapW = MW * S, mapH = MH * S;
        int padL = 46, padT = 56, padB = 34, legW = 462;
        int outW = padL + mapW + legW + 24;
        int outH = padT + mapH + padB;

        var img = new Img(outW, outH, new RGBA(16, 20, 30, 255));

        var colDeepWater  = new RGBA(28, 78, 122);
        var colShalWater  = new RGBA(44, 108, 152);
        var colPlungePool = new RGBA(60, 150, 160);
        var colWaterfall  = new RGBA(192, 236, 255);
        var colFoam       = new RGBA(224, 245, 255);

        var colH1Grass    = new RGBA(104, 156, 82);
        var colH2Plains   = new RGBA(112, 174, 84);
        var colH3Mountain = new RGBA(148, 162, 92);
        var colCobble     = new RGBA(164, 158, 148);
        var colFarmSoil   = new RGBA(130, 94, 64);
        var colSand       = new RGBA(224, 206, 148);
        var colBridge     = new RGBA(156, 116, 76);
        var colStairs     = new RGBA(224, 214, 194);

        var colCliffFace  = new RGBA(72, 68, 84);
        var colCliffRim   = new RGBA(198, 188, 170);
        var colCliffDark  = new RGBA(32, 36, 58);

        for (int ty = 0; ty < MH; ty++)
        {
            for (int tx = 0; tx < MW; tx++)
            {
                int e = elev[Idx(tx, ty)], s = surf[Idx(tx, ty)];
                RGBA c = colDeepWater;
                if (e == 0)
                {
                    bool nearLand = false;
                    for (int oy = -4; oy <= 4 && !nearLand; oy++)
                        for (int ox = -4; ox <= 4; ox++)
                        {
                            int nx = tx + ox, ny = ty + oy;
                            if (nx >= 0 && nx < MW && ny >= 0 && ny < MH && elev[Idx(nx, ny)] > 0) { nearLand = true; break; }
                        }
                    c = (s == 1 || nearLand) ? colShalWater : colDeepWater;
                }
                else
                {
                    switch (s)
                    {
                        case 2: c = (e == 1) ? colH1Grass : colH2Plains; break;
                        case 4: c = colCobble; break;
                        case 5: c = colFarmSoil; break;
                        case 6: c = colSand; break;
                        case 7: c = colH3Mountain; break;
                        default: c = colH2Plains; break;
                    }
                }
                if (s == 10) c = colBridge;
                else if (s == 11) c = colStairs;
                else if (s == 12) c = colWaterfall;
                else if (s == 13) c = colPlungePool;

                int px = padL + tx * S, py = padT + ty * S;
                img.FillRect(px, py, S, S, c);
                if (s == 5 && ty % 2 == 0) img.FillRect(px, py + S - 1, S, 1, new RGBA(96, 68, 46));
            }
        }

        // Render 3D Limestone Cliff Tiers
        for (int ty = 0; ty < MH; ty++)
        {
            for (int tx = 0; tx < MW; tx++)
            {
                int e = elev[Idx(tx, ty)], s = surf[Idx(tx, ty)];
                if (s == 10 || s == 11 || s == 12 || s == 13) continue;
                int px = padL + tx * S, py = padT + ty * S;
                int eS = (ty + 1 < MH) ? elev[Idx(tx, ty + 1)] : e;
                int eN = (ty - 1 >= 0) ? elev[Idx(tx, ty - 1)] : e;
                int eW = (tx - 1 >= 0) ? elev[Idx(tx - 1, ty)] : e;
                int eE = (tx + 1 < MW) ? elev[Idx(tx + 1, ty)] : e;

                if (e > eS && s != 6)
                {
                    img.FillRect(px, py + S - 1, S, 1, colCliffRim);
                    int dropTiles = (e >= 2 && e - eS >= 1) ? 3 : 2;
                    for (int d = 1; d <= dropTiles; d++)
                    {
                        if (ty + d < MH)
                        {
                            int ns = surf[Idx(tx, ty + d)];
                            if (ns != 10 && ns != 11 && ns != 12 && ns != 13)
                                img.FillRect(px, py + d * S, S, S, (d == dropTiles) ? colCliffDark : colCliffFace);
                        }
                    }
                    if (eS == 0) img.FillRect(px, py + (dropTiles + 1) * S, S, 2, colFoam);
                }
                if (e > eN && s != 6) img.FillRect(px, py, S, 2, colCliffRim);
                if (e > eW && s != 6) img.FillRect(px, py, 2, S, colCliffFace);
                if (e > eE && s != 6) img.FillRect(px + S - 2, py, 2, S, colCliffDark);
            }
        }

        // Natural forest clusters on H3 hills
        for (int ty = 8; ty < MH - 8; ty += 9)
        {
            for (int tx = 8; tx < MW - 8; tx += 9)
            {
                int s = surf[Idx(tx, ty)];
                if (s == 7 && Hash2(tx, ty, 919) > 0.38)
                {
                    if (Fbm(tx * 1.2, ty * 1.2, 712) > 0.58) continue;
                    bool nearEdge = false;
                    for (int dy = -3; dy <= 3 && !nearEdge; dy++)
                        for (int dx = -3; dx <= 3; dx++)
                            if (elev[Idx(tx + dx, ty + dy)] != 3) { nearEdge = true; break; }
                    if (nearEdge) continue;

                    int cx = padL + tx * S + 1, cy = padT + ty * S + 1;
                    int rad = 5;
                    for (int dy = -rad; dy <= rad; dy++)
                        for (int dx = -rad; dx <= rad; dx++)
                        {
                            double d = Hypot(dx, dy);
                            if (d <= rad)
                            {
                                var col = (d < 2.8) ? new RGBA(54, 102, 58, 205) : new RGBA(32, 68, 44, 205);
                                img.Blend(cx + dx, cy + dy, col);
                            }
                        }
                }
            }
        }

        // Starter Farmhouse (8x7T) + Shipping Bin (2x2T)
        Action<int, int, int, int, RGBA, RGBA> DrawBuilding = (tx, ty, tw, th, roof, wall) =>
        {
            int x = padL + tx * S, y = padT + ty * S, w = tw * S, h = th * S;
            img.FillRect(x + 2, y + 2, w, h, new RGBA(14, 18, 28, 130));
            img.FillRect(x, y, w, h * 65 / 100, roof);
            img.FillRect(x, y + h * 65 / 100, w, h - h * 65 / 100, wall);
            img.StrokeRect(x, y, w, h, new RGBA(28, 24, 36, 255), 1);
        };
        DrawBuilding(198, 234, 8, 7, new RGBA(188, 82, 64), new RGBA(222, 208, 180));
        DrawBuilding(208, 238, 2, 2, new RGBA(202, 152, 68), new RGBA(222, 208, 180));

        // Sacred World Tree (14x16 tiles) at Central Lake Island (252, 178)
        int wtX = padL + 252 * S, wtY = padT + 178 * S;
        for (int dy = -24; dy <= 20; dy++)
            for (int dx = -24; dx <= 24; dx++)
            {
                double d = Hypot(dx / 23.0, (dy + 3) / 21.0);
                if (d <= 1.0)
                {
                    var glow = d < 0.45 ? new RGBA(238, 140, 56) : (d < 0.78 ? new RGBA(186, 72, 36) : new RGBA(112, 34, 28));
                    img.Blend(wtX + dx, wtY + dy, glow);
                }
            }
        img.FillRect(wtX - 4, wtY + 11, 8, 6, new RGBA(255, 234, 142));

        // 8 x 6 = 48 Chunk Grid (64x64 tiles each)
        for (int gx = 0; gx <= MW; gx += 64)
        {
            int x = padL + gx * S;
            bool isMajor = (gx == 256);
            var col = isMajor ? new RGBA(110, 226, 255, 145) : new RGBA(255, 255, 255, 44);
            for (int y = padT; y < padT + mapH; y += isMajor ? 8 : 6)
                img.FillRect(x, y, 1, isMajor ? 5 : 3, col);
        }
        for (int gy = 0; gy <= MH; gy += 64)
        {
            int y = padT + gy * S;
            bool isMajor = (gy == 192);
            var col = isMajor ? new RGBA(110, 226, 255, 145) : new RGBA(255, 255, 255, 44);
            for (int x = padL; x < padL + mapW; x += isMajor ? 8 : 6)
                img.FillRect(x, y, isMajor ? 5 : 3, 1, col);
        }
        img.StrokeRect(padL, padT, mapW, mapH, new RGBA(130, 150, 185, 255), 2);

        // 1 Camera Screen Box (20 x 11 tiles)
        int camX = padL + 192 * S, camY = padT + 232 * S;
        img.StrokeRect(camX, camY, 20 * S, 11 * S, new RGBA(255, 235, 96, 255), 2);

        // Legend Panel background
        int lx = padL + mapW + 22;
        img.FillRect(lx, padT, legW - 10, mapH, new RGBA(22, 27, 40, 255));
        img.StrokeRect(lx, padT, legW - 10, mapH, new RGBA(68, 82, 112, 255), 1);

        var legendItems = new List<Tuple<RGBA, string>>
        {
            Tuple.Create(colDeepWater,  "H0 — Ho Cay TG + Ho Thung Lung + Ho Dong + Ao + Bien SE"),
            Tuple.Create(colShalWater,  "H0 — Suoi & Thac Thung Lung Tay Bac (da bo suoi Bac/Dong/TN)"),
            Tuple.Create(colH2Plains,   string.Format("H2 — Dai Dong Bang Chinh (~{0} o)", centralPlains)),
            Tuple.Create(colH2Plains,   string.Format("H2 — Khoang Dong Bang Trong Nui (~{0} o)", innerValley)),
            Tuple.Create(colH3Mountain, string.Format("H3 — 1 Lop Nui Theo Net Ve Tay (~{0} o = {1:F1}%)", mountainH3, mtnPct)),
            Tuple.Create(colSand,       "H1 — Bai Cat Vang & Bien SE Mo Rong (Khong dao nho)"),
            Tuple.Create(colCobble,     "H1/H2 — Ben Cang 01A & San Dao Cay The Gioi"),
            Tuple.Create(colFarmSoil,   "O Ruong Khoi Dau (Cuoc mo rong o MOI NOI!)"),
            Tuple.Create(colBridge,     "Cau Go Dao Cay TG & Cau Tau Bien SE"),
            Tuple.Create(colStairs,     "Cau Thang Dao Cay TG & Ben Cang (Duong dat di sau!)")
        };

        int swatchY = padT + 48;
        foreach (var item in legendItems)
        {
            img.FillRect(lx + 16, swatchY, 20, 16, item.Item1);
            img.StrokeRect(lx + 16, swatchY, 20, 16, new RGBA(200, 210, 230, 180));
            swatchY += 28;
        }

        using (var bmp = img.ToBitmap())
        using (var g = Graphics.FromImage(bmp))
        {
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            for (int gx = 0; gx <= MW; gx += 64)
                DrawText(g, gx.ToString(), padL + gx * S - 10, padT - 19, 11, Color.FromArgb(184, 204, 235), false);
            for (int gy = 0; gy <= MH; gy += 64)
                DrawText(g, gy.ToString(), 6, padT + gy * S - 8, 11, Color.FromArgb(184, 204, 235), false);

            var pill = Color.FromArgb(215, 14, 18, 30);
            var valleyPill = Color.FromArgb(232, 22, 58, 34);
            var exitPill = Color.FromArgb(235, 52, 34, 86);

            DrawText(g, string.Format("PHAC THAO V4 CHUAN 512 x 384 O — DUNG NET VE TAY (DONG BANG {0:F1}% | BO DUONG DAT & SUOI/HO GACH X)", plainsPct),
                     padL, 14, 16, Color.FromArgb(250, 242, 204));

            DrawText(g, "1 MAN HINH CAMERA (20x11 o = 640x360)", camX - 24, camY - 19, 10, Color.FromArgb(255, 238, 108), true, Color.FromArgb(225, 16, 20, 32));

            DrawText(g, "HO & DAO CAY THE GIOI (TAM MAP — DOC LAP)", padL + 198 * S, padT + 140 * S, 13, Color.FromArgb(255, 224, 142), true, pill);
            DrawText(g, string.Format("DAI DONG BANG H2 (~{0} O) — SACH SE, CHUA DI DUONG DAT", centralPlains), padL + 136 * S, padT + 286 * S, 13, Color.FromArgb(255, 250, 184), true, pill);
            DrawText(g, "NHA KHOI DAU (8x7 o) + RUONG MAU", padL + 170 * S, padT + 271 * S, 11, Color.FromArgb(255, 240, 194), true, pill);

            // Inner Mountain Valley inside NW Massif
            DrawText(g, string.Format("KHOANG DONG BANG TRONG NUI (~{0} O)", innerValley), padL + 36 * S, padT + 84 * S, 12, Color.FromArgb(214, 255, 172), true, valleyPill);
            DrawText(g, "HO THUNG LUNG", padL + 120 * S, padT + 50 * S, 10, Color.FromArgb(194, 240, 255), true, pill);

            // 3 Sculpted Mountain Massifs following user's exact hand-drawn contours
            DrawText(g, "KHOI NUI TAY BAC - BAC (H3)", padL + 168 * S, padT + 14 * S, 12, Color.FromArgb(228, 250, 196), true, pill);
            DrawText(g, "KHOI NUI DONG BAC (H3)", padL + 410 * S, padT + 46 * S, 12, Color.FromArgb(228, 250, 196), true, pill);
            DrawText(g, "KHOI NUI TAY NAM (H3)", padL + 18 * S, padT + 332 * S, 12, Color.FromArgb(228, 250, 196), true, pill);

            DrawText(g, "DONG BANG RUNG TAY", padL + 18 * S, padT + 212 * S, 11, Color.FromArgb(255, 250, 184), true, pill);
            DrawText(g, "HEM DONG BANG BAC", padL + 294 * S, padT + 54 * S, 10, Color.FromArgb(255, 250, 184), true, pill);

            DrawText(g, "HO RUNG DONG", padL + 388 * S, padT + 196 * S, 11, Color.FromArgb(194, 240, 255), true, pill);
            DrawText(g, "GOC BIEN & BAI CAT SE MO RONG", padL + 346 * S, padT + 362 * S, 12, Color.FromArgb(188, 240, 255), true, pill);

            // 3 Map Exits (position markers only, no dirt roads yet!)
            DrawText(g, "LOI RA -> MAP CONG BOSS ^", padL + 300 * S, padT + 4 * S, 11, Color.FromArgb(235, 204, 255), true, exitPill);
            DrawText(g, "LOI RA -> MAP LANG >", padL + 448 * S, padT + 212 * S, 11, Color.FromArgb(198, 240, 255), true, exitPill);
            DrawText(g, "< LOI RA MAP RUNG SAU", padL + 6 * S, padT + 236 * S, 11, Color.FromArgb(198, 250, 208), true, exitPill);

            // Legend Panel text
            int cy = padT + 16;
            DrawText(g, "PHAN BO V4 — DUNG NET VE TAY", lx + 16, cy, 15, Color.FromArgb(250, 240, 198));
            cy = padT + 47;
            foreach (var item in legendItems)
            {
                DrawText(g, item.Item2, lx + 44, cy, 12, Color.FromArgb(224, 235, 250), false);
                cy += 28;
            }

            cy += 20;
            DrawText(g, "THAY DOI CHINH O BAN V4", lx + 16, cy, 14, Color.FromArgb(174, 235, 255)); cy += 26;
            string[] specs = {
                "• Ve lai 3 khoi nui H3 BAM SAT 100% net den ve tay:",
                "  1) Khoi Tay Bac - Bac: vuot cong mem xuong (0,196) -> (288,34).",
                "  2) Khoi Dong Bac: luon vong cung tu (400,0) -> (356,64) -> (512,134).",
                "  3) Khoi Tay Nam: mo rong mem tu (0,272) -> (118,324) -> (132,384).",
                "• XOA SACH toan bo duong dat & cau thang duong mon (di sau!).",
                "• XOA toan bo cac cho gach X: suoi Bac (vao Ho Cay TG),",
                "  suoi Dong (vao Ho Dong), suoi Tay Nam & Ho Rung Tay Nam!",
                "• GIU NGUYEN: Ho & Dao Cay The Gioi (tam), Khoang Dong Bang",
                "  Trong Nui + Suoi/Ho Thung Lung, Ho Rung Dong, Ao nho, Bien SE!",
                string.Format("• DONG BANG (H2): ~{0} o = {1:F1}% ({2:F2}/6 map)", totalPlainsH2, plainsPct, plainsSixths),
                string.Format("• 1 LOP NUI (H3): ~{0} o ({1:F1}% map)", mountainH3, mtnPct),
                string.Format("• NUOC + BAI CAT (H0+H1): {0:F1}% (Bien SE: {1:F1}%)", waterBeachPct, oceanTiles * 100.0 / totalCells),
                string.Format("• Tong dat choi & xay tu do: ~{0} o ({1:F1}%)", totalLand, totalLand * 100.0 / totalCells),
                "• 512x384 o = 48 Chunk 64x64 (PPU 32) | MasterMask da cap nhat!"
            };
            foreach (var s in specs)
            {
                DrawText(g, s, lx + 16, cy, 12, Color.FromArgb(219, 232, 245), false);
                cy += 23;
            }

            string previewPath = Path.Combine(outDir, "PREVIEW_22_WorldMap_512x384_MasterBlueprint_v4.png");
            bmp.Save(previewPath, ImageFormat.Png);
            bmp.Save(Path.Combine(artifactDir, "PREVIEW_22_WorldMap_512x384_MasterBlueprint_v4.png"), ImageFormat.Png);
            Console.WriteLine("Saved " + previewPath);
        }
    }
}
