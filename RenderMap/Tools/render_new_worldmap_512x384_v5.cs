using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;

public static class NewWorldMapBlueprintV5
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
        public void Set(int x, int y, RGBA c)
        {
            if (x < 0 || x >= w || y < 0 || y >= h) return;
            int k = (y * w + x) * 4;
            px[k] = c.b; px[k + 1] = c.g; px[k + 2] = c.r; px[k + 3] = c.a;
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
        return SNoise(x * 0.015, y * 0.015, seed) * 0.56
             + SNoise(x * 0.040, y * 0.040, seed + 17) * 0.29
             + SNoise(x * 0.092, y * 0.092, seed + 37) * 0.15;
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
    // BRAND-NEW SEAMLESS 512 x 384 OVERWORLD CONCEPT — INSPIRED BY SAMPLE 1!
    // Built 100% around the audited 32x32 Wilderness + Bog texture kit:
    //   - North/NW/NE Stepped Mountain Highlands (Low 1T & High 2T cliffs, Cave Entrance, Campsite)
    //   - Iconic 3-Tier Cascading Waterfall Gorge -> Winding River Archipelago (Islets, Water Rocks, Arch & Plank Bridges!)
    //   - Vast Sunlit Central-West & Central-East Farming Plains (Meadows, Flower Fields, Autumnal Groves, Terrace Knolls!)
    //   - Sweeping Southern -> SE Sapphire Ocean Coastline (Golden Crescent Beach, River Estuary, Coastal Cliff Overlook, Pier & Offshore Islets!)
    // ========================================================================
    public static void Generate(string outDir, string artifactDir)
    {
        const int MW = 512, MH = 384;
        // Elevation tiers:
        //  0 = Water (River / Archipelago Basin / Ocean)
        //  1 = Low Shore / Golden Beach / Pier / River Islet Low Shelf
        //  2 = Main Sunlit Plains (H2 — Farm & Village Expansion)
        //  3 = Elevated Mountain Terrace / Highland (H3 — 1T Cliff above H2)
        //  4 = Upper Mountain Summit / Gorge Crest (H4 — Tall 2T Cliff in far NW/NE!)
        // Surface codes:
        //  0=DeepOcean, 1=River/ShallowWater, 2=LightMeadowGrass, 3=DarkForestGrass,
        //  4=DirtTrail, 5=FlowerMeadow, 6=GoldenSandBeach, 7=RockyHighland/CliffTop,
        //  8=CobblePier/Sanctuary, 9=StarterFarmSoil, 10=WoodArchBridge, 11=WoodPlankBridge,
        //  12=Stairs, 13=TieredWaterfall, 14=WhitewaterSplash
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
                    if (PointInPoly(wx, wy, poly))
                    {
                        elev[Idx(x, y)] = setE;
                        surf[Idx(x, y)] = setS;
                    }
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
                    double rWob = radius + (Fbm(px * 1.4, py * 1.4, 808) - 0.5) * Math.Min(3.5, radius * 0.35);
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
        // ZONE 1: STEPPED NORTHERN & WESTERN MOUNTAIN HIGHLANDS (H3 + CRESTS H4)
        // Inspired by Sample 1's organic multi-level cliff silhouettes!
        // ====================================================================
        // 1A. NW Cascade Mountain Range (holds the 3-tier waterfall gorge & upper pine plateau)
        var nwRange = SampleSpline(new Pt[] {
            new Pt(-12, 162), new Pt(0, 152), new Pt(34, 140), new Pt(74, 134),
            new Pt(114, 118), new Pt(154, 108), new Pt(194, 92), new Pt(228, 72),
            new Pt(258, 54), new Pt(278, 28), new Pt(282, 0), new Pt(282, -14)
        });
        nwRange.Add(new Pt(-14, -14));
        FillOrganicPoly(nwRange, 7.5, 101, 3, 3); // Deep forest highland grass (H3)

        // Upper H4 Summit Ridge inside NW Range (for Tall 2-tier Wilderness Cliff drama + Cave Entrance!)
        var nwSummit = SampleSpline(new Pt[] {
            new Pt(-12, 74), new Pt(0, 68), new Pt(48, 60), new Pt(102, 56),
            new Pt(156, 48), new Pt(202, 34), new Pt(224, 0), new Pt(224, -14)
        });
        nwSummit.Add(new Pt(-14, -14));
        FillOrganicPoly(nwSummit, 5.5, 109, 4, 7);

        // Cozy Inner Highland Clearing (H2 Meadow Glade tucked inside NW mountains!)
        PaintRotBlob(58, 104, 34, 22, -12, 4.5, 115, 2, 2);

        // 1B. NE Pine & Autumn Highland Massif (separated by a sunlit northern pass!)
        var neRange = SampleSpline(new Pt[] {
            new Pt(334, -14), new Pt(332, 0), new Pt(340, 32), new Pt(358, 56),
            new Pt(392, 76), new Pt(424, 96), new Pt(454, 114), new Pt(486, 128),
            new Pt(512, 134), new Pt(526, 136)
        });
        neRange.Add(new Pt(526, -14));
        FillOrganicPoly(neRange, 7.0, 201, 3, 3);

        // Upper H4 Alpine Crest in far NE corner (mining / lookout peak)
        var neSummit = SampleSpline(new Pt[] {
            new Pt(404, -14), new Pt(404, 0), new Pt(418, 28), new Pt(448, 48),
            new Pt(484, 62), new Pt(512, 68), new Pt(526, 68)
        });
        neSummit.Add(new Pt(526, -14));
        FillOrganicPoly(neSummit, 5.0, 209, 4, 7);

        // 1C. Scenic SW Coastal Headland Cliff (H3 — overlooks the Southern Sea!)
        var swCliff = SampleSpline(new Pt[] {
            new Pt(-14, 266), new Pt(0, 268), new Pt(34, 276), new Pt(66, 294),
            new Pt(82, 322), new Pt(76, 354), new Pt(58, 384), new Pt(54, 398)
        });
        swCliff.Add(new Pt(-14, 398));
        FillOrganicPoly(swCliff, 5.5, 301, 3, 3);

        // 1D. SIGNATURE SAMPLE-1 TOUCH: Small Stepped Terrace Knolls (H3 grassy mounds on the plains & along river!)
        PaintRotBlob(164, 152, 16, 12, -10, 2.5, 321, 3, 2); // Riverbank lookout knoll (just like Sample 1!)
        PaintRotBlob(318, 174, 22, 16,  14, 3.5, 322, 3, 2); // Central-East Autumn Terrace Knoll (Sample 1 centerpiece!)
        PaintRotBlob(338, 198, 16, 12, -18, 2.5, 323, 3, 3); // Twin shoulder terrace with sunken floral alley!
        PaintRotBlob(224, 246, 14, 10,   6, 2.2, 324, 3, 2); // Cozy southern bridgehead knoll

        // ====================================================================
        // ZONE 2: NATURAL DARK FOREST PATCHES & WILDFLOWER MEADOWS ON H2 PLAINS
        // (Utilizing wildernessTilesGrass dark/light + wildernessTilesFlowers!)
        // ====================================================================
        PaintRotBlob(28,  204, 36, 46,  6, 8.0, 411, null, 3); // Deep West Forest border
        PaintRotBlob(478, 202, 42, 46, -8, 8.0, 412, null, 3); // Deep East Forest border
        PaintRotBlob(118, 226, 34, 24,  8, 6.0, 421, null, 5); // West Wildflower Meadow
        PaintRotBlob(398, 156, 36, 24,-10, 6.0, 422, null, 5); // East Wildflower Meadow
        PaintRotBlob(298, 104, 26, 22, 12, 5.0, 423, null, 5); // Northern Pass Flower Glade

        // ====================================================================
        // ZONE 3: SWEEPING SOUTHERN & SE SAPPHIRE OCEAN, GOLDEN BEACH & ISLETS!
        // A true grand coastline running from SW Coastal Cliff all the way to SE Bay!
        // ====================================================================
        // Sweeping golden beach belt (H1) along the South & SE coast
        var beachPoly = SampleSpline(new Pt[] {
            new Pt(54, 398), new Pt(62, 368), new Pt(92, 338), new Pt(142, 322),
            new Pt(206, 314), new Pt(276, 304), new Pt(344, 286), new Pt(404, 266),
            new Pt(462, 254), new Pt(512, 250), new Pt(526, 250)
        });
        beachPoly.Add(new Pt(526, 398));
        FillOrganicPoly(beachPoly, 6.5, 501, 1, 6);

        // Deep Sapphire Ocean (H0) carving a grand curved bay & open sea along South/SE!
        var oceanPoly = SampleSpline(new Pt[] {
            new Pt(66, 398), new Pt(76, 378), new Pt(108, 356), new Pt(158, 342),
            new Pt(222, 338), new Pt(288, 328), new Pt(356, 308), new Pt(416, 288),
            new Pt(474, 276), new Pt(512, 274), new Pt(526, 274)
        });
        oceanPoly.Add(new Pt(526, 398));
        FillOrganicPoly(oceanPoly, 5.5, 502, 0, 0);

        // Re-assert SW Coastal Cliff plunging dramatically straight into the sea (no sand under cliff!)
        FillOrganicPoly(swCliff, 5.5, 301, 3, 3);

        // Scenic Offshore Coastal Islands (accessible by fishing boat / shallow sandbar bridge!)
        PaintRotBlob(446, 344, 28, 19, -12, 4.0, 511, 1, 6); // Offshore Sandy Paradise Islet (H1 beach ring)
        PaintRotBlob(446, 342, 18, 12, -12, 2.5, 512, 2, 2); // Lush green grassy center (H2)
        PaintRotBlob(346, 356, 13,  9,  16, 2.2, 513, 2, 3); // Small Rocky Sea-Stack Islet

        // 01A Coastal Cobble Harbor Pier on the central-south bay!
        for (int y = 314; y < 336; y++)
            for (int x = 258; x < 292; x++)
            {
                elev[Idx(x, y)] = 1;
                surf[Idx(x, y)] = 8;
            }

        // ====================================================================
        // ZONE 4: SAMPLE-1 SIGNATURE WATER SYSTEM — 3-TIER WATERFALL GORGE ->
        //         WINDING RIVER -> CENTRAL ARCHIPELAGO BASIN -> SEA ESTUARY!
        // ====================================================================
        // 4A. Upper Mountain Headwater -> 3-Tier Cascade Gorge (x≈116, y=0..124!)
        PaintSplineRibbon(new Pt[] {
            new Pt(110, 0), new Pt(114, 34), new Pt(116, 68), new Pt(116, 108), new Pt(120, 136)
        }, 7.0, 1, 0, false);

        // 4B. Main Winding River sweeping East-then-South through the heart of the map (Sample 1 layout!)
        PaintSplineRibbon(new Pt[] {
            new Pt(120, 136), new Pt(148, 168), new Pt(194, 178), new Pt(244, 158),
            new Pt(294, 146), new Pt(346, 150), new Pt(394, 174), new Pt(418, 212),
            new Pt(402, 254), new Pt(382, 294) // Flows naturally into SE Ocean Estuary!
        }, 8.5, 1, 0, false);

        // 4C. Southern River Fork -> Central Archipelago Lake -> Flows cleanly out into Southern Sea!
        PaintSplineRibbon(new Pt[] {
            new Pt(188, 178), new Pt(178, 214), new Pt(198, 250), new Pt(228, 278), new Pt(220, 320), new Pt(212, 352)
        }, 7.5, 1, 0, false);

        // Expand Central Archipelago Basin around (198, 224) — full of Sample-1 charming islets & river rocks!
        PaintRotBlob(196, 222, 34, 28, -14, 5.5, 601, 0, 1);

        // Paint 4 Iconic Sample-1 Miniature Islets inside the River & Archipelago Basin!
        PaintRotBlob(192, 218, 12, 9.5, -8, 1.8, 611, 2, 2); // Main Sanctuary Islet (Autumnal Elder Tree!)
        PaintRotBlob(176, 240,  7.5, 6.0, 12, 1.2, 612, 1, 4); // Tiny dirt/cobble river islet
        PaintRotBlob(216, 206,  6.5, 5.5, -6, 1.2, 613, 2, 2); // Tiny grassy rock islet
        PaintRotBlob(264, 152,  7.0, 5.5, 10, 1.2, 614, 2, 2); // Mid-river stepping islet near North Bank!

        // 4D. NE Mountain Spring Waterfall -> Serene Woodland Pond in East Valley
        PaintSplineRibbon(new Pt[] {
            new Pt(446, 0), new Pt(440, 42), new Pt(430, 82), new Pt(424, 118)
        }, 3.4, 1, 0, false);
        PaintBlob(426, 134, 14, 10.5, 2.5, 621, 0, 1);

        // ====================================================================
        // ZONE 5: SIGNATURE 3-TIER CASCADING WATERFALLS (EXACT SAMPLE-1 FEEL!)
        // ====================================================================
        Action<int, int, int, int> DrawCascadeStep = (cx, y0, halfW, h) =>
        {
            for (int y = y0; y < y0 + h; y++)
                for (int x = cx - halfW; x <= cx + halfW; x++)
                    if (x >= 0 && x < MW && y >= 0 && y < MH)
                        surf[Idx(x, y)] = (y == y0 + h - 1) ? 14 : 13;
        };
        // Iconic 3-Step Cascading Waterfall down the NW Gorge (exact tribute to top-left of Sample 1!)
        DrawCascadeStep(115, 54, 7, 7);  // Tier 1 Drop (H4 -> Upper Pool)
        DrawCascadeStep(116, 74, 7, 7);  // Tier 2 Drop (Mid Cascade)
        DrawCascadeStep(116, 98, 7, 8);  // Tier 3 Drop (H3 -> Main River above Arch Bridge!)
        // Gentle Mid-River Weir / Low Cascade entering the Archipelago Basin (just like Sample 1!)
        DrawCascadeStep(181, 198, 6, 4);
        // NE Highland Waterfall into East Pond
        DrawCascadeStep(431, 86, 4, 6);
        DrawCascadeStep(437, 46, 4, 5);

        // ====================================================================
        // ZONE 6: ORGANIC SAMPLE-1 DIRT TRAILS, ARCHED & PLANK BRIDGES & STAIRS!
        // Seamless playable loop connecting ALL 3 Biomes (Plains <-> Mountains <-> Beach)!
        // ====================================================================
        // Main East-West Highway crossing the River via Plank Bridge & looping above the gorge
        PaintSplineRibbon(new Pt[] {
            new Pt(0, 212), new Pt(56, 206), new Pt(108, 188), new Pt(120, 152),
            new Pt(166, 134), new Pt(222, 126), new Pt(286, 122), new Pt(348, 124),
            new Pt(408, 160), new Pt(462, 178), new Pt(511, 182)
        }, 3.6, 4, null, true);

        // North Mountain Ascent & Pass -> Map Cong Boss (North Exit)
        PaintSplineRibbon(new Pt[] {
            new Pt(286, 122), new Pt(296, 86), new Pt(308, 44), new Pt(314, 0)
        }, 3.4, 4, null, true);

        // Scenic NW Highland Trail (into Inner Glade + Cave Waterfall Entrance + Campsite)
        PaintSplineRibbon(new Pt[] {
            new Pt(166, 134), new Pt(138, 114), new Pt(92, 108), new Pt(58, 104), new Pt(48, 78)
        }, 2.8, 4, null, true);

        // Scenic NE Highland Climb Trail
        PaintSplineRibbon(new Pt[] {
            new Pt(304, 64), new Pt(356, 62), new Pt(398, 56), new Pt(438, 36)
        }, 2.7, 4, null, true);

        // Central-South Farm & Coastal Boulevard -> Harbor Pier & Golden Beach!
        PaintSplineRibbon(new Pt[] {
            new Pt(286, 122), new Pt(282, 178), new Pt(282, 232), new Pt(276, 278), new Pt(276, 314)
        }, 3.5, 4, null, true);

        // West Starter Farm -> Southern Beach Promenade & SW Coastal Overlook
        PaintSplineRibbon(new Pt[] {
            new Pt(108, 188), new Pt(114, 248), new Pt(136, 294), new Pt(194, 306), new Pt(276, 294)
        }, 3.2, 4, null, true);
        PaintSplineRibbon(new Pt[] {
            new Pt(114, 248), new Pt(76, 282), new Pt(46, 316)
        }, 2.7, 4, null, true);

        // East Plains -> SE Beach & Offshore Islet Bridge approach
        PaintSplineRibbon(new Pt[] {
            new Pt(282, 232), new Pt(342, 240), new Pt(416, 250), new Pt(456, 266)
        }, 3.0, 4, null, true);

        // Starter Farm Soil Patch in the wide sunlit West-Central Plains (x=66..100, y=224..246)
        for (int y = 224; y < 246; y++)
            for (int x = 66; x < 100; x++)
                if (elev[Idx(x, y)] == 2) surf[Idx(x, y)] = 9;

        // BRIDGES (Using BOTH Arched Wooden Bridge & Long Plank Bridges from Wilderness/Objects!)
        Action<int, int, int, int, int> DrawBridge = (x0, y0, bw, bh, code) =>
        {
            for (int y = y0; y < y0 + bh; y++)
                for (int x = x0; x < x0 + bw; x++)
                    if (x >= 0 && x < MW && y >= 0 && y < MH) surf[Idx(x, y)] = code;
        };
        DrawBridge(106, 116, 22, 7, 10); // Iconic Arched Wooden Bridge dead-center below 3-Tier Cascade (Sample 1!)
        DrawBridge(279, 134, 8, 26, 11); // Grand North-South Wooden Plank Bridge across main river (Sample 1!)
        DrawBridge(210, 294, 22, 6, 11); // West-East Plank Bridge across lower river mouth
        DrawBridge(388, 236, 24, 6, 10); // Scenic Arched Bridge across East River Estuary
        DrawBridge(272, 334, 6, 20, 11); // Harbor Pier Wooden Fishing Dock into the Sea!
        DrawBridge(442, 270, 7, 56, 11); // Long Scenic Causeway / Wooden Pier out to Offshore Paradise Islet!

        // STAIRS on key cliff transitions
        Action<int, int, int, int> DrawStairs = (x0, y0, sw, sh) =>
        {
            for (int y = y0; y < y0 + sh; y++)
                for (int x = x0; x < x0 + sw; x++)
                    if (x >= 0 && x < MW && y >= 0 && y < MH) surf[Idx(x, y)] = 12;
        };
        DrawStairs(148, 108, 7, 6); // Plains -> NW Highland trail
        DrawStairs(86,  106, 6, 6); // NW Highland -> Inner Glade
        DrawStairs(352,  58, 7, 6); // North Pass -> NE Highland
        DrawStairs(414,  44, 6, 6); // NE Highland -> NE Summit
        DrawStairs(66,  286, 7, 6); // West Plains -> SW Coastal Overlook
        DrawStairs(272, 310, 8, 5); // South Plains -> 01A Harbor Pier
        DrawStairs(314, 184, 6, 5); // Central Autumn Knoll Stairs

        // ====================================================================
        // COMPUTE BIOME STATS
        // ====================================================================
        int landPlayable = 0, plainsH2 = 0, beachH1 = 0, mtnH3 = 0, peakH4 = 0, riverWater = 0, oceanWater = 0;
        for (int ty = 0; ty < MH; ty++)
            for (int tx = 0; tx < MW; tx++)
            {
                int i = Idx(tx, ty), e = elev[i], s = surf[i];
                if (e == 0)
                {
                    if (s == 0) oceanWater++; else riverWater++;
                }
                else
                {
                    landPlayable++;
                    if (e == 1) beachH1++;
                    else if (e == 2) plainsH2++;
                    else if (e == 3) mtnH3++;
                    else if (e == 4) peakH4++;
                }
            }
        double totalCells = MW * MH;
        Console.WriteLine("NEW 512x384 SEAMLESS WORLD STATS (Sample-1 Inspired):");
        Console.WriteLine(string.Format("  Plains (H2): {0} ({1:F1}%)", plainsH2, plainsH2 * 100.0 / totalCells));
        Console.WriteLine(string.Format("  Mountains (H3+H4): {0} ({1:F1}% | H3={2}, H4={3})", mtnH3 + peakH4, (mtnH3 + peakH4) * 100.0 / totalCells, mtnH3, peakH4));
        Console.WriteLine(string.Format("  Golden Beach & Pier (H1): {0} ({1:F1}%)", beachH1, beachH1 * 100.0 / totalCells));
        Console.WriteLine(string.Format("  Ocean (H0 Deep): {0} ({1:F1}%) | River & Lagoons: {2} ({3:F1}%)", oceanWater, oceanWater * 100.0 / totalCells, riverWater, riverWater * 100.0 / totalCells));
        Console.WriteLine(string.Format("  Total Playable Land: {0} ({1:F1}%)", landPlayable, landPlayable * 100.0 / totalCells));

        // ====================================================================
        // EXPORT 1px/tile MASTER DATA MASK FOR NEW WORLD MAP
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
            maskBmp.Save(Path.Combine(outDir, "WorldData_NewMap_512x384_Mask.png"), ImageFormat.Png);

        // ====================================================================
        // RENDER RICH PAINTERLY CONCEPT BLUEPRINT (3 px/tile = 1536 x 1152)
        // Rendered directly in Target 01A Option B Palette so user sees the final vibe!
        // ====================================================================
        const int S = 3;
        int mapW = MW * S, mapH = MH * S;
        int padL = 46, padT = 56, padB = 34, legW = 472;
        int outW = padL + mapW + legW + 24;
        int outH = padT + mapH + padB;

        var img = new Img(outW, outH, new RGBA(15, 19, 30, 255));

        // Locked 01A (Option B) Target Color Palette!
        var colDeepOcean  = new RGBA(20, 62, 108);
        var colMidOcean   = new RGBA(33, 98, 145);
        var colShalCoast  = new RGBA(51, 138, 168);
        var colRiver      = new RGBA(42, 114, 158);
        var colWaterfall  = new RGBA(178, 232, 255);
        var colFoam       = new RGBA(232, 248, 255);

        var colMeadowH2   = new RGBA(106, 158, 74);
        var colDarkGrass  = new RGBA(76, 124, 62);
        var colFlowerFld  = new RGBA(128, 174, 82);
        var colHighGrass  = new RGBA(92, 138, 68);
        var colSummitRock = new RGBA(148, 139, 129);
        var colDirtTrail  = new RGBA(173, 134, 98);
        var colSandBeach  = new RGBA(226, 204, 142);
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
                RGBA c = colDeepOcean;
                if (e == 0)
                {
                    if (s == 1) c = colRiver;
                    else
                    {
                        // Depth gradient from shoreline into deep sapphire ocean!
                        int minDist = 14;
                        for (int oy = -10; oy <= 10; oy += 2)
                            for (int ox = -10; ox <= 10; ox += 2)
                            {
                                int nx = tx + ox, ny = ty + oy;
                                if (nx >= 0 && nx < MW && ny >= 0 && ny < MH && elev[Idx(nx, ny)] > 0)
                                {
                                    int d = Math.Abs(ox) + Math.Abs(oy);
                                    if (d < minDist) minDist = d;
                                }
                            }
                        c = (minDist <= 4) ? colShalCoast : ((minDist <= 10) ? colMidOcean : colDeepOcean);
                    }
                }
                else
                {
                    switch (s)
                    {
                        case 2: c = (e >= 3) ? colHighGrass : colMeadowH2; break;
                        case 3: c = (e >= 3) ? colHighGrass : colDarkGrass; break;
                        case 4: c = colDirtTrail; break;
                        case 5: c = colFlowerFld; break;
                        case 6: c = colSandBeach; break;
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

                // Subtle organic pixel texture accents (flowers, plowed furrows, ocean foam ripples!)
                if (s == 5 && Hash2(tx, ty, 333) > 0.84)
                    img.Set(px + 1, py + 1, (Hash2(tx, ty, 444) > 0.45) ? new RGBA(245, 206, 78) : new RGBA(250, 246, 232));
                if (s == 9 && ty % 2 == 0)
                    img.FillRect(px, py + S - 1, S, 1, new RGBA(86, 56, 40));
                if (s == 10 && tx % 2 == 0)
                    img.FillRect(px, py, 1, S, new RGBA(96, 52, 34));
                if (s == 11 && ((ty % 2 == 0 && tx > 270 && tx < 300) || (tx % 2 == 0 && ty > 230 && ty < 310)))
                    img.FillRect(px, py + S - 1, S, 1, new RGBA(116, 74, 44));
            }
        }

        // Render 3D Stepped Limestone Cliffs (Short 1T vs Tall 2T drops!) + Shoreline Foam!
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

                // Soft shoreline foam along golden beach
                if (e == 1 && s == 6 && (eS == 0 || eN == 0 || eW == 0 || eE == 0))
                {
                    if (eS == 0) img.FillRect(px, py + S, S, 2, colFoam);
                    else img.FillRect(px, py, S, 1, colFoam);
                }

                if (e > eS && s != 6)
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
                if (e > eN && s != 6) img.FillRect(px, py, S, 2, colCliffRim);
                if (e > eW && s != 6) img.FillRect(px, py, 2, S, colCliffFace);
                if (e > eE && s != 6) img.FillRect(px + S - 2, py, 2, S, colCliffDeep);
            }
        }

        // Scatter Sample-1 Style Lush Vegetation (Pine on Mountains, Oak on Borders/Groves, Autumnal Red-Gold near River & Knolls, Water Rocks in River/Coast!)
        Action<int, int, int, int> DrawTreeCanopy = (tx, ty, kind, radPx) =>
        {
            // kind: 0=Pine(Dark Teal), 1=Oak(Lush Green-Gold), 2=Autumnal(Crimson-Amber like Sample 1!)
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
                if (e == 0 || s == 4 || s == 6 || s == 8 || s == 9 || s >= 10) continue;

                // Keep central farming meadows super open & buildable!
                bool inWestFarmOpen = (tx > 46 && tx < 158 && ty > 174 && ty < 292);
                bool inEastFarmOpen = (tx > 236 && tx < 386 && ty > 194 && ty < 296);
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
                double density = (s == 3 || e >= 3) ? 0.44 : 0.84; // Dense lush woodland framing borders & highlands (Sample 1!)
                if (hVal > density)
                {
                    int kind = (e >= 3) ? ((Hash2(tx, ty, 888) > 0.25) ? 0 : 1) : ((Hash2(tx, ty, 888) > 0.72) ? 2 : 1);
                    int rad = (Hash2(tx, ty, 999) > 0.55) ? 6 : 5;
                    DrawTreeCanopy(tx, ty, kind, rad);
                }
            }
        }

        // Signature Sample-1 Autumnal Focal Trees on River Islets & Central Autumn Knoll!
        DrawTreeCanopy(192, 217, 2, 10); // Grand Crimson-Gold Sanctuary Tree on main Archipelago Islet!
        DrawTreeCanopy(216, 205, 2, 6);
        DrawTreeCanopy(318, 173, 2, 9);  // Iconic Autumnal Tree on Central-East Terrace Knoll!
        DrawTreeCanopy(328, 178, 1, 6);
        DrawTreeCanopy(164, 151, 1, 7);  // Riverbank lookout knoll tree
        DrawTreeCanopy(446, 341, 1, 8);  // Offshore Paradise Islet trees
        DrawTreeCanopy(452, 344, 2, 6);

        // Scatter River & Coastal Water Rocks (wildernessRockWater03..11 4-frame!)
        int[,] waterRocks = {
            {156,168}, {218,170}, {248,154}, {314,148}, {366,158}, {178,214}, {204,242}, {182,256},
            {226,232}, {388,286}, {332,334}, {364,344}, {418,354}, {484,316}, {122,366}, {176,356}
        };
        for (int r = 0; r < waterRocks.GetLength(0); r++)
        {
            int rx = padL + waterRocks[r, 0] * S, ry = padT + waterRocks[r, 1] * S;
            img.FillDisc(rx, ry + 2, 4.5, colFoam);
            img.FillDisc(rx, ry, 3.6, new RGBA(104, 98, 106));
            img.FillDisc(rx - 1, ry - 1, 1.8, colCliffRim);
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
        // Starter Homestead in lush West-Central Plains
        DrawBuilding(78, 212, 8, 7, new RGBA(188, 82, 64), new RGBA(226, 214, 188));
        DrawBuilding(88, 216, 2, 2, new RGBA(214, 160, 72), new RGBA(226, 214, 188));
        // NW Mountain Campsite Tent (wildernessCampsiteTent) & Cave Entrance marker (wildernessCaveRight)
        DrawBuilding(58, 98, 5, 4, new RGBA(154, 134, 104), new RGBA(96, 78, 62));
        DrawBuilding(44, 62, 8, 6, new RGBA(52, 56, 82), new RGBA(24, 28, 48)); // Waterfall Cave Entrance!

        // 8 x 6 = 48 Chunk Grid (64x64 tiles each)
        for (int gx = 0; gx <= MW; gx += 64)
        {
            int x = padL + gx * S;
            bool isMajor = (gx == 256);
            var col = isMajor ? new RGBA(110, 226, 255, 145) : new RGBA(255, 255, 255, 42);
            for (int y = padT; y < padT + mapH; y += isMajor ? 8 : 6)
                img.FillRect(x, y, 1, isMajor ? 5 : 3, col);
        }
        for (int gy = 0; gy <= MH; gy += 64)
        {
            int y = padT + gy * S;
            bool isMajor = (gy == 192);
            var col = isMajor ? new RGBA(110, 226, 255, 145) : new RGBA(255, 255, 255, 42);
            for (int x = padL; x < padL + mapW; x += isMajor ? 8 : 6)
                img.FillRect(x, y, isMajor ? 5 : 3, 1, col);
        }
        img.StrokeRect(padL, padT, mapW, mapH, new RGBA(130, 150, 185, 255), 2);

        // 1 Camera Screen Box (20 x 11 tiles) right over Starter Homestead!
        int camX = padL + 72 * S, camY = padT + 210 * S;
        img.StrokeRect(camX, camY, 20 * S, 11 * S, new RGBA(255, 235, 96, 255), 2);

        // Legend Panel background
        int lx = padL + mapW + 22;
        img.FillRect(lx, padT, legW - 10, mapH, new RGBA(20, 25, 38, 255));
        img.StrokeRect(lx, padT, legW - 10, mapH, new RGBA(68, 82, 112, 255), 1);

        var legendItems = new List<Tuple<RGBA, string>>
        {
            Tuple.Create(colMeadowH2,   string.Format("H2 — Dai Dong Bang Farm & Thung Lung (~{0} o = {1:F1}%)", plainsH2, plainsH2 * 100.0 / totalCells)),
            Tuple.Create(colFlowerFld,  "H2 — Canh Dong Hoa Dai (wildernessTilesFlowers)"),
            Tuple.Create(colHighGrass,  string.Format("H3 — Cao Nguyen Nui & Rung Thong (~{0} o)", mtnH3)),
            Tuple.Create(colSummitRock, string.Format("H4 — Dinh Nui Vach Cao 2 Tang (~{0} o)", peakH4)),
            Tuple.Create(colSandBeach,  string.Format("H1 — Bai Cat Vang Chay Doc Bo Nam-DN (~{0} o)", beachH1)),
            Tuple.Create(colDeepOcean,  string.Format("H0 — Vanh Bien Sapphire & Dao Ngoai Khoi (~{0:F1}%)", oceanWater * 100.0 / totalCells)),
            Tuple.Create(colRiver,      "H0 — Song Uon Luon + Ho Quan Dao Tieu Dao (Mau 1)"),
            Tuple.Create(colWaterfall,  "H0 — Chuoi Thac Nuoc 3 Bac + Ghenh Thac 4 Frame"),
            Tuple.Create(colDirtTrail,  "Duong Dat Mon Huu Co + Cau Thang Bac Da/Dat"),
            Tuple.Create(colBridgeArch, "Cau Vom Go (BridgeWoodenArch) & Cau Van (BridgePlank)"),
            Tuple.Create(colCobble,     "Ben Cang Da Cuoi 01A & Cau Tau Cau Ca Bien"),
            Tuple.Create(colFarmSoil,   "Khu Khoi Dau (Nha 8x7 + Ruong Mau + Trai/Cua Hang)")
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

            var pill     = Color.FromArgb(220, 14, 18, 30);
            var waterPil = Color.FromArgb(225, 16, 44, 72);
            var exitPill = Color.FromArgb(235, 56, 34, 92);

            DrawText(g, "PHAC THAO BAN DO LIEN HOAN TOAN MOI 512 x 384 O — CAM HUNG ANH MAU 1 (NUI BAC THANG • SONG TIEU DAO • DONG BANG • BIEN NAM-DN)",
                     padL, 14, 15, Color.FromArgb(252, 242, 200));

            DrawText(g, "1 MAN HINH CAMERA (20x11 o)", camX - 18, camY - 18, 10, Color.FromArgb(255, 238, 108), true, Color.FromArgb(225, 16, 20, 32));

            // Mountain & Gorge labels
            DrawText(g, "DINH NUI TAY BAC (H4 — VACH CAO 2T)", padL + 10 * S, padT + 12 * S, 11, Color.FromArgb(236, 240, 250), true, pill);
            DrawText(g, "CUA HANG THAC (8f)", padL + 22 * S, padT + 50 * S, 10, Color.FromArgb(196, 240, 255), true, pill);
            DrawText(g, "THUNG LUNG & TRAI", padL + 36 * S, padT + 112 * S, 10, Color.FromArgb(218, 255, 182), true, pill);
            DrawText(g, "HEM THAC NUOC 3 BAC (MAU 1!)", padL + 122 * S, padT + 66 * S, 11, Color.FromArgb(186, 244, 255), true, waterPil);
            DrawText(g, "CAU VOM GO CHAN THAC", padL + 126 * S, padT + 114 * S, 10, Color.FromArgb(255, 224, 164), true, pill);

            DrawText(g, "CAO NGUYEN RUNG THONG & DINH DONG BAC (H3/H4)", padL + 366 * S, padT + 20 * S, 11, Color.FromArgb(228, 250, 198), true, pill);
            DrawText(g, "HO RUNG DONG", padL + 432 * S, padT + 132 * S, 10, Color.FromArgb(194, 240, 255), true, pill);

            // Central Plains & River Archipelago labels
            DrawText(g, "DONG BANG KHOI DAU & FARM TAY (MO RONG TU DO!)", padL + 36 * S, padT + 252 * S, 12, Color.FromArgb(255, 250, 184), true, pill);
            DrawText(g, "QUAN DAO SONG & CAY CO THU (MAU 1!)", padL + 148 * S, padT + 190 * S, 11, Color.FromArgb(255, 222, 146), true, waterPil);
            DrawText(g, "CAU VAN GO LON", padL + 286 * S, padT + 144 * S, 10, Color.FromArgb(255, 226, 168), true, pill);
            DrawText(g, "DOI LA THU TRUNG TAM (H3)", padL + 306 * S, padT + 162 * S, 10, Color.FromArgb(255, 206, 152), true, pill);
            DrawText(g, "DONG BANG NAM-DONG (XAY LANG / RUONG 8 NGUOI)", padL + 236 * S, padT + 258 * S, 12, Color.FromArgb(255, 250, 184), true, pill);

            // Ocean & Coast labels
            DrawText(g, "MUI DA NGAM BIEN (H3)", padL + 8 * S, padT + 332 * S, 11, Color.FromArgb(228, 250, 198), true, pill);
            DrawText(g, "BEN CANG 01A & CAU TAU", padL + 242 * S, padT + 340 * S, 10, Color.FromArgb(255, 238, 178), true, pill);
            DrawText(g, "BAI CAT VANG VONG CUNG & VINH BIEN SAPPHIRE NAM-DN", padL + 150 * S, padT + 364 * S, 12, Color.FromArgb(186, 244, 255), true, waterPil);
            DrawText(g, "CUA SONG DO RA BIEN", padL + 372 * S, padT + 278 * S, 10, Color.FromArgb(196, 244, 255), true, waterPil);
            DrawText(g, "DAO NGOAI KHOI (CAU GO NOI)", padL + 412 * S, padT + 356 * S, 10, Color.FromArgb(255, 244, 186), true, pill);

            // 3 Border Exits
            DrawText(g, "LOI RA -> MAP CONG BOSS ^", padL + 280 * S, padT + 4 * S, 11, Color.FromArgb(235, 204, 255), true, exitPill);
            DrawText(g, "LOI RA -> MAP LANG >", padL + 448 * S, padT + 170 * S, 11, Color.FromArgb(198, 240, 255), true, exitPill);
            DrawText(g, "< LOI RA MAP RUNG SAU", padL + 6 * S, padT + 196 * S, 11, Color.FromArgb(198, 250, 208), true, exitPill);

            // Legend panel text
            int cy = padT + 16;
            DrawText(g, "BAN DO MOI 512 x 384 (THEO GOI TEXTURE 32px)", lx + 16, cy, 14, Color.FromArgb(250, 240, 198));
            cy = padT + 47;
            foreach (var item in legendItems)
            {
                DrawText(g, item.Item2, lx + 44, cy, 11, Color.FromArgb(224, 235, 250), false);
                cy += 27;
            }

            cy += 16;
            DrawText(g, "DIEM NHAN THIET KE (DUNG 100% GOI TEXTURE)", lx + 16, cy, 13, Color.FromArgb(174, 235, 255)); cy += 24;
            string[] specs = {
                "• 100% ban do lien mach 512x384 o (48 Chunk 64x64, PPU 32),",
                "  ve bang bang mau MUC TIEU 01A (Option B) truoc khi recolor!",
                "• LAY CAM HUNG TRUC TIEP ANH MAU 1:",
                "  - Hem Thac Nuoc 3 Bac Tay Bac do qua Cau Vom Go (ArchBridge).",
                "  - Song uon luon chia nhanh om Quan Dao Tieu Dao + Da noi 4f.",
                "  - U doi co bac thap (Terrace Knolls) & Rung La Thu tao chieu sau.",
                "  - Cua Hang Thac (CaveEntrance 8f) + Khu Cam Trai tren nui TB.",
                "• DONG BANG RONG THOANG CHO CO-OP 8 NGUOI:",
                string.Format("  - Dong bang H2 (~{0:F1}%) + Bai bien H1 + Nui H3/H4 = ~{1:F1}% dat choi!", plainsH2 * 100.0 / totalCells, landPlayable * 100.0 / totalCells),
                "  - 2 canh dong Farm lon (Tay & Nam-Dong) xay nha & mo ruong tu do!",
                "• BIEN NAM - DONG NAM HOANH TRANG & LOGIC DIA LY:",
                "  - Nui (Bac) -> Thac 3 bac -> Song Tieu Dao -> Cua Bien -> Dai Duong!",
                "  - Bai cat vang vong cung (recolor tu Wilderness 32px), Ben cang 01A,",
                "    Mui Da Ngam Bien Tay Nam & Dao Ngoai Khoi co cau go noi ra!",
                "• CHUA DUNG UNITY — Duyet xong map & danh muc -> Chinh mau 01A!"
            };
            foreach (var s in specs)
            {
                DrawText(g, s, lx + 16, cy, 11.5f, Color.FromArgb(219, 232, 245), false);
                cy += 22;
            }

            string previewPath = Path.Combine(outDir, "PREVIEW_24_NewWorldMap_512x384_MasterConcept.png");
            bmp.Save(previewPath, ImageFormat.Png);
            bmp.Save(Path.Combine(artifactDir, "PREVIEW_24_NewWorldMap_512x384_MasterConcept.png"), ImageFormat.Png);
            Console.WriteLine("Saved " + previewPath);
        }
    }
}
