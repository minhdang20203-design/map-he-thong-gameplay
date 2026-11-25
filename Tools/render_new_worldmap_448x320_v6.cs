using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;

public static class NewWorldMap448x320V6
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
        public byte[] px; // BGRA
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
        public void FillDisc(int cx, int cy, double rad, RGBA c)
        {
            int r = (int)Math.Ceiling(rad);
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                    if (dx * dx + dy * dy <= rad * rad) Blend(cx + dx, cy + dy, c);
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
        return SNoise(x * 0.016, y * 0.016, seed) * 0.56
             + SNoise(x * 0.042, y * 0.042, seed + 17) * 0.29
             + SNoise(x * 0.095, y * 0.095, seed + 37) * 0.15;
    }

    static List<Pt> SampleSpline(Pt[] ctrl, int samplesPerSeg = 14)
    {
        var res = new List<Pt>();
        int n = ctrl.Length;
        for (int i = 0; i < n - 1; i++)
        {
            Pt p0 = ctrl[Math.Max(0, i - 1)], p1 = ctrl[i], p2 = ctrl[i + 1], p3 = ctrl[Math.Min(n - 1, i + 2)];
            for (int s = 0; s < samplesPerSeg; s++)
            {
                double t = (double)s / samplesPerSeg, t2 = t * t, t3 = t2 * t;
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
            double xi = poly[i].x, yi = poly[i].y, xj = poly[j].x, yj = poly[j].y;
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
            using (var shBr = new SolidBrush(Color.FromArgb(230, 8, 12, 22)))
                g.DrawString(text, font, shBr, x + 1, y + 1);
            using (var fgBr = new SolidBrush(color))
                g.DrawString(text, font, fgBr, x, y);
        }
    }

    // ========================================================================
    // COMPACT 448 x 320 OVERWORLD FARM & WILDERNESS (7 x 5 = 35 CHUNKS 64x64)
    // - Shrinks 512x384 by ~27% & REMOVES Ocean entirely (moved to separate Map Bien!)
    // - Keeps Sample-1 DNA: 3-Tier NW Cascade Gorge -> Arch Bridge -> Winding River -> Plank Bridge
    // - Places SACRED WORLD TREE LAKE & 2-TIER ISLAND (14x16 World Tree) right in the circled basin!
    // - Honors ALL X marks:
    //     * Removed riverbank knoll (164,152)
    //     * Removed Central-East Autumn Terrace Knolls (now wide open H2 plains!)
    //     * Removed NE mountain stream & 2 waterfalls (kept serene standalone East Forest Lake!)
    // ========================================================================
    public static void Generate(string outDir, string artifactDir)
    {
        const int MW = 448, MH = 320;
        // Elevation: 0=Water, 1=WorldTree Outer Ring (H1), 2=Main Plains (H2), 3=Highlands (H3), 4=Upper Summit (H4)
        // Surface:   0=DeepLake, 1=River/Shallow, 2=LightMeadow, 3=DarkForestGrass, 4=DirtTrail, 5=FlowerMeadow,
        //            7=SummitRock, 8=CobbleSanctuary, 9=StarterFarmSoil, 10=WoodArchBridge, 11=WoodPlankBridge,
        //            12=Stairs, 13=TieredWaterfall, 14=WhitewaterSplash
        int[] elev = new int[MW * MH];
        int[] surf = new int[MW * MH];
        for (int i = 0; i < MW * MH; i++) { elev[i] = 2; surf[i] = 2; }
        Func<int, int, int> Idx = (x, y) => y * MW + x;

        Action<List<Pt>, double, int, int, int> FillOrganicPoly = (poly, wobble, seed, setE, setS) =>
        {
            for (int y = 0; y < MH; y++)
                for (int x = 0; x < MW; x++)
                {
                    double wx = x + (Fbm(x, y, seed) - 0.5) * 2.0 * wobble;
                    double wy = y + (Fbm(x, y, seed + 53) - 0.5) * 2.0 * wobble;
                    if (PointInPoly(wx, wy, poly)) { elev[Idx(x, y)] = setE; surf[Idx(x, y)] = setS; }
                }
        };

        Action<double, double, double, double, double, double, int, int?, int?> PaintRotBlob =
            (cx, cy, rx, ry, angleDeg, wobble, seed, setE, setS) =>
        {
            double rad = angleDeg * Math.PI / 180.0;
            double ca = Math.Cos(rad), sa = Math.Sin(rad);
            double maxR = Math.Max(rx, ry) + wobble + 4;
            int x0 = Math.Max(0, (int)Math.Floor(cx - maxR)), x1 = Math.Min(MW - 1, (int)Math.Ceiling(cx + maxR));
            int y0 = Math.Max(0, (int)Math.Floor(cy - maxR)), y1 = Math.Min(MH - 1, (int)Math.Ceiling(cy + maxR));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    double dx = x - cx, dy = y - cy;
                    double rxL = dx * ca + dy * sa, ryL = -dx * sa + dy * ca;
                    double n = (Fbm(x, y, seed) - 0.5) * 2.0 * wobble;
                    if (Hypot(rxL / rx, ryL / ry) + n / Math.Min(rx, ry) <= 1.0)
                    {
                        if (setE.HasValue) elev[Idx(x, y)] = setE.Value;
                        if (setS.HasValue) surf[Idx(x, y)] = setS.Value;
                    }
                }
        };

        Action<double, double, double, double, double, int, int?, int?> PaintBlob =
            (cx, cy, rx, ry, wobble, seed, setE, setS) => PaintRotBlob(cx, cy, rx, ry, 0.0, wobble, seed, setE, setS);

        Action<Pt[], double, int, int?, bool> PaintSplineRibbon = (ctrl, radius, sVal, forceE, onlyLand) =>
        {
            var pts = SampleSpline(ctrl, 18);
            for (int i = 0; i < pts.Count - 1; i++)
            {
                double ax = pts[i].x, ay = pts[i].y, bx = pts[i + 1].x, by = pts[i + 1].y;
                int steps = Math.Max(1, (int)Math.Ceiling(Hypot(bx - ax, by - ay) * 2.0));
                for (int k = 0; k <= steps; k++)
                {
                    double t = (double)k / steps;
                    double px = ax + (bx - ax) * t, py = ay + (by - ay) * t;
                    double rWob = radius + (Fbm(px * 1.4, py * 1.4, 808) - 0.5) * Math.Min(3.2, radius * 0.32);
                    int r = (int)Math.Ceiling(rWob + 1);
                    for (int dy = -r; dy <= r; dy++)
                        for (int dx = -r; dx <= r; dx++)
                        {
                            int gx = (int)Math.Round(px) + dx, gy = (int)Math.Round(py) + dy;
                            if (gx < 0 || gx >= MW || gy < 0 || gy >= MH) continue;
                            if (Hypot(dx, dy) <= rWob)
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
        // ZONE 1: NORTHERN & NW STEPPED MOUNTAIN HIGHLANDS (H3 + UPPER CREST H4)
        // ====================================================================
        // 1A. NW Cascade Mountain Range (holds 3-tier waterfall gorge, inner glade & Cave Entrance)
        var nwRange = SampleSpline(new Pt[] {
            new Pt(-12, 134), new Pt(0, 126), new Pt(34, 118), new Pt(70, 114),
            new Pt(106, 102), new Pt(142, 92), new Pt(178, 78), new Pt(210, 62),
            new Pt(234, 42), new Pt(248, 20), new Pt(250, 0), new Pt(250, -14)
        });
        nwRange.Add(new Pt(-14, -14));
        FillOrganicPoly(nwRange, 6.5, 101, 3, 3);

        // Upper H4 Summit Crest in NW (Tall 2T cliff drama + Waterfall Cave Entrance)
        var nwSummit = SampleSpline(new Pt[] {
            new Pt(-12, 62), new Pt(0, 56), new Pt(44, 50), new Pt(92, 46),
            new Pt(140, 40), new Pt(178, 28), new Pt(198, 0), new Pt(198, -14)
        });
        nwSummit.Add(new Pt(-14, -14));
        FillOrganicPoly(nwSummit, 5.0, 109, 4, 7);

        // Cozy Inner Highland Glade & Campsite (H2 meadow tucked inside NW mountains!)
        PaintRotBlob(52, 88, 30, 19, -10, 4.0, 115, 2, 2);

        // 1B. NE Pine Highland Massif (NO NE creek or waterfalls — X'd out by user!)
        var neRange = SampleSpline(new Pt[] {
            new Pt(296, -14), new Pt(296, 0), new Pt(304, 28), new Pt(322, 50),
            new Pt(352, 68), new Pt(384, 86), new Pt(416, 100), new Pt(448, 106), new Pt(462, 108)
        });
        neRange.Add(new Pt(462, -14));
        FillOrganicPoly(neRange, 6.5, 201, 3, 3);

        // Upper H4 NE Alpine Peak (mining / overlook)
        var neSummit = SampleSpline(new Pt[] {
            new Pt(360, -14), new Pt(360, 0), new Pt(374, 24), new Pt(402, 42),
            new Pt(432, 52), new Pt(448, 56), new Pt(462, 56)
        });
        neSummit.Add(new Pt(462, -14));
        FillOrganicPoly(neSummit, 4.5, 209, 4, 7);

        // NO riverbank knoll (X'd out!) and NO Central-East Autumn Terrace Knolls (X'd out!)
        // -> The entire central & southern region opens into vast sunlit Farming Plains!

        // ====================================================================
        // ZONE 2: NATURAL FOREST BORDERS & WILDFLOWER MEADOWS ON H2 PLAINS
        // ====================================================================
        PaintRotBlob(22,  196, 30, 56,   4, 7.0, 411, null, 3); // Lush West Forest border (Sample 1 framing!)
        PaintRotBlob(426, 206, 32, 58,  -6, 7.0, 412, null, 3); // Lush East Forest border
        PaintRotBlob(38,  298, 48, 28,  10, 6.5, 413, null, 3); // Cozy SW Woodland corner (replacing old coastal cliff)
        PaintRotBlob(112, 244, 30, 22,   8, 5.5, 421, null, 5); // West Wildflower Meadow
        PaintRotBlob(318, 186, 38, 26, -10, 6.0, 422, null, 5); // Central-East Wildflower Meadow (where X'd knoll was!)
        PaintRotBlob(268,  88, 24, 20,  10, 4.5, 423, null, 5); // Northern Pass Flower Glade

        // ====================================================================
        // ZONE 3: SAMPLE-1 SIGNATURE 3-TIER WATERFALL GORGE, WINDING RIVER &
        //         SACRED WORLD TREE LAKE + 2-TIER ISLAND (EXACT CIRCLED SPOT!)
        // ====================================================================
        // 3A. NW Headwater -> 3-Tier Cascade Gorge (x≈102, y=0..112!)
        PaintSplineRibbon(new Pt[] {
            new Pt(98, 0), new Pt(100, 30), new Pt(102, 62), new Pt(102, 94), new Pt(106, 118)
        }, 6.5, 1, 0, false);

        // 3B. Main Winding River sweeping East then South-East out toward Map Bien!
        PaintSplineRibbon(new Pt[] {
            new Pt(106, 118), new Pt(134, 144), new Pt(174, 152), new Pt(222, 136),
            new Pt(268, 128), new Pt(314, 136), new Pt(352, 162), new Pt(368, 204),
            new Pt(354, 250), new Pt(344, 290), new Pt(342, 320)
        }, 7.8, 1, 0, false);

        // 3C. Gentle feeder channel from Main River -> SACRED WORLD TREE LAKE (exact circled spot!)
        //     + calm southern outflow exiting toward Map Bien!
        PaintSplineRibbon(new Pt[] {
            new Pt(174, 152), new Pt(174, 174)
        }, 7.0, 1, 0, false);
        PaintSplineRibbon(new Pt[] {
            new Pt(188, 236), new Pt(202, 264), new Pt(198, 294), new Pt(194, 320)
        }, 6.2, 1, 0, false);

        // SACRED WORLD TREE LAKE & GRAND 2-TIER WORLD TREE ISLAND (centered at (178, 204)!)
        // Big enough to comfortably host the 14x16 World Tree + 2-tier island + breathing room!
        PaintBlob(178, 204, 39, 32, 4.5, 601, 0, 0); // Deep Sapphire World Tree Lake
        PaintBlob(178, 202, 23, 18, 1.8, 602, 1, 2); // H1 outer lush island ring
        PaintBlob(178, 200, 15, 12, 1.0, 603, 2, 8); // H2 cobble sanctuary (holds 14x16 World Tree!)

        // Two charming tiny Sample-1 water-rock / lilypad mini-islets on outer edge of World Tree Lake
        PaintRotBlob(148, 224, 6.0, 4.8, 10, 1.0, 612, 1, 4);
        PaintRotBlob(208, 186, 5.5, 4.5, -8, 1.0, 613, 2, 2);

        // 3D. Standalone Serene East Forest Lake (NO NE stream/waterfalls — X'd out!)
        PaintBlob(378, 128, 16, 11.5, 2.8, 621, 0, 0);

        // 3E. Signature 3-Tier Cascading Waterfalls (NW Gorge) + Gentle Weir entering World Tree Lake!
        Action<int, int, int, int> DrawCascadeStep = (cx, y0, halfW, h) =>
        {
            for (int y = y0; y < y0 + h; y++)
                for (int x = cx - halfW; x <= cx + halfW; x++)
                    if (x >= 0 && x < MW && y >= 0 && y < MH)
                        surf[Idx(x, y)] = (y == y0 + h - 1) ? 14 : 13;
        };
        DrawCascadeStep(101, 44, 6, 6); // Tier 1 Drop (H4)
        DrawCascadeStep(102, 62, 6, 6); // Tier 2 Drop
        DrawCascadeStep(102, 84, 6, 7); // Tier 3 Drop (H3 -> Main River above Arch Bridge!)
        DrawCascadeStep(174, 168, 6, 4); // Gentle Whitewater Weir pouring into Sacred World Tree Lake!

        // ====================================================================
        // ZONE 4: ORGANIC DIRT TRAILS, ARCHED & PLANK BRIDGES & STAIRS
        // Connects ALL zones + 4 Map Exits (Boss North, Village East, Deep Forest West, Ocean South!)
        // ====================================================================
        // Main East-West Spine crossing Arch Bridge & Grand Plank Bridge
        PaintSplineRibbon(new Pt[] {
            new Pt(0, 184), new Pt(48, 178), new Pt(90, 162), new Pt(104, 130),
            new Pt(148, 114), new Pt(200, 108), new Pt(254, 106), new Pt(314, 110),
            new Pt(366, 148), new Pt(412, 164), new Pt(447, 168)
        }, 3.3, 4, null, true);

        // North Pass -> Map Cong Boss (North Exit)
        PaintSplineRibbon(new Pt[] {
            new Pt(254, 106), new Pt(264, 72), new Pt(274, 34), new Pt(278, 0)
        }, 3.2, 4, null, true);

        // NW Highland Trail -> Inner Glade + Campsite + Cave Entrance
        PaintSplineRibbon(new Pt[] {
            new Pt(148, 114), new Pt(124, 96), new Pt(82, 92), new Pt(52, 88), new Pt(44, 66)
        }, 2.6, 4, null, true);

        // NE Highland Climb Trail
        PaintSplineRibbon(new Pt[] {
            new Pt(270, 52), new Pt(318, 52), new Pt(358, 46), new Pt(392, 32)
        }, 2.6, 4, null, true);

        // Central North-South Farm Highway -> Map Bien (South Exit!)
        PaintSplineRibbon(new Pt[] {
            new Pt(254, 106), new Pt(252, 158), new Pt(252, 214), new Pt(258, 268), new Pt(264, 319)
        }, 3.4, 4, null, true);

        // West Starter Farm -> Southern Farm Loop & East-South Connector
        PaintSplineRibbon(new Pt[] {
            new Pt(90, 162), new Pt(96, 216), new Pt(118, 266), new Pt(174, 278), new Pt(258, 268), new Pt(322, 252), new Pt(388, 242)
        }, 3.0, 4, null, true);

        // Path approach to World Tree Island South Bridge & West Bridge
        PaintSplineRibbon(new Pt[] {
            new Pt(96, 216), new Pt(126, 206), new Pt(142, 204)
        }, 2.6, 4, null, true);
        PaintSplineRibbon(new Pt[] {
            new Pt(252, 204), new Pt(228, 204), new Pt(212, 204)
        }, 2.6, 4, null, true);

        // Starter Farm Soil Patch right beside Starter Farmhouse (x=62..94, y=204..224)
        for (int y = 204; y < 224; y++)
            for (int x = 62; x < 94; x++)
                if (elev[Idx(x, y)] == 2) surf[Idx(x, y)] = 9;

        // BRIDGES (Arch Bridges + Grand Plank Bridges + 2 World Tree Island Bridges!)
        Action<int, int, int, int, int> DrawBridge = (x0, y0, bw, bh, code) =>
        {
            for (int y = y0; y < y0 + bh; y++)
                for (int x = x0; x < x0 + bw; x++)
                    if (x >= 0 && x < MW && y >= 0 && y < MH) surf[Idx(x, y)] = code;
        };
        DrawBridge(94,  98, 20, 7, 10); // Iconic Arched Wooden Bridge below 3-Tier Cascade (Sample 1!)
        DrawBridge(249, 118, 8, 24, 11); // Grand North-South Wooden Plank Bridge across main river!
        DrawBridge(136, 201, 20, 6, 11); // West Wooden Bridge into World Tree Island (from Starter Farm!)
        DrawBridge(198, 201, 20, 6, 11); // East Wooden Bridge into World Tree Island (from Central Plains!)
        DrawBridge(190, 272, 18, 6, 11); // South Trail Wooden Bridge across lower river outflow
        DrawBridge(342, 240, 22, 6, 10); // Scenic East Arched Wooden Bridge across SE River

        // STAIRS on key transitions
        Action<int, int, int, int> DrawStairs = (x0, y0, sw, sh) =>
        {
            for (int y = y0; y < y0 + sh; y++)
                for (int x = x0; x < x0 + sw; x++)
                    if (x >= 0 && x < MW && y >= 0 && y < MH) surf[Idx(x, y)] = 12;
        };
        DrawStairs(175, 213, 6, 5); // World Tree Island terraced stairs (H1->H2)
        DrawStairs(130, 94,  7, 6); // Plains -> NW Highland trail
        DrawStairs(78,  90,  6, 6); // NW Highland -> Inner Glade
        DrawStairs(314, 48,  7, 6); // North Pass -> NE Highland
        DrawStairs(372, 36,  6, 6); // NE Highland -> NE Summit

        // ====================================================================
        // COMPUTE BIOME STATS
        // ====================================================================
        int landPlayable = 0, plainsH2 = 0, islandRingH1 = 0, mtnH3 = 0, peakH4 = 0, waterTiles = 0;
        for (int ty = 0; ty < MH; ty++)
            for (int tx = 0; tx < MW; tx++)
            {
                int i = Idx(tx, ty), e = elev[i];
                if (e == 0) waterTiles++;
                else
                {
                    landPlayable++;
                    if (e == 1) islandRingH1++;
                    else if (e == 2) plainsH2++;
                    else if (e == 3) mtnH3++;
                    else if (e == 4) peakH4++;
                }
            }
        double totalCells = MW * MH;
        Console.WriteLine("COMPACT 448x320 WORLD STATS (No Ocean, World Tree Sanctuary, Sample-1 DNA):");
        Console.WriteLine(string.Format("  Total Size: 448x320 = {0} tiles (7x5 = 35 Chunks 64x64, -27% vs 512x384)", (int)totalCells));
        Console.WriteLine(string.Format("  Plains (H2): {0} ({1:F1}%)", plainsH2, plainsH2 * 100.0 / totalCells));
        Console.WriteLine(string.Format("  Mountains (H3+H4): {0} ({1:F1}% | H3={2}, H4={3})", mtnH3 + peakH4, (mtnH3 + peakH4) * 100.0 / totalCells, mtnH3, peakH4));
        Console.WriteLine(string.Format("  Water (River + World Tree Lake + East Lake): {0} ({1:F1}%)", waterTiles, waterTiles * 100.0 / totalCells));
        Console.WriteLine(string.Format("  Total Playable Land: {0} ({1:F1}%)", landPlayable, landPlayable * 100.0 / totalCells));

        // ====================================================================
        // EXPORT 1px/tile MASTER DATA MASK (448 x 320)
        // ====================================================================
        Directory.CreateDirectory(outDir);
        Directory.CreateDirectory(artifactDir);

        var dataMask = new Img(MW, MH, new RGBA(0, 0, 0, 255));
        for (int ty = 0; ty < MH; ty++)
            for (int tx = 0; tx < MW; tx++)
            {
                int e = elev[Idx(tx, ty)], s = surf[Idx(tx, ty)];
                byte chunkCode = (byte)(((tx / 64) + (ty / 64) * 7) * 7);
                dataMask.Set(tx, ty, new RGBA((byte)(e * 50), (byte)(s * 16), chunkCode, 255));
            }
        using (var maskBmp = dataMask.ToBitmap())
            maskBmp.Save(Path.Combine(outDir, "WorldData_448x320_MasterMask.png"), ImageFormat.Png);

        // ====================================================================
        // RENDER RICH PAINTERLY CONCEPT BLUEPRINT AT 3 px/tile (1344 x 960) + LEGEND
        // ====================================================================
        const int S = 3;
        int mapW = MW * S, mapH = MH * S;
        int padL = 46, padT = 56, padB = 34, legW = 478;
        int outW = padL + mapW + legW + 24;
        int outH = padT + mapH + padB;

        var img = new Img(outW, outH, new RGBA(15, 19, 30, 255));

        var colDeepLake   = new RGBA(24, 72, 118);
        var colRiver      = new RGBA(42, 114, 158);
        var colWaterfall  = new RGBA(178, 232, 255);
        var colFoam       = new RGBA(232, 248, 255);

        var colMeadowH2   = new RGBA(106, 158, 74);
        var colDarkGrass  = new RGBA(76, 124, 62);
        var colFlowerFld  = new RGBA(128, 174, 82);
        var colHighGrass  = new RGBA(92, 138, 68);
        var colSummitRock = new RGBA(148, 139, 129);
        var colDirtTrail  = new RGBA(173, 134, 98);
        var colCobble     = new RGBA(174, 165, 151);
        var colFarmSoil   = new RGBA(120, 82, 58);
        var colBridgeArch = new RGBA(148, 86, 56);
        var colBridgePlk  = new RGBA(166, 112, 68);
        var colStairs     = new RGBA(214, 202, 180);

        var colCliffRim   = new RGBA(209, 195, 170);
        var colCliffFace  = new RGBA(88, 84, 98);
        var colCliffDeep  = new RGBA(38, 42, 66);

        for (int ty = 0; ty < MH; ty++)
        {
            for (int tx = 0; tx < MW; tx++)
            {
                int e = elev[Idx(tx, ty)], s = surf[Idx(tx, ty)];
                RGBA c = colDeepLake;
                if (e == 0)
                {
                    bool nearLand = false;
                    for (int oy = -4; oy <= 4 && !nearLand; oy += 2)
                        for (int ox = -4; ox <= 4; ox += 2)
                        {
                            int nx = tx + ox, ny = ty + oy;
                            if (nx >= 0 && nx < MW && ny >= 0 && ny < MH && elev[Idx(nx, ny)] > 0) { nearLand = true; break; }
                        }
                    c = (s == 1 || nearLand) ? colRiver : colDeepLake;
                }
                else
                {
                    switch (s)
                    {
                        case 2: c = (e >= 3) ? colHighGrass : colMeadowH2; break;
                        case 3: c = (e >= 3) ? colHighGrass : colDarkGrass; break;
                        case 4: c = colDirtTrail; break;
                        case 5: c = colFlowerFld; break;
                        case 7: c = colSummitRock; break;
                        case 8: c = colCobble; break;
                        case 9: c = colFarmSoil; break;
                        default: c = colMeadowH2; break;
                    }
                }
                if (s == 10) c = colBridgeArch;
                else if (s == 11) c = colBridgePlk;
                else if (s == 12) c = colStairs;
                else if (s == 13) c = colWaterfall;
                else if (s == 14) c = colFoam;

                int px = padL + tx * S, py = padT + ty * S;
                img.FillRect(px, py, S, S, c);

                if (s == 5 && Hash2(tx, ty, 333) > 0.84)
                    img.Set(px + 1, py + 1, (Hash2(tx, ty, 444) > 0.45) ? new RGBA(245, 206, 78) : new RGBA(250, 246, 232));
                if (s == 9 && ty % 2 == 0)
                    img.FillRect(px, py + S - 1, S, 1, new RGBA(86, 56, 40));
                if (s == 10 && tx % 2 == 0)
                    img.FillRect(px, py, 1, S, new RGBA(96, 52, 34));
                if (s == 11 && ((ty % 2 == 0 && tx > 240 && tx < 265) || (tx % 2 == 0 && (ty < 215 || ty > 265))))
                    img.FillRect(px, py + S - 1, S, 1, new RGBA(116, 74, 44));
            }
        }

        // Render 3D Stepped Limestone Cliffs + Lake Foam
        for (int ty = 0; ty < MH; ty++)
        {
            for (int tx = 0; tx < MW; tx++)
            {
                int e = elev[Idx(tx, ty)], s = surf[Idx(tx, ty)];
                if (s == 10 || s == 11 || s == 12 || s == 13 || s == 14) continue;
                int px = padL + tx * S, py = padT + ty * S;
                int eS = (ty + 1 < MH) ? elev[Idx(tx, ty + 1)] : e;
                int eN = (ty - 1 >= 0) ? elev[Idx(tx, ty - 1)] : e;
                int eW = (tx - 1 >= 0) ? elev[Idx(tx - 1, ty)] : e;
                int eE = (tx + 1 < MW) ? elev[Idx(tx + 1, ty)] : e;

                if (e > eS)
                {
                    img.FillRect(px, py + S - 1, S, 1, colCliffRim);
                    int dropTiles = (e - eS >= 2 || e == 4) ? 5 : ((e >= 2) ? 3 : 2);
                    for (int d = 1; d <= dropTiles; d++)
                    {
                        if (ty + d < MH)
                        {
                            int ns = surf[Idx(tx, ty + d)];
                            if (ns != 10 && ns != 11 && ns != 12 && ns != 13 && ns != 14)
                                img.FillRect(px, py + d * S, S, S, (d == dropTiles) ? colCliffDeep : colCliffFace);
                        }
                    }
                    if (eS == 0) img.FillRect(px, py + (dropTiles + 1) * S, S, 2, colFoam);
                }
                if (e > eN) img.FillRect(px, py, S, 2, colCliffRim);
                if (e > eW) img.FillRect(px, py, 2, S, colCliffFace);
                if (e > eE) img.FillRect(px + S - 2, py, 2, S, colCliffDeep);
            }
        }

        // Scatter Lush Vegetation (Pine on Mountains, Oak on Borders, Autumnal Accents near River!)
        Action<int, int, int, int> DrawTreeCanopy = (tx, ty, kind, radPx) =>
        {
            int cx = padL + tx * S + 1, cy = padT + ty * S + 1;
            img.FillDisc(cx + 2, cy + 3, radPx, new RGBA(14, 22, 34, 95));
            RGBA darkC, midC, hiC;
            if (kind == 0)      { darkC = new RGBA(20, 52, 44);  midC = new RGBA(38, 86, 58);  hiC = new RGBA(82, 134, 72); }
            else if (kind == 1) { darkC = new RGBA(34, 74, 44);  midC = new RGBA(76, 132, 58); hiC = new RGBA(176, 198, 82); }
            else                { darkC = new RGBA(96, 28, 30);  midC = new RGBA(184, 68, 38); hiC = new RGBA(242, 168, 62); }
            img.FillDisc(cx, cy, radPx, darkC);
            img.FillDisc(cx - 1, cy - 1, radPx * 0.72, midC);
            img.FillDisc(cx - 2, cy - 2, radPx * 0.36, hiC);
        };

        for (int ty = 6; ty < MH - 6; ty += 7)
        {
            for (int tx = 6; tx < MW - 6; tx += 7)
            {
                int e = elev[Idx(tx, ty)], s = surf[Idx(tx, ty)];
                if (e == 0 || e == 1 || s == 4 || s == 8 || s == 9 || s >= 10) continue;

                // Keep central, west & south-east farming plains wide open for 8 players!
                bool inWestFarmOpen = (tx > 44 && tx < 138 && ty > 142 && ty < 276);
                bool inEastFarmOpen = (tx > 218 && tx < 392 && ty > 148 && ty < 296);
                if (inWestFarmOpen || inEastFarmOpen) continue;

                bool nearTrailOrCliff = false;
                for (int dy = -3; dy <= 3 && !nearTrailOrCliff; dy++)
                    for (int dx = -3; dx <= 3; dx++)
                    {
                        int nx = tx + dx, ny = ty + dy;
                        if (nx < 0 || nx >= MW || ny < 0 || ny >= MH) continue;
                        int ns = surf[Idx(nx, ny)];
                        if (ns == 4 || ns >= 10 || elev[Idx(nx, ny)] != e) { nearTrailOrCliff = true; break; }
                    }
                if (nearTrailOrCliff) continue;

                double hVal = Hash2(tx, ty, 777);
                double density = (s == 3 || e >= 3) ? 0.44 : 0.86;
                if (hVal > density)
                {
                    int kind = (e >= 3) ? ((Hash2(tx, ty, 888) > 0.25) ? 0 : 1) : ((Hash2(tx, ty, 888) > 0.72) ? 2 : 1);
                    int rad = (Hash2(tx, ty, 999) > 0.55) ? 6 : 5;
                    DrawTreeCanopy(tx, ty, kind, rad);
                }
            }
        }

        // SACRED WORLD TREE LANDMARK (EXACT 14 x 16 TILES = 42 x 48 px) on the 2-Tier Island at (178, 198)!
        int wtX = padL + 178 * S, wtY = padT + 196 * S;
        for (int dy = -24; dy <= 20; dy++)
            for (int dx = -24; dx <= 24; dx++)
            {
                double d = Hypot(dx / 23.0, (dy + 3) / 21.0);
                if (d <= 1.0)
                {
                    var glow = d < 0.45 ? new RGBA(242, 148, 58) : (d < 0.78 ? new RGBA(190, 72, 36) : new RGBA(112, 34, 28));
                    img.Blend(wtX + dx, wtY + dy, glow);
                }
            }
        img.FillRect(wtX - 4, wtY + 11, 8, 6, new RGBA(255, 236, 148)); // Glowing hollow door!

        // Charming Autumnal Accent Trees on river mini-islet & calm riverbanks (NO H3 knolls!)
        DrawTreeCanopy(208, 185, 2, 6);
        DrawTreeCanopy(292, 152, 2, 7);
        DrawTreeCanopy(306, 158, 1, 5);
        DrawTreeCanopy(334, 212, 2, 6);

        // Scatter 4-Frame River Water Rocks (wildernessRockWater03..11)
        int[,] waterRocks = {
            {136,144}, {198,144}, {226,134}, {284,132}, {332,148}, {360,184}, {360,224},
            {154,188}, {204,222}, {162,226}, {198,256}, {196,294}, {346,276}, {378,128}
        };
        for (int r = 0; r < waterRocks.GetLength(0); r++)
        {
            int rx = padL + waterRocks[r, 0] * S, ry = padT + waterRocks[r, 1] * S;
            img.FillDisc(rx, ry + 2, 4.2, colFoam);
            img.FillDisc(rx, ry, 3.4, new RGBA(104, 98, 106));
            img.FillDisc(rx - 1, ry - 1, 1.6, colCliffRim);
        }

        // Landmarks: Starter Farmhouse (8x7) + Shipping Bin (2x2) + NW Cave Entrance + Campsite
        Action<int, int, int, int, RGBA, RGBA> DrawBuilding = (tx, ty, tw, th, roof, wall) =>
        {
            int x = padL + tx * S, y = padT + ty * S, w = tw * S, h = th * S;
            img.FillRect(x + 2, y + 2, w, h, new RGBA(14, 18, 28, 140));
            img.FillRect(x, y, w, h * 65 / 100, roof);
            img.FillRect(x, y + h * 65 / 100, w, h - h * 65 / 100, wall);
            img.StrokeRect(x, y, w, h, new RGBA(28, 24, 36, 255), 1);
        };
        DrawBuilding(72, 192, 8, 7, new RGBA(188, 82, 64), new RGBA(226, 214, 188)); // Starter House
        DrawBuilding(82, 196, 2, 2, new RGBA(214, 160, 72), new RGBA(226, 214, 188)); // Shipping Bin
        DrawBuilding(52,  84, 5, 4, new RGBA(154, 134, 104), new RGBA(96, 78, 62));  // Campsite Tent
        DrawBuilding(38,  50, 8, 6, new RGBA(52, 56, 82), new RGBA(24, 28, 48));     // Waterfall Cave Entrance (8f)

        // 7 x 5 = 35 Chunk Grid (64x64 tiles each)
        for (int gx = 0; gx <= MW; gx += 64)
        {
            int x = padL + gx * S;
            var col = new RGBA(255, 255, 255, 48);
            for (int y = padT; y < padT + mapH; y += 6) img.FillRect(x, y, 1, 3, col);
        }
        for (int gy = 0; gy <= MH; gy += 64)
        {
            int y = padT + gy * S;
            var col = new RGBA(255, 255, 255, 48);
            for (int x = padL; x < padL + mapW; x += 6) img.FillRect(x, y, 3, 1, col);
        }
        img.StrokeRect(padL, padT, mapW, mapH, new RGBA(130, 150, 185, 255), 2);

        // 1 Camera Screen Box (20 x 11 tiles) right over Starter Homestead!
        int camX = padL + 66 * S, camY = padT + 190 * S;
        img.StrokeRect(camX, camY, 20 * S, 11 * S, new RGBA(255, 235, 96, 255), 2);

        // Legend Panel background
        int lx = padL + mapW + 22;
        img.FillRect(lx, padT, legW - 10, mapH, new RGBA(20, 25, 38, 255));
        img.StrokeRect(lx, padT, legW - 10, mapH, new RGBA(68, 82, 112, 255), 1);

        var legendItems = new List<Tuple<RGBA, string>>
        {
            Tuple.Create(colMeadowH2,   string.Format("H2 — Dai Dong Bang Farm Rong Thoang (~{0} o = {1:F1}%)", plainsH2, plainsH2 * 100.0 / totalCells)),
            Tuple.Create(colFlowerFld,  "H2 — Canh Dong Hoa Dai (wildernessTilesFlowers)"),
            Tuple.Create(colHighGrass,  string.Format("H3 — Cao Nguyen Nui & Rung Thong (~{0} o)", mtnH3)),
            Tuple.Create(colSummitRock, string.Format("H4 — Dinh Nui Vach Cao 2 Tang (~{0} o)", peakH4)),
            Tuple.Create(colDeepLake,   string.Format("H0 — Ho Cay TG + Song + Ho Rung Dong (~{0:F1}%)", waterTiles * 100.0 / totalCells)),
            Tuple.Create(colWaterfall,  "H0 — Hem Thac 3 Bac Tay Bac + Ghenh Thac 4 Frame"),
            Tuple.Create(colCobble,     "H1/H2 — Dao Cay The Gioi 2 Tang (Cay 14x16 o!)"),
            Tuple.Create(colDirtTrail,  "Duong Dat Mon Huu Co + Cau Thang + 4 Loi Ra Map"),
            Tuple.Create(colBridgeArch, "Cau Vom Go (ArchBridge) & Cau Van Go (PlankBridge)"),
            Tuple.Create(colFarmSoil,   "Khu Khoi Dau (Nha 8x7 + Ruong Mau + Trai/Cua Hang)")
        };

        int swatchY = padT + 46;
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

            var pill     = Color.FromArgb(222, 14, 18, 30);
            var waterPil = Color.FromArgb(228, 16, 44, 72);
            var exitPill = Color.FromArgb(238, 56, 34, 92);

            DrawText(g, "PHAC THAO MAP MOI THU GON 448 x 320 O (35 CHUNK) — BO BIEN (TACH MAP RIENG) • CO HO & DAO CAY THE GIOI!",
                     padL, 14, 15, Color.FromArgb(252, 242, 200));

            DrawText(g, "1 MAN HINH CAMERA (20x11)", camX - 16, camY - 18, 10, Color.FromArgb(255, 238, 108), true, Color.FromArgb(225, 16, 20, 32));

            // Mountain labels
            DrawText(g, "DINH NUI TAY BAC (H4 — VACH 2T)", padL + 8 * S, padT + 10 * S, 11, Color.FromArgb(236, 240, 250), true, pill);
            DrawText(g, "CUA HANG THAC (8f)", padL + 16 * S, padT + 38 * S, 10, Color.FromArgb(196, 240, 255), true, pill);
            DrawText(g, "THUNG LUNG & TRAI", padL + 30 * S, padT + 96 * S, 10, Color.FromArgb(218, 255, 182), true, pill);
            DrawText(g, "HEM THAC 3 BAC (MAU 1!)", padL + 108 * S, padT + 56 * S, 11, Color.FromArgb(186, 244, 255), true, waterPil);
            DrawText(g, "CAU VOM GO CHAN THAC", padL + 114 * S, padT + 98 * S, 10, Color.FromArgb(255, 224, 164), true, pill);

            DrawText(g, "CAO NGUYEN & DINH DONG BAC (BO SUOI/THAC)", padL + 314 * S, padT + 16 * S, 11, Color.FromArgb(228, 250, 198), true, pill);
            DrawText(g, "HO RUNG DONG (DOC LAP)", padL + 356 * S, padT + 140 * S, 10, Color.FromArgb(194, 240, 255), true, pill);

            // World Tree & Central Plains labels
            DrawText(g, "HO & DAO CAY THE GIOI (2 TANG • CAY 14x16 O)", padL + 122 * S, padT + 158 * S, 12, Color.FromArgb(255, 224, 138), true, waterPil);
            DrawText(g, "CAU VAN GO LON", padL + 258 * S, padT + 124 * S, 10, Color.FromArgb(255, 226, 168), true, pill);
            DrawText(g, "DONG BANG KHOI DAU & FARM TAY", padL + 36 * S, padT + 230 * S, 11, Color.FromArgb(255, 250, 184), true, pill);
            DrawText(g, "DAI DONG BANG DONG & NAM (DA BO 2 CUM DOI X — SIEU RONG!)", padL + 220 * S, padT + 194 * S, 12, Color.FromArgb(255, 250, 184), true, pill);

            // 4 Map Exits (including NEW South Exit -> Map Bien!)
            DrawText(g, "LOI RA -> MAP CONG BOSS ^", padL + 244 * S, padT + 4 * S, 11, Color.FromArgb(235, 204, 255), true, exitPill);
            DrawText(g, "LOI RA -> MAP LANG >", padL + 382 * S, padT + 158 * S, 11, Color.FromArgb(198, 240, 255), true, exitPill);
            DrawText(g, "< LOI RA MAP RUNG SAU", padL + 6 * S, padT + 172 * S, 11, Color.FromArgb(198, 250, 208), true, exitPill);
            DrawText(g, "v LOI RA -> MAP BIEN (TACH RIENG) v", padL + 216 * S, padT + 306 * S, 11, Color.FromArgb(174, 242, 255), true, exitPill);

            // Legend panel text
            int cy = padT + 16;
            DrawText(g, "THONG SO BAN DO THU GON 448 x 320 O", lx + 16, cy, 14, Color.FromArgb(250, 240, 198));
            cy = padT + 45;
            foreach (var item in legendItems)
            {
                DrawText(g, item.Item2, lx + 44, cy, 11, Color.FromArgb(224, 235, 250), false);
                cy += 27;
            }

            cy += 14;
            DrawText(g, "DA CAP NHAT DUNG 100% YEU CAU MOI NHAT", lx + 16, cy, 13, Color.FromArgb(174, 235, 255)); cy += 24;
            string[] specs = {
                "• THU GON MAP: 448 x 320 o = 143,360 o (giam ~27% so voi",
                "  512x384 -> gon chac, it loang, 7x5 = 35 Chunk 64x64 PPU 32!)",
                "  - Do phan giai: 14,336 x 10,240 px (22.4 x 28.4 man 640x360).",
                "• BO HOAN TOAN PHAN BIEN -> Tach sang Map Bien rieng,",
                "  thay bang Loi Ra phia Nam (v -> Map Bien) & 2 nhanh song chay ve!",
                "• DAT HO & DAO CAY THE GIOI (2 tang, cay 14x16 o) DUNG CHUAN",
                "  vung ban khoanh tron den, noi 2 cau go Tay/Dong cuc tien!",
                "• XOA SACH 100% CAC PHAN GACH X:",
                "  1) Xoa 2 thac & dong suoi Dong Bac (giu Ho Rung Dong doc lap).",
                "  2) Xoa u doi nho ven song duoi Cau Vom Go.",
                "  3) Xoa cum Doi La Thu H3 giua Dong Bang -> mo toang dat Farm!",
                "• GIU NGUYEN LINH HON ANH MAU 1:",
                "  - Hem Thac 3 Bac + Cau Vom Go + Song uon luon + Cau Van Go",
                "    + Da noi nuoc 4 frame + Cua Hang Thac 8f + Khu Cam Trai!",
                string.Format("• TONG DAT CHOI & XAY TU DO: ~{0} o ({1:F1}% map!)", landPlayable, landPlayable * 100.0 / totalCells),
                string.Format("  - Dong bang H2: {0:F1}% | Nui H3+H4: {1:F1}% | Nuoc: {2:F1}%",
                    plainsH2 * 100.0 / totalCells, (mtnH3 + peakH4) * 100.0 / totalCells, waterTiles * 100.0 / totalCells),
                "• CHUA DUNG UNITY — Buoc tiep theo: Chinh mau goi 32px -> 01A!"
            };
            foreach (var s in specs)
            {
                DrawText(g, s, lx + 16, cy, 11.5f, Color.FromArgb(219, 232, 245), false);
                cy += 22;
            }

            string previewPath = Path.Combine(outDir, "PREVIEW_25_WorldMap_448x320_NoOcean_WorldTree.png");
            bmp.Save(previewPath, ImageFormat.Png);
            bmp.Save(Path.Combine(artifactDir, "PREVIEW_25_WorldMap_448x320_NoOcean_WorldTree.png"), ImageFormat.Png);
            Console.WriteLine("Saved " + previewPath);
        }
    }
}
