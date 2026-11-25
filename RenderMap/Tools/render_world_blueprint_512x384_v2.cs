using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;

public static class WorldBlueprintV2
{
    struct RGBA
    {
        public byte r, g, b, a;
        public RGBA(byte r, byte g, byte b, byte a = 255) { this.r = r; this.g = g; this.b = b; this.a = a; }
    }

    class Img
    {
        public int w, h;
        public byte[] px; // BGRA order for Format32bppArgb!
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

    static double EvalCurve(double[,] pts, double t)
    {
        int n = pts.GetLength(0);
        if (t <= pts[0, 0]) return pts[0, 1];
        if (t >= pts[n - 1, 0]) return pts[n - 1, 1];
        for (int i = 0; i < n - 1; i++)
        {
            if (t >= pts[i, 0] && t <= pts[i + 1, 0])
            {
                double u = (t - pts[i, 0]) / (pts[i + 1, 0] - pts[i, 0]);
                double sm = u * u * (3 - 2 * u);
                return pts[i, 1] * (1 - sm) + pts[i + 1, 1] * sm;
            }
        }
        return pts[n - 1, 1];
    }

    static void DrawText(Graphics g, string text, int x, int y, float size, Color color, bool bold = true, Color? bgPill = null)
    {
        using (var font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
        {
            var sz = g.MeasureString(text, font);
            if (bgPill.HasValue)
            {
                using (var br = new SolidBrush(bgPill.Value))
                {
                    g.FillRectangle(br, x - 6, y - 2, (float)Math.Ceiling(sz.Width) + 10, (float)Math.Ceiling(sz.Height) + 3);
                }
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
        // Default: H2 Plains (elev = 2, surf = 2)
        // Surface codes (matching MasterMask spec):
        //  0=DeepWater, 1=Creek/Shallow, 2=Plains(H2)/H1Grass, 3=DirtTrail, 4=Cobble(Pier/Island),
        //  5=StarterFarmSoil, 6=SandBeach, 7=MountainPlateau(H3),
        //  10=BridgeWood, 11=Stairs, 12=Waterfall, 13=PlungePool
        for (int i = 0; i < MW * MH; i++) { elev[i] = 2; surf[i] = 2; }

        Func<int, int, int> Idx = (x, y) => y * MW + x;

        // ====================================================================
        // STEP 1: SINGLE BROAD ORGANIC MOUNTAIN LAYER (H3 ONLY — NO H4 LAYER!)
        // Covers West, NW, North & Upper-East (cleanly stops NORTH of East Village Exit!)
        // ====================================================================
        double[,] westRidgeX = {
            {0, 198}, {56, 184}, {108, 186}, {152, 174}, {198, 164},
            {244, 146}, {284, 124}, {320, 128}, {356, 106}, {384, 96}
        };
        double[,] northH3Y = {
            {0, 180}, {96, 160}, {150, 166}, {184, 126}, {214, 140},
            {248, 104}, {286, 104}, {322, 124}, {356, 94}, {394, 110},
            {428, 146}, {468, 174}, {512, 178}
        };
        // Upper-East ridge ends cleanly above y=210 so NO hill lobe below Map Lang exit!
        double[,] eastRidgeX = {
            {0, 356}, {64, 368}, {116, 386}, {156, 404}, {182, 422}, {202, 456}, {216, 518}
        };

        for (int y = 0; y < MH; y++)
        {
            for (int x = 0; x < MW; x++)
            {
                double nW = (Fbm(x, y, 101) - 0.5) * 24.0;
                double nN = (Fbm(x, y, 202) - 0.5) * 24.0;
                double nE = (Fbm(x, y, 303) - 0.5) * 20.0;
                bool inW = x < EvalCurve(westRidgeX, y) + nW;
                bool inN = y < EvalCurve(northH3Y, x) + nN;
                bool inE = y < 214 && x > EvalCurve(eastRidgeX, y) + nE;
                if (inW || inN || inE)
                {
                    elev[Idx(x, y)] = 3;
                    surf[Idx(x, y)] = 7;
                }
            }
        }

        // Helper: Paint organic blob
        Action<double, double, double, double, double, int, int?, int?> PaintBlob =
            (cx, cy, rx, ry, wobble, seed, setE, setS) =>
        {
            int x0 = Math.Max(0, (int)Math.Floor(cx - rx - wobble - 2));
            int x1 = Math.Min(MW - 1, (int)Math.Ceiling(cx + rx + wobble + 2));
            int y0 = Math.Max(0, (int)Math.Floor(cy - ry - wobble - 2));
            int y1 = Math.Min(MH - 1, (int)Math.Ceiling(cy + ry + wobble + 2));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    double n = (Fbm(x, y, seed) - 0.5) * 2.0 * wobble;
                    double d = Hypot((x - cx) / rx, (y - cy) / ry);
                    if (d + n / Math.Min(rx, ry) <= 1.0)
                    {
                        if (setE.HasValue) elev[Idx(x, y)] = setE.Value;
                        if (setS.HasValue) surf[Idx(x, y)] = setS.Value;
                    }
                }
            }
        };

        // Helper: Paint winding path/creek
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
                    {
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
            }
        };

        // ====================================================================
        // STEP 2: SPACIOUS INNER MOUNTAIN VALLEY PLAIN (KHOANG DONG BANG TRONG LOP NUI!)
        // Generous asymmetric H2 meadow basin (~9,000+ tiles) nestled cleanly INSIDE
        // the broad West-NW H3 mountain belt, framed 360 deg by H3 mountain cliffs!
        // ====================================================================
        PaintBlob(80, 168, 48, 42, 8.0, 451, 2, 2); // Grand main inner valley basin
        PaintBlob(112, 134, 30, 24, 5.5, 452, 2, 2); // Asymmetric NE lobe catching the NW waterfall & lake

        // Guarantee solid natural H3 mountain rim along West border so the valley stays truly enclosed!
        for (int y = 0; y < 240; y++)
            for (int x = 0; x < 24; x++)
                { elev[Idx(x, y)] = 3; surf[Idx(x, y)] = 7; }

        // Snapshot pure land elevation (H2 vs H3) BEFORE carving creeks so waterfall placement is 100% EXACT!
        int[] landElevSnapshot = (int[])elev.Clone();

        // Helper: Find EXACT point along a mountain creek where land drops from H3 -> H2!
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
        // STEP 3: CENTRAL SACRED WORLD TREE LAKE (TAM MAP — GIU NGUYEN!)
        // ====================================================================
        PaintBlob(252, 186, 42, 34, 5.5, 601, 0, 0); // Mirror lake
        PaintBlob(252, 184, 24, 19, 2.0, 602, 1, 2); // H1 outer lush ring
        PaintBlob(252, 182, 16, 13, 1.2, 603, 2, 4); // H2 cobble sanctuary (holds 14x16 World Tree!)

        // ====================================================================
        // STEP 4: CLEAN MOUNTAIN STREAMS, WATERFALLS & LAKES (ALL X MARKS HONORED!)
        // ====================================================================
        // 4A. Central-North Winding Mountain Creek -> 1 Waterfall (H3->H2) -> World Tree Lake!
        double[,] creekNorth = {
            {232, 0}, {236, 32}, {248, 62}, {260, 88}, {258, 114}, {262, 136}, {256, 154}
        };
        PaintWinding(creekNorth, 2.8, 1, 0, false);

        // 4B. Clean Single NW Mountain Creek -> Exact Waterfall -> Inner Valley Lake (NO west side tributary!)
        double[,] creekNW = {
            {88, 0}, {94, 34}, {104, 68}, {112, 98}, {116, 128}
        };
        PaintWinding(creekNW, 2.5, 1, 0, false);
        PaintBlob(116, 136, 12.0, 9.5, 2.0, 610, 0, 0); // Lake inside NE pocket of Inner Mountain Valley!

        // 4C. SW Forest Creek from West Mountain Spring -> Waterfall -> SW Woodland Lake (NO SW H4 spur!)
        PaintBlob(18, 250, 10, 8, 1.8, 611, 0, 0);
        double[,] creekSW = { {24, 250}, {52, 266}, {78, 282}, {104, 298} };
        PaintWinding(creekSW, 2.3, 1, 0, false);
        PaintBlob(108, 306, 18, 21, 3.8, 612, 0, 0);

        // 4D. Clean Single East Mountain Stream -> Direct Waterfall into East Forest Lake!
        // (NO upper tributary, NO detached horizontal channel, NO floating bridge!)
        double[,] creekEast = {
            {474, 0}, {468, 42}, {478, 84}, {464, 120}, {444, 152}, {424, 178}, {408, 198}
        };
        PaintWinding(creekEast, 2.5, 1, 0, false);
        PaintBlob(398, 206, 20, 14.5, 3.8, 613, 0, 0);

        // 4E. Small peaceful Central-South Farm Pond
        PaintBlob(214, 316, 10, 7.5, 1.8, 614, 0, 0);

        // ====================================================================
        // STEP 5: ENLARGED SE OCEAN BAY & GOLDEN BEACH (NO OFFSHORE ISLAND!)
        // Wider, grander open ocean corner (~9% ocean + sweeping golden beach)
        // while staying cleanly south of East Village Exit & 100% separate from lakes!
        // ====================================================================
        PaintBlob(472, 368, 162, 114, 7.0, 701, 1, 6); // Sweeping curved golden sand beach!
        PaintBlob(482, 378, 140, 94, 5.5, 702, 0, 0);  // Enlarged open deep sapphire ocean bay! (NO island!)

        // 01A Cobble Harbor Pier on west rim of the enlarged SE Bay
        for (int y = 326; y < 354; y++)
        {
            for (int x = 312; x < 348; x++)
            {
                elev[Idx(x, y)] = 1;
                surf[Idx(x, y)] = (x >= 318 && y >= 330) ? 4 : 2;
            }
        }

        // ====================================================================
        // STEP 6: STARTER HOMESTEAD, ORGANIC TRAILS, BRIDGES & AUTO-ALIGNED STAIRS
        // ====================================================================
        for (int y = 248; y < 268; y++)
            for (int x = 188; x < 220; x++)
                if (elev[Idx(x, y)] == 2) surf[Idx(x, y)] = 5;

        double[,] trailHomeToTree    = { {208, 240}, {232, 236}, {252, 232} };
        double[,] trailEastVillage   = { {252, 232}, {308, 244}, {372, 242}, {440, 234}, {511, 232} };
        double[,] trailSEBeach       = { {308, 244}, {322, 286}, {332, 330} }; // Aims dead-center into 01A Harbor Pier!
        double[,] trailNEBoss        = { {308, 244}, {322, 192}, {334, 140}, {354, 96}, {384, 52}, {404, 0} };
        double[,] trailWestValley    = { {192, 240}, {172, 214}, {154, 190}, {126, 178}, {80, 172}, {30, 172}, {0, 174} };
        double[,] trailValleyToNorth = { {80, 172}, {68, 130}, {60, 88}, {54, 42} };

        PaintWinding(trailHomeToTree, 2.5, 3, null, true);
        PaintWinding(trailEastVillage, 2.6, 3, null, true);
        PaintWinding(trailSEBeach, 2.4, 3, null, true);
        PaintWinding(trailNEBoss, 2.5, 3, null, true);
        PaintWinding(trailWestValley, 2.5, 3, null, true);
        PaintWinding(trailValleyToNorth, 2.3, 3, null, true);

        // Bridges (exact 5-7 tile width — NO offshore footbridge, NO floating East creek bridge!)
        Action<int, int, int, int> DrawBridge = (x0, y0, bw, bh) =>
        {
            for (int y = y0; y < y0 + bh; y++)
                for (int x = x0; x < x0 + bw; x++)
                    if (x >= 0 && x < MW && y >= 0 && y < MH) surf[Idx(x, y)] = 10;
        };
        DrawBridge(249, 202, 7, 22); // Grand South Wooden Bridge into World Tree Island
        DrawBridge(275, 182, 22, 6); // Scenic East Bridge into World Tree Island
        DrawBridge(346, 338, 24, 6); // SE Harbor Fishing Dock extending cleanly into the larger ocean bay!

        // Auto-place 7x6 Stone Stairs dead-center on actual cliff transitions along trails!
        Action<int, int, int, int> DrawStairs = (x0, y0, sw, sh) =>
        {
            for (int y = y0; y < y0 + sh; y++)
                for (int x = x0; x < x0 + sw; x++)
                    if (x >= 0 && x < MW && y >= 0 && y < MH) surf[Idx(x, y)] = 11;
        };

        var stairLog = new List<string>();
        Action<double[,], string> PlaceTrailStairs = (pts, label) =>
        {
            int count = pts.GetLength(0);
            int lastE = -1;
            int lastSX = -999, lastSY = -999;
            for (int i = 0; i < count - 1; i++)
            {
                double ax = pts[i, 0], ay = pts[i, 1];
                double bx = pts[i + 1, 0], by = pts[i + 1, 1];
                int steps = Math.Max(1, (int)Math.Ceiling(Hypot(bx - ax, by - ay) * 2.0));
                for (int k = 0; k <= steps; k++)
                {
                    double t = (double)k / steps;
                    int gx = Math.Max(0, Math.Min(MW - 1, (int)Math.Round(ax + (bx - ax) * t)));
                    int gy = Math.Max(0, Math.Min(MH - 1, (int)Math.Round(ay + (by - ay) * t)));
                    int curE = elev[Idx(gx, gy)];
                    if (lastE != -1 && curE != lastE && curE >= 1 && lastE >= 1)
                    {
                        if (Hypot(gx - lastSX, gy - lastSY) > 14)
                        {
                            DrawStairs(gx - 3, gy - 3, 7, 6);
                            stairLog.Add(string.Format("{0}: ({1},{2}) H{3}->H{4}", label, gx, gy, lastE, curE));
                            lastSX = gx; lastSY = gy;
                        }
                    }
                    if (curE >= 1) lastE = curE;
                }
            }
        };

        DrawStairs(249, 196, 7, 5); // World Tree Island terraced stairs (H1->H2)
        PlaceTrailStairs(trailNEBoss, "NE_Boss");
        PlaceTrailStairs(trailWestValley, "West_Valley");
        PlaceTrailStairs(trailValleyToNorth, "Valley_North");
        // Direct harbor stairs descending from H2 Plains straight onto the 01A Cobble Harbor Pier (H1)!
        DrawStairs(329, 323, 7, 6);
        stairLog.Add("SE_HarborPier: (332,326) H2->H1");

        // Place Waterfalls at the EXACT pre-creek H3 -> H2 cliff crossings!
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

        var wfLog = new List<string>();
        var wfN = FindExactCliffDrop(creekNorth);
        if (wfN != null) { DrawWaterfall(wfN.Item1, wfN.Item2 - 1, 6, 4); wfLog.Add("North:" + wfN.Item1 + "," + wfN.Item2); }

        var wfNW = FindExactCliffDrop(creekNW);
        if (wfNW != null) { DrawWaterfall(wfNW.Item1, wfNW.Item2 - 1, 6, 4); wfLog.Add("NW_Valley:" + wfNW.Item1 + "," + wfNW.Item2); }

        var wfE = FindExactCliffDrop(creekEast);
        if (wfE != null) { DrawWaterfall(wfE.Item1, wfE.Item2 - 1, 6, 4); wfLog.Add("East_Lake:" + wfE.Item1 + "," + wfE.Item2); }

        var wfSW = FindExactCliffDrop(creekSW);
        if (wfSW != null) { DrawWaterfall(wfSW.Item1, wfSW.Item2 - 1, 5, 3); wfLog.Add("SW_Lake:" + wfSW.Item1 + "," + wfSW.Item2); }

        // ====================================================================
        // COMPUTE STATS (Central Plains vs Inner Mountain Valley vs H3 vs Ocean)
        // ====================================================================
        bool[] visCentral = new bool[MW * MH];
        var q = new Queue<int>();
        int startIdx = Idx(200, 240);
        visCentral[startIdx] = true; q.Enqueue(startIdx);
        while (q.Count > 0)
        {
            int cur = q.Dequeue();
            int cx = cur % MW, cy = cur / MW;
            int[] dxs = { -1, 1, 0, 0 };
            int[] dys = { 0, 0, -1, 1 };
            for (int d = 0; d < 4; d++)
            {
                int nx = cx + dxs[d], ny = cy + dys[d];
                if (nx < 0 || nx >= MW || ny < 0 || ny >= MH) continue;
                int ni = Idx(nx, ny);
                if (!visCentral[ni] && elev[ni] == 2)
                {
                    visCentral[ni] = true; q.Enqueue(ni);
                }
            }
        }

        int totalLand = 0, centralPlains = 0, innerValley = 0, beachPierH1 = 0, mountainH3 = 0, waterTiles = 0, oceanTiles = 0;
        for (int ty = 0; ty < MH; ty++)
        {
            for (int tx = 0; tx < MW; tx++)
            {
                int i = Idx(tx, ty);
                int e = elev[i];
                if (e == 0)
                {
                    waterTiles++;
                    if (tx > 320 && ty > 260) oceanTiles++;
                }
                else
                {
                    totalLand++;
                    if (e == 1) beachPierH1++;
                    else if (e == 2)
                    {
                        if (visCentral[i]) centralPlains++;
                        else innerValley++;
                    }
                    else if (e == 3) mountainH3++;
                }
            }
        }

        Console.WriteLine("512x384 v2 Polished Stats:");
        Console.WriteLine("  Total Land: " + totalLand + " (" + (totalLand * 100.0 / (MW * MH)).ToString("F1") + "%)");
        Console.WriteLine("  Central Plains (H2): " + centralPlains);
        Console.WriteLine("  Inner Mountain Valley (H2 inside H3): " + innerValley);
        Console.WriteLine("  Beach/Pier/Island Ring (H1): " + beachPierH1);
        Console.WriteLine("  Single Broad Mountain Layer (H3): " + mountainH3);
        Console.WriteLine("  Water Total: " + waterTiles + " (SE Ocean Bay: " + oceanTiles + " = " + (oceanTiles * 100.0 / (MW * MH)).ToString("F1") + "%)");
        Console.WriteLine("  Waterfalls: " + string.Join(" | ", wfLog));
        Console.WriteLine("  Stairs: " + string.Join(" | ", stairLog));

        // ====================================================================
        // EXPORT 1px/tile MASTER DATA MASK PNG (512 x 384)
        // R = Elevation (0..3) * 50, G = Surface Code * 16, B = ChunkIndex * 5
        // ====================================================================
        Directory.CreateDirectory(outDir);
        Directory.CreateDirectory(artifactDir);

        var dataMask = new Img(MW, MH, new RGBA(0, 0, 0, 255));
        for (int ty = 0; ty < MH; ty++)
        {
            for (int tx = 0; tx < MW; tx++)
            {
                int e = elev[Idx(tx, ty)], s = surf[Idx(tx, ty)];
                byte chunkCode = (byte)(((tx / 64) + (ty / 64) * 8) * 5);
                dataMask.Set(tx, ty, new RGBA((byte)(e * 50), (byte)(s * 16), chunkCode, 255));
            }
        }
        using (var maskBmp = dataMask.ToBitmap())
            maskBmp.Save(Path.Combine(outDir, "WorldData_512x384_MasterMask.png"), ImageFormat.Png);

        // ====================================================================
        // RENDER HIGH-RES VISUAL BLUEPRINT AT 3 px/tile (1536 x 1152) + LEGEND
        // ====================================================================
        const int S = 3;
        int mapW = MW * S, mapH = MH * S;
        int padL = 46, padT = 56, padB = 34, legW = 456;
        int outW = padL + mapW + legW + 24;
        int outH = padT + mapH + padB;

        var img = new Img(outW, outH, new RGBA(16, 20, 30, 255));

        var colDeepWater  = new RGBA(28, 78, 122);
        var colShalWater  = new RGBA(44, 108, 152);
        var colPlungePool = new RGBA(60, 150, 160);
        var colWaterfall  = new RGBA(192, 236, 255);
        var colFoam       = new RGBA(224, 245, 255);

        // Crisp readable contrast between H2 Plains (lush spring meadow) and H3 Mountain Plateau (warm highland olive)!
        var colH1Grass    = new RGBA(104, 156, 82);
        var colH2Plains   = new RGBA(112, 174, 84);
        var colH3Mountain = new RGBA(146, 162, 92);
        var colRoad       = new RGBA(184, 168, 138);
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
                        case 3: c = colRoad; break;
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

        // Render 3D Limestone Cliff Edges (1 crisp mountain tier H3->H2 + shoreline rims!)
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

        // Scatter natural woodland clusters on H3 mountain layer (preserving big open glades for building!)
        for (int ty = 8; ty < MH - 8; ty += 9)
        {
            for (int tx = 8; tx < MW - 8; tx += 9)
            {
                int s = surf[Idx(tx, ty)];
                if (s == 7 && Hash2(tx, ty, 919) > 0.42)
                {
                    if (Fbm(tx * 1.2, ty * 1.2, 712) > 0.56) continue;
                    bool nearEdge = false;
                    for (int dy = -3; dy <= 3 && !nearEdge; dy++)
                        for (int dx = -3; dx <= 3; dx++)
                            if (elev[Idx(tx + dx, ty + dy)] != 3 || surf[Idx(tx + dx, ty + dy)] == 3) { nearEdge = true; break; }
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
        {
            for (int dx = -24; dx <= 24; dx++)
            {
                double d = Hypot(dx / 23.0, (dy + 3) / 21.0);
                if (d <= 1.0)
                {
                    var glow = d < 0.45 ? new RGBA(238, 140, 56) : (d < 0.78 ? new RGBA(186, 72, 36) : new RGBA(112, 34, 28));
                    img.Blend(wtX + dx, wtY + dy, glow);
                }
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
            Tuple.Create(colDeepWater,  "H0 — Ho Cay TG + 3 Ho Rung + Ao + Goc Bien SE"),
            Tuple.Create(colShalWater,  "H0 — Suoi Nui Don Mach (KHONG noi Ho ra Bien)"),
            Tuple.Create(colPlungePool, "H0 — 3 Cum Thac Nuoc Do Thang Tu Vach H3 -> H2/Ho"),
            Tuple.Create(colH2Plains,   string.Format("H2 — Dong Bang Trung Tam (~{0} o!)", centralPlains)),
            Tuple.Create(colH2Plains,   string.Format("H2 — Khoang Dong Bang Trong Nui (~{0} o!)", innerValley)),
            Tuple.Create(colH3Mountain, string.Format("H3 — 1 Lop Nui / Rung Doi Rong Duy Nhat (~{0} o)", mountainH3)),
            Tuple.Create(colSand,       "H1 — Bai Cat Vang & Bien SE Mo Rong (Khong dao nho)"),
            Tuple.Create(colCobble,     "H1/H2 — Ben Cang 01A & San Dao Cay The Gioi"),
            Tuple.Create(colFarmSoil,   "O Ruong Khoi Dau (Cuoc mo rong o MOI NOI!)"),
            Tuple.Create(colRoad,       "Loi Mon Khoi Dau + 3 Loi Ra Map Khac"),
            Tuple.Create(colBridge,     "Cau Go Dao Cay TG & Cau Tau Bien SE"),
            Tuple.Create(colStairs,     "Cau Thang Da 1 Cap H2 <-> H3 (29 Manh 360 Spec02)")
        };

        int swatchY = padT + 48;
        foreach (var item in legendItems)
        {
            img.FillRect(lx + 16, swatchY, 20, 16, item.Item1);
            img.StrokeRect(lx + 16, swatchY, 20, 16, new RGBA(200, 210, 230, 180));
            swatchY += 27;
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

            DrawText(g, "PHAC THAO V2 CHUAN 512 x 384 O — 1 DONG BANG + 1 LOP NUI RONG + DONG BANG TRONG NUI + BIEN SE MO RONG",
                     padL, 14, 17, Color.FromArgb(250, 242, 204));

            DrawText(g, "1 MAN HINH CAMERA (20x11 o = 640x360)", camX - 24, camY - 19, 10, Color.FromArgb(255, 238, 108), true, Color.FromArgb(225, 16, 20, 32));

            DrawText(g, "HO & DAO CAY THE GIOI (TAM MAP — KHONG NOI RA BIEN)", padL + 188 * S, padT + 140 * S, 13, Color.FromArgb(255, 224, 142), true, pill);
            DrawText(g, string.Format("DONG BANG TRUNG TAM H2 (~{0} O) — FARM & XAY NHA TU DO", centralPlains), padL + 132 * S, padT + 286 * S, 13, Color.FromArgb(255, 250, 184), true, pill);
            DrawText(g, "NHA KHOI DAU (8x7 o) + RUONG MAU", padL + 170 * S, padT + 271 * S, 11, Color.FromArgb(255, 240, 194), true, pill);

            // Inner Mountain Valley highlight!
            DrawText(g, string.Format("KHOANG DONG BANG TRONG NUI (H2 — ~{0} O)", innerValley), padL + 30 * S, padT + 152 * S, 12, Color.FromArgb(214, 255, 172), true, valleyPill);
            DrawText(g, "HO THUNG LUNG TB", padL + 96 * S, padT + 118 * S, 10, Color.FromArgb(194, 240, 255), true, pill);

            // Broad Single Mountain Layer H3 labels
            DrawText(g, "1 LOP NUI RONG DUY NHAT (H3 — BAC & TAY BAC, BO TANG 3!)", padL + 56 * S, padT + 28 * S, 13, Color.FromArgb(228, 250, 196), true, pill);
            DrawText(g, "LOP NUI RONG DONG BAC (H3)", padL + 392 * S, padT + 62 * S, 12, Color.FromArgb(228, 250, 196), true, pill);
            DrawText(g, "LOP NUI TAY NAM (H3 — BO H4)", padL + 14 * S, padT + 304 * S, 11, Color.FromArgb(228, 250, 196), true, pill);

            DrawText(g, "HO RUNG TAY NAM", padL + 74 * S, padT + 336 * S, 11, Color.FromArgb(194, 240, 255), true, pill);
            DrawText(g, "HO RUNG DONG (THAC DO THANG)", padL + 356 * S, padT + 224 * S, 11, Color.FromArgb(194, 240, 255), true, pill);
            DrawText(g, "GOC BIEN & BAI CAT SE MO RONG (TACH BIET HO)", padL + 332 * S, padT + 362 * S, 12, Color.FromArgb(188, 240, 255), true, pill);

            // 3 Map Exits
            DrawText(g, "LOI RA -> MAP CONG BOSS ^", padL + 368 * S, padT + 4 * S, 11, Color.FromArgb(235, 204, 255), true, exitPill);
            DrawText(g, "LOI RA -> MAP LANG >", padL + 448 * S, padT + 218 * S, 11, Color.FromArgb(198, 240, 255), true, exitPill);
            DrawText(g, "< LOI RA MAP RUNG SAU", padL + 6 * S, padT + 186 * S, 11, Color.FromArgb(198, 250, 208), true, exitPill);

            // Legend Panel text
            int cy = padT + 16;
            DrawText(g, "CHU GIAI DIA HINH V2 (512 x 384 O)", lx + 16, cy, 15, Color.FromArgb(250, 240, 198));
            cy = padT + 47;
            foreach (var item in legendItems)
            {
                DrawText(g, item.Item2, lx + 44, cy, 12, Color.FromArgb(224, 235, 250), false);
                cy += 27;
            }

            cy += 18;
            DrawText(g, "THAY DOI CHINH O BAN V2", lx + 16, cy, 14, Color.FromArgb(174, 235, 255)); cy += 26;
            int landPct = totalLand * 100 / (MW * MH);
            int waterPct = waterTiles * 100 / (MW * MH);
            double oceanPct = oceanTiles * 100.0 / (MW * MH);
            string[] specs = {
                "• BO HOAN TOAN lop nui tang 3 (H4) & mom H4 Tay Nam!",
                "• Chi con 2 cap dat: Dong Bang (H2) + 1 Lop Nui rong (H3).",
                "• Co 1 Khoang Dong Bang rong (~" + innerValley + " o) lot trong",
                "  long lop nui Tay-Tay Bac, bao quanh boi vach da & cau thang!",
                "• Giu nguyen Ho & Dao Cay The Gioi (14x16 o) o tam map.",
                "• Xoa 2 nhanh suoi phu TB/DB & doan suoi ngang + cau thua.",
                "• 3 thac nui (Bac/TB/Dong) do thang dung ria vach H3 -> H2/Ho!",
                "• Xoa mom doi H3 duoi Loi Ra Map Lang -> mo thong ra bien.",
                string.Format("• Mo rong Goc Bien & Bai Cat SE (~{0:F1}% mat bien + cat,", oceanPct),
                "  da xoa dao nho giua bien), van tach biet 100% voi Ho!",
                "• Quy mo giu nguyen: 512x384 o = 48 Chunk 64x64 (PPU 32)",
                "  - Tong dat choi & xay tu do: ~" + totalLand + " o (~" + landPct + "%)",
                "  - Dong bang H2 (Trung tam + Thung lung): ~" + (centralPlains + innerValley) + " o",
                "  - 1 Lop Nui rong H3: ~" + mountainH3 + " o | Mat nuoc: ~" + waterPct + "%",
                "• Da cap nhat WorldData_512x384_MasterMask.png dong bo!"
            };
            foreach (var s in specs)
            {
                DrawText(g, s, lx + 16, cy, 12, Color.FromArgb(219, 232, 245), false);
                cy += 23;
            }

            string previewPath = Path.Combine(outDir, "PREVIEW_20_WorldMap_512x384_MasterBlueprint_v2.png");
            bmp.Save(previewPath, ImageFormat.Png);
            bmp.Save(Path.Combine(artifactDir, "PREVIEW_20_WorldMap_512x384_MasterBlueprint_v2.png"), ImageFormat.Png);
            Console.WriteLine("Saved " + previewPath);
        }
    }
}
