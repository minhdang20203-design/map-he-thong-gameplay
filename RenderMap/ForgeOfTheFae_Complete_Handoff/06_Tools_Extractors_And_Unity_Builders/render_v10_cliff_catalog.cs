using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

// =============================================================================
// V10.2 PERFECTED STANDALONE MULTI-ANGLE MOUNTAIN CLIFF CATALOG (8 ANGLES, 1:1)
// Zero vertical sticks, zero internal slits, 100% aligned 3D Granite lobes,
// silky 45-degree beveled grass, cast cliff shadows, CliffOutcroppings & Chi Tham!
// =============================================================================
public static class Program
{
    const byte SH_CLIFFS = 1, SH_CLIFFS_GRASS = 2, SH_GRASS = 4;

    class PanelScene
    {
        public int W, H;
        public string title;
        public bool[,] h1, dirt, gLight0, gShadow0, gLight1, gShadow1, cliffWall;
        public int[,] L_g0, L_gl0, L_gs0, L_c0, L_ch0, L_nc0, L_gl1, L_gs1;
        public List<Stair> stairs = new List<Stair>();
        public List<Prop> props = new List<Prop>();
        public List<PointF> chars = new List<PointF>();

        public PanelScene(int w, int h, string t)
        {
            W = w; H = h; title = t;
            h1 = new bool[W, H]; dirt = new bool[W, H];
            gLight0 = new bool[W, H]; gShadow0 = new bool[W, H];
            gLight1 = new bool[W, H]; gShadow1 = new bool[W, H];
            cliffWall = new bool[W, H];
            L_g0 = new int[W, H]; L_gl0 = new int[W, H]; L_gs0 = new int[W, H];
            L_c0 = new int[W, H]; L_ch0 = new int[W, H]; L_nc0 = new int[W, H];
            L_gl1 = new int[W, H]; L_gs1 = new int[W, H];
        }
    }
    struct Stair { public int sx, yLip; }
    class Prop { public string rel; public float x, y; public int order; public bool remapGrey; }

    static int Pk(int sh, int c, int r) { return (sh << 16) | (c << 8) | r; }
    static int Clamp(int v, int lo, int hi) { return v < lo ? lo : (v > hi ? hi : v); }
    static int Hash2(int x, int y, int s) { unchecked { int n = x * 374761393 + y * 668265263 + s * 1442695041; n = (n ^ (n >> 13)) * 1274126177; return Math.Abs(n ^ (n >> 16)); } }
    static double SNoise(double x, double y, int s)
    {
        int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
        double fx = x - xi, fy = y - yi, ux = fx * fx * (3 - 2 * fx), uy = fy * fy * (3 - 2 * fy);
        double a = (Hash2(xi, yi, s) & 0xFFFF) / 65535.0, b = (Hash2(xi + 1, yi, s) & 0xFFFF) / 65535.0;
        double c = (Hash2(xi, yi + 1, s) & 0xFFFF) / 65535.0, d = (Hash2(xi + 1, yi + 1, s) & 0xFFFF) / 65535.0;
        return (a * (1 - ux) + b * ux) * (1 - uy) + (c * (1 - ux) + d * ux) * uy;
    }
    static double Fbm(double x, double y, int s) { return SNoise(x * 0.08, y * 0.08, s) * 0.55 + SNoise(x * 0.17, y * 0.17, s + 31) * 0.45; }

    static bool InB(PanelScene sc, int x, int y) { return x >= 0 && x < sc.W && y >= 0 && y < sc.H; }
    static void SetCSmart(PanelScene sc, int x, int y, int sh, int c, int r)
    {
        if (!InB(sc, x, y)) return;
        int cur = sc.L_c0[x, y];
        bool isFill = cur != 0 && ((cur >> 16) == SH_CLIFFS_GRASS || (cur >> 16) == SH_CLIFFS)
                   && (((cur >> 8) & 0xFF) == 2 || ((cur >> 8) & 0xFF) == 3) && ((cur & 0xFF) == 2 || (cur & 0xFF) == 3);
        if (cur == 0 || isFill) sc.L_c0[x, y] = Pk(sh, c, r);
        else sc.L_ch0[x, y] = Pk(sh, c, r);
        if (r >= 16 || (c >= 18 && r >= 12 && r <= 18)) sc.cliffWall[x, y] = true;
    }
    static void SetNC(PanelScene sc, int x, int y, int sh, int c, int r) { if (InB(sc, x, y)) sc.L_nc0[x, y] = Pk(sh, c, r); }

    // Builds a single-envelope plateau from explicit yLip segments & smooth undulating yTop curve
    // OR unions a cascading lobe cleanly into sc.h1!
    static int[] BuildLipCurve(int W, int x0, int[] lipD, int[] lipL, int yLipStart, out int x1)
    {
        int totalW = 0; foreach (int l in lipL) totalW += l;
        x1 = Math.Min(W - 1, x0 + totalW - 1);
        int[] yl = new int[W];
        int cx = x0, cy = yLipStart;
        for (int s = 0; s < lipL.Length && cx <= x1; s++)
        {
            int d = lipD[s], len = lipL[s];
            if (d == -3) { for (int k = 0; k < len && cx <= x1; k++, cx++) yl[cx] = (k < 2) ? cy : (cy - 3); cy -= 3; }
            else if (d == +3) { for (int k = 0; k < len && cx <= x1; k++, cx++) yl[cx] = (k < 4) ? cy : (cy + 3); cy += 3; }
            else { cy += d; for (int k = 0; k < len && cx <= x1; k++, cx++) yl[cx] = cy; }
        }
        while (cx <= x1) { yl[cx] = cy; cx++; }
        return yl;
    }

    // Smooths an entire plateau's North rim so it NEVER has a sudden vertical stick (|dy| <= 1 per 2-col pair!)
    static void ApplySmoothNorthEnvelope(PanelScene sc, int xMin, int xMax, int yTopWest, int yTopEast, double midBulge, int seed)
    {
        int[] minL = new int[sc.W];
        for (int x = xMin; x <= xMax; x++)
        {
            int ly = sc.H;
            for (int y = 0; y < sc.H; y++) if (sc.h1[x, y]) { ly = y; break; }
            minL[x] = ly;
        }
        int[] yt = new int[sc.W];
        yt[xMin] = Math.Max(yTopWest, minL[xMin] + 4);
        yt[xMax] = Math.Max(yTopEast, minL[xMax] + 4);

        for (int x = xMin; x <= xMax; x++)
        {
            double t = (double)(x - xMin) / Math.Max(1, xMax - xMin);
            double baseY = yt[xMin] * (1.0 - t) + yt[xMax] * t + Math.Sin(t * Math.PI) * midBulge;
            double wob = (SNoise(x * 0.14, 3.7, seed) - 0.5) * 4.5 + Math.Sin(t * Math.PI * 3.0) * 1.6;
            yt[x] = Math.Max(minL[x] + 4, (int)Math.Round(baseY + wob));
        }
        // Quantize into 2-col pairs with |dy| <= 1 and 4-col flat noses at both ends!
        int wCap = Math.Max(yt[xMin], Math.Max(minL[xMin], minL[Math.Min(xMax, xMin + 3)]) + 4);
        int eCap = Math.Max(yt[xMax], Math.Max(minL[xMax], minL[Math.Max(xMin, xMax - 3)]) + 4);
        for (int k = 0; k < 4 && xMin + k <= xMax; k++) yt[xMin + k] = wCap;
        for (int k = 0; k < 4 && xMax - k >= xMin; k++) yt[xMax - k] = eCap;

        for (int x = xMin + 4; x <= xMax - 4; x += 2)
        {
            int req = Math.Max(minL[x] + 4, (x + 1 <= xMax - 4) ? (minL[x + 1] + 4) : 0);
            int v = Clamp(yt[x], yt[x - 1] - 1, yt[x - 1] + 1);
            v = Math.Max(v, req);
            yt[x] = v;
            if (x + 1 <= xMax - 4) yt[x + 1] = v;
        }
        // Guarantee |yt[x+1] - yt[x]| <= 1 everywhere by relaxing upward from both ends!
        for (int pass = 0; pass < 40; pass++)
        {
            for (int x = xMin + 1; x <= xMax; x++) if (yt[x] < yt[x - 1] - 1) yt[x] = yt[x - 1] - 1;
            for (int x = xMax - 1; x >= xMin; x--) if (yt[x] < yt[x + 1] - 1) yt[x] = yt[x + 1] - 1;
        }
        for (int k = 0; k < 4 && xMin + k <= xMax; k++) yt[xMin + k] = yt[xMin + 3];
        for (int k = 0; k < 4 && xMax - k >= xMin; k++) yt[xMax - k] = yt[xMax - 3];

        // Rebuild column [minL[x] .. yt[x]] cleanly (0 internal holes, 0 vertical back sticks!)
        for (int x = xMin; x <= xMax; x++)
        {
            for (int y = 0; y < sc.H; y++) sc.h1[x, y] = (y >= minL[x] && y <= yt[x]);
            for (int y = 0; y < sc.H; y++) sc.cliffWall[x, y] = (y >= minL[x] - 5 && y < minL[x]);
        }
    }

    static void PaintLobe(PanelScene sc, int x0, int[] lipD, int[] lipL, int yLipStart, int[] topD, int[] topL, int yTopStart, int fuseX0 = -1, int fuseX1 = -1, int fuseYTop = -1)
    {
        int x1;
        int[] yl = BuildLipCurve(sc.W, x0, lipD, lipL, yLipStart, out x1);
        int[] yt = new int[sc.W];
        int cx = x0, cy = yTopStart;
        for (int s = 0; s < topL.Length && cx <= x1; s++)
        {
            cy += topD[s];
            for (int k = 0; k < topL[s] && cx <= x1; k++, cx++) yt[cx] = cy;
        }
        while (cx <= x1) { yt[cx] = cy; cx++; }

        for (int x = x0; x <= x1; x++) yt[x] = Math.Max(yt[x], yl[x] + 4);
        if (x0 > 0) for (int k = 0; k < 4 && x0 + k <= x1; k++) yt[x0 + k] = Math.Max(yt[x0], yl[x0 + k] + 4);
        if (x1 < sc.W - 1) for (int k = 0; k < 4 && x1 - k >= x0; k++) yt[x1 - k] = Math.Max(yt[x1], yl[x1 - k] + 4);
        if (fuseX0 >= 0 && fuseYTop >= 0)
            for (int x = Math.Max(x0, fuseX0); x <= Math.Min(x1, fuseX1); x++) yt[x] = Math.Max(yt[x], fuseYTop);

        for (int x = x0; x <= x1; x++)
        {
            for (int y = yl[x]; y <= yt[x]; y++) if (InB(sc, x, y)) sc.h1[x, y] = true;
            for (int dy = 1; dy <= 5; dy++) if (InB(sc, x, yl[x] - dy) && !sc.h1[x, yl[x] - dy]) sc.cliffWall[x, yl[x] - dy] = true;
        }
        for (int x = 0; x < sc.W; x++)
            for (int y = 0; y < sc.H; y++)
                if (sc.h1[x, y]) sc.cliffWall[x, y] = false;
    }

    static void HealNarrowVerticalGaps(PanelScene sc)
    {
        for (int x = 0; x < sc.W; x++)
        {
            int y = 0;
            while (y < sc.H)
            {
                while (y < sc.H && !sc.h1[x, y]) y++;
                if (y >= sc.H) break;
                while (y < sc.H && sc.h1[x, y]) y++;
                int gs = y;
                while (y < sc.H && !sc.h1[x, y]) y++;
                if (y < sc.H && (y - gs) <= 7)
                    for (int gy = gs; gy < y; gy++) { sc.h1[x, gy] = true; sc.cliffWall[x, gy] = false; }
            }
        }
    }

    static void AddDirtPatch(PanelScene sc, double cx, double cy, double rx, double ry, int seed, bool addBoulder = true)
    {
        for (int y = Math.Max(1, (int)(cy - ry * 1.5)); y <= Math.Min(sc.H - 2, (int)(cy + ry * 1.5)); y++)
            for (int x = Math.Max(1, (int)(cx - rx * 1.5)); x <= Math.Min(sc.W - 2, (int)(cx + rx * 1.5)); x++)
            {
                if (sc.h1[x, y] || sc.cliffWall[x, y]) continue;
                double d = Math.Sqrt(Math.Pow((x - cx) / rx, 2) + Math.Pow((y - cy) / ry, 2));
                if (d + (SNoise(x * 0.25, y * 0.25, seed) - 0.5) * 0.42 <= 1.0) sc.dirt[x, y] = true;
            }
        if (addBoulder)
        {
            int bx = (int)Math.Round(cx), by = (int)Math.Round(cy), rk = Math.Abs(seed) % 4, rs = 6 + (Math.Abs(seed) % 5);
            sc.props.Add(new Prop { rel = string.Format(@"04_Rocks_And_Cliffs\wildernessObjectsRocks0{0}Shadow.png", rk), x = bx - 0.1f, y = by - 0.1f, order = -1 });
            sc.props.Add(new Prop { rel = string.Format(@"04_Rocks_And_Cliffs\wildernessObjectsRocks0{0}.png", rk), x = bx, y = by, order = 2, remapGrey = true });
            sc.props.Add(new Prop { rel = string.Format(@"04_Rocks_And_Cliffs\wildernessObjectsRocks{0:00}Shadow.png", rs), x = bx + 1.9f, y = by - 1.1f, order = -1 });
            sc.props.Add(new Prop { rel = string.Format(@"04_Rocks_And_Cliffs\wildernessObjectsRocks{0:00}.png", rs), x = bx + 2.0f, y = by - 1.0f, order = 2, remapGrey = true });
        }
    }

    static void CompileBeveledGrass(PanelScene sc, bool[,] rawMask, int colOff, int[,] dst, bool onlyH1)
    {
        int W = sc.W, H = sc.H;
        bool[,] M = (bool[,])rawMask.Clone();
        for (int pass = 0; pass < 3; pass++)
        {
            bool chg = false;
            for (int y = 1; y < H - 1; y++)
                for (int x = 1; x < W - 1; x++)
                {
                    bool n = M[x, y + 1], s = M[x, y - 1], w = M[x - 1, y], e = M[x + 1, y];
                    if (M[x, y]) { if ((!n && !s) || (!w && !e)) { M[x, y] = false; chg = true; } }
                    else if (!onlyH1 || sc.h1[x, y]) { if ((n && s) || (w && e)) { M[x, y] = true; chg = true; } }
                }
            if (!chg) break;
        }
        Func<int, int, bool> G = (x, y) => M[Clamp(x, 0, W - 1), Clamp(y, 0, H - 1)];

        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                bool self = G(x, y);
                bool n = G(x, y + 1), s = G(x, y - 1), w = G(x - 1, y), e = G(x + 1, y);
                if (self)
                {
                    int c, r;
                    if (!n && !w && s && e)      { c = colOff + 9; r = 7; }
                    else if (!n && !e && s && w) { c = colOff + 6; r = 7; }
                    else if (!s && !w && n && e) { c = colOff + 9; r = 4; }
                    else if (!s && !e && n && w) { c = colOff + 6; r = 4; }
                    else if (!n && s && w && e)  { c = colOff + 7 + (x & 1); r = 7; }
                    else if (n && !s && w && e)  { c = colOff + 7 + (x & 1); r = 4; }
                    else if (n && s && !w && e)  { c = colOff + 9; r = 5 + (y & 1); }
                    else if (n && s && w && !e)  { c = colOff + 6; r = 5 + (y & 1); }
                    else
                    {
                        int h = Hash2(x, y, 911) % 100;
                        if (colOff == 16 && h < 14) { c = 27 + (h % 3); r = 0; }
                        else { c = colOff + 1 + (Hash2(x, y, 19) & 1); r = 1 + (Hash2(x, y, 31) & 1); }
                    }
                    dst[x, y] = Pk(SH_GRASS, c, r);
                }
                else if (!onlyH1 || sc.h1[x, y])
                {
                    if (s && e && !n && !w)      dst[x, y] = Pk(SH_GRASS, colOff + 10, 7);
                    else if (s && w && !n && !e) dst[x, y] = Pk(SH_GRASS, colOff + 11, 7);
                    else if (n && e && !s && !w) dst[x, y] = Pk(SH_GRASS, colOff + 10, 8);
                    else if (n && w && !s && !e) dst[x, y] = Pk(SH_GRASS, colOff + 11, 8);
                }
            }
    }

    static void CompileScene(PanelScene sc)
    {
        HealNarrowVerticalGaps(sc);
        int W = sc.W, H = sc.H;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                sc.L_g0[x, y] = Pk(SH_CLIFFS, 2 + (x & 1), 2 + (y & 1));
                double n = Fbm(x, y, 404);
                bool castShadow = false;
                for (int dy = 4; dy <= 8; dy++)
                    if (InB(sc, x, y + dy) && sc.h1[x, y + dy] && !sc.h1[x, y + dy - 1]) { castShadow = true; break; }

                if (sc.h1[x, y] || sc.cliffWall[x, y] || !sc.dirt[x, y])
                {
                    sc.gLight0[x, y] = true;
                    if (!sc.dirt[x, y] && (castShadow || n >= 0.53)) sc.gShadow0[x, y] = true;
                }
                if (sc.h1[x, y] && !sc.dirt[x, y])
                {
                    bool inner = true;
                    for (int dy = -2; dy <= 2 && inner; dy++)
                        for (int dx = -2; dx <= 2; dx++)
                        {
                            int nx = x + dx, ny = y + dy;
                            if (!InB(sc, nx, ny)) continue;
                            if (!sc.h1[nx, ny]) inner = false;
                        }
                    if (inner)
                    {
                        sc.gLight1[x, y] = true;
                        if (n >= 0.48) sc.gShadow1[x, y] = true;
                    }
                }
            }

        CompileBeveledGrass(sc, sc.gLight0,  0,  sc.L_gl0, false);
        CompileBeveledGrass(sc, sc.gShadow0, 16, sc.L_gs0, false);
        CompileBeveledGrass(sc, sc.gLight1,  0,  sc.L_gl1, true);
        CompileBeveledGrass(sc, sc.gShadow1, 16, sc.L_gs1, true);

        for (int x = 0; x < W; x++)
            for (int y = 0; y < H; y++)
                if (sc.h1[x, y]) sc.L_c0[x, y] = Pk(sc.dirt[x, y] ? SH_CLIFFS : SH_CLIFFS_GRASS, 2 + (x & 1), 2 + (y & 1));

        bool[,] usedS = new bool[W, H];
        for (int x0 = 0; x0 < W; x0++)
            for (int y0 = 6; y0 < H - 1; y0++)
            {
                if (!sc.h1[x0, y0] || sc.h1[x0, y0 - 1] || usedS[x0, y0]) continue;
                var xs = new List<int>(); var ys = new List<int>();
                int cx = x0, cy = y0;
                while (cx < W)
                {
                    usedS[cx, cy] = true; xs.Add(cx); ys.Add(cy);
                    if (cx + 1 >= W) break;
                    int ny = -1;
                    for (int dy = -3; dy <= 3; dy++)
                    {
                        int ty = cy + dy;
                        if (ty >= 6 && ty < H - 1 && sc.h1[cx + 1, ty] && !sc.h1[cx + 1, ty - 1] && !usedS[cx + 1, ty]) { ny = ty; break; }
                    }
                    if (ny < 0) break;
                    cx++; cy = ny;
                }
                EmitSouth(sc, xs, ys);
            }

        bool[,] usedN = new bool[W, H];
        for (int x0 = 0; x0 < W; x0++)
            for (int y0 = 6; y0 < H - 2; y0++)
            {
                if (!sc.h1[x0, y0] || sc.h1[x0, y0 + 1] || usedN[x0, y0]) continue;
                var xs = new List<int>(); var ys = new List<int>();
                int cx = x0, cy = y0;
                while (cx < W)
                {
                    usedN[cx, cy] = true; xs.Add(cx); ys.Add(cy);
                    if (cx + 1 >= W) break;
                    int ny = -1;
                    for (int dy = -2; dy <= 2; dy++)
                    {
                        int ty = cy + dy;
                        if (ty >= 6 && ty < H - 2 && sc.h1[cx + 1, ty] && !sc.h1[cx + 1, ty + 1] && !usedN[cx + 1, ty]) { ny = ty; break; }
                    }
                    if (ny < 0) break;
                    cx++; cy = ny;
                }
                EmitNorth(sc, xs, ys);
            }

        foreach (var st in sc.stairs)
        {
            int sx = st.sx, yl = st.yLip;
            for (int dr = 0; dr <= 5; dr++)
            {
                sc.L_c0[sx - 1, yl - dr] = Pk(SH_CLIFFS_GRASS, 4, 17 + dr); sc.L_ch0[sx - 1, yl - dr] = 0;
                sc.L_c0[sx + 3, yl - dr] = Pk(SH_CLIFFS_GRASS, 1, 17 + dr); sc.L_ch0[sx + 3, yl - dr] = 0;
                for (int dc = 0; dc < 3; dc++)
                {
                    int sr = (dr == 2 || dr == 5) ? 8 : 7;
                    sc.L_c0[sx + dc, yl - dr] = Pk(SH_CLIFFS, dc, sr);
                    sc.L_ch0[sx + dc, yl - dr] = 0;
                    sc.cliffWall[sx + dc, yl - dr] = false;
                }
            }
            sc.props.Add(new Prop { rel = @"04_Rocks_And_Cliffs\wildernessObjectsCliffOutcroppingsMediumSW1.png", x = sx - 2.0f, y = yl - 5.1f, order = 2, remapGrey = true });
            sc.props.Add(new Prop { rel = @"04_Rocks_And_Cliffs\wildernessObjectsCliffOutcroppingsMediumSE1.png", x = sx + 2.9f, y = yl - 5.1f, order = 2, remapGrey = true });
        }

        string[] flws = {
            @"05_Plants_Flowers_Mushrooms\wildernessObjectsPlantsFlower01.png",
            @"05_Plants_Flowers_Mushrooms\wildernessObjectsPlantsFlower03.png",
            @"05_Plants_Flowers_Mushrooms\wildernessObjectsPlantsFlower07.png",
            @"05_Plants_Flowers_Mushrooms\wildernessObjectsMushroom01a.png",
            @"05_Plants_Flowers_Mushrooms\wildernessObjectsPlantsFern01.png",
            @"05_Plants_Flowers_Mushrooms\wildernessObjectsPlantsBushSmall.png"
        };
        for (int y = 3; y < H - 3; y += 3)
            for (int x = 3; x < W - 3; x += 3)
            {
                int jx = x + (Hash2(x, y, 601) & 1), jy = y + (Hash2(x, y, 607) & 1);
                if (!InB(sc, jx, jy) || sc.cliffWall[jx, jy] || sc.dirt[jx, jy] || (Hash2(jx, jy, 701) % 100 >= 28)) continue;
                bool shd = sc.h1[jx, jy] ? sc.gShadow1[jx, jy] : sc.gShadow0[jx, jy];
                string fp = shd ? flws[3 + (Hash2(jx, jy, 709) % 3)] : flws[Hash2(jx, jy, 709) % 3];
                sc.props.Add(new Prop { rel = fp, x = jx, y = jy, order = 2 });
            }
    }

    static void EmitSouth(PanelScene sc, List<int> xs, List<int> ys)
    {
        int n = xs.Count; if (n == 0) return;
        bool atW = (xs[0] == 0), atE = (xs[n - 1] == sc.W - 1);
        bool openWest = !atW && !sc.h1[xs[0] - 1, ys[0]];
        bool openEast = !atE && !sc.h1[xs[n - 1] + 1, ys[n - 1]];
        int maxAdv = openEast ? (n - 4) : (!atE ? (n - 3) : (n - 1));

        int i = 0;
        while (i < n)
        {
            int x = xs[i], yl = ys[i];

            if (i == 0 && openWest && n >= 4 && ys[1] == yl && ys[2] == yl && ys[3] == yl)
            {
                for (int dc = 0; dc < 4; dc++)
                {
                    int c = 6 + dc, tx = x + dc;
                    SetCSmart(sc, tx, yl + 2, SH_CLIFFS_GRASS, c, 15);
                    SetCSmart(sc, tx, yl + 1, SH_CLIFFS_GRASS, c, 16);
                    SetCSmart(sc, tx, yl,     SH_CLIFFS_GRASS, c, 17);
                    for (int r = 18; r <= 21; r++) SetCSmart(sc, tx, yl - (r - 17), SH_CLIFFS_GRASS, c, r);
                    if (c >= 8) SetCSmart(sc, tx, yl - 5, SH_CLIFFS_GRASS, c, 22);
                }
                int yTopW = yl; while (yTopW + 1 < sc.H && sc.h1[x, yTopW + 1] && (x == 0 || !sc.h1[x - 1, yTopW + 1])) yTopW++;
                for (int ty = yl + 3; ty <= Math.Min(sc.H - 1, yTopW - 2); ty++)
                {
                    int rr = 13 + ((ty - (yl + 3)) % 3);
                    SetCSmart(sc, x, ty, SH_CLIFFS_GRASS, 0, rr); SetCSmart(sc, x + 1, ty, SH_CLIFFS_GRASS, 1, rr);
                }
                i += 4; continue;
            }

            if (openEast && i == n - 4 && ys[i + 1] == yl && ys[i + 2] == yl && ys[i + 3] == yl)
            {
                for (int dc = 0; dc < 4; dc++)
                {
                    int c = 10 + dc, tx = x + dc;
                    SetCSmart(sc, tx, yl + 2, SH_CLIFFS_GRASS, c, 15);
                    SetCSmart(sc, tx, yl + 1, SH_CLIFFS_GRASS, c, 16);
                    SetCSmart(sc, tx, yl,     SH_CLIFFS_GRASS, c, 17);
                    for (int r = 18; r <= 21; r++) SetCSmart(sc, tx, yl - (r - 17), SH_CLIFFS_GRASS, c, r);
                    if (c <= 11) SetCSmart(sc, tx, yl - 5, SH_CLIFFS_GRASS, c, 22);
                }
                int xE = x + 3, yTopE = yl; while (yTopE + 1 < sc.H && sc.h1[xE, yTopE + 1] && (xE + 1 >= sc.W || !sc.h1[xE + 1, yTopE + 1])) yTopE++;
                for (int ty = yl + 3; ty <= Math.Min(sc.H - 1, yTopE - 2); ty++)
                {
                    int rr = 13 + ((ty - (yl + 3)) % 3);
                    SetCSmart(sc, xE - 1, ty, SH_CLIFFS_GRASS, 4, rr); SetCSmart(sc, xE, ty, SH_CLIFFS_GRASS, 5, rr);
                }
                i += 4; continue;
            }

            // Inner Cove Join on East (into West-facing wall -> stop >=3 rows above lower lip so ZERO overwrite of lower West nose!)
            if (!openEast && !atE && i == n - 3 && ys[i + 1] == yl && ys[i + 2] == yl)
            {
                for (int dc = 0; dc < 4; dc++)
                    for (int dr = 0; dr <= 6; dr++)
                        SetCSmart(sc, x + dc, yl - dr, SH_CLIFFS_GRASS, 22 + dc, 12 + dr);
                int xWall = x + 3;
                for (int ty = yl - 7; ty >= 6 && xWall < sc.W && sc.h1[xWall, ty] && !sc.h1[xWall - 1, ty]; ty--)
                {
                    if (!sc.h1[xWall, ty - 1] || !sc.h1[xWall, ty - 2] || !sc.h1[xWall, ty - 3]) break;
                    int rr = 13 + ((yl - ty) % 3);
                    SetCSmart(sc, xWall - 1, ty, SH_CLIFFS_GRASS, 0, rr);
                    SetCSmart(sc, xWall,     ty, SH_CLIFFS_GRASS, 1, rr);
                }
                sc.props.Add(new Prop { rel = @"04_Rocks_And_Cliffs\wildernessObjectsCliffOutcroppingsLargeSW1.png", x = x + 0.1f, y = yl - 6.0f, order = 2, remapGrey = true });
                i += 3; continue;
            }

            // Inner Cove Join on West (from East-facing wall -> stop >=3 rows above lower lip so ZERO overwrite of lower East nose!)
            if (!openWest && !atW && i == 0 && n >= 3 && ys[1] == yl && ys[2] == yl)
            {
                for (int dc = -1; dc < 3; dc++)
                    for (int dr = 0; dr <= 6; dr++)
                        SetCSmart(sc, x + dc, yl - dr, SH_CLIFFS_GRASS, 19 + dc, 12 + dr);
                int xWall = x - 1;
                for (int ty = yl - 7; ty >= 6 && xWall >= 0 && sc.h1[xWall, ty] && !sc.h1[xWall + 1, ty]; ty--)
                {
                    if (!sc.h1[xWall, ty - 1] || !sc.h1[xWall, ty - 2] || !sc.h1[xWall, ty - 3]) break;
                    int rr = 13 + ((yl - ty) % 3);
                    SetCSmart(sc, xWall,     ty, SH_CLIFFS_GRASS, 4, rr);
                    SetCSmart(sc, xWall + 1, ty, SH_CLIFFS_GRASS, 5, rr);
                }
                sc.props.Add(new Prop { rel = @"04_Rocks_And_Cliffs\wildernessObjectsCliffOutcroppingsLargeSE1.png", x = x - 1.2f, y = yl - 6.0f, order = 2, remapGrey = true });
                i += 3; continue;
            }

            if (i + 6 <= maxAdv && ys[i + 1] == yl && ys[i + 2] == yl - 3 && ys[i + 3] == yl - 3 && ys[i + 4] == yl - 3 && ys[i + 5] == yl - 3)
            {
                for (int dc = 0; dc < 3; dc++)
                    for (int dr = 0; dr <= 6; dr++)
                        SetCSmart(sc, x + dc, yl - dr, SH_CLIFFS_GRASS, 22 + dc, 12 + dr);
                int yl2 = yl - 3;
                for (int dc = 0; dc < 4; dc++)
                {
                    int c = 6 + dc, tx = x + 2 + dc;
                    if (dc >= 1) { SetCSmart(sc, tx, yl2 + 2, SH_CLIFFS_GRASS, c, 15); SetCSmart(sc, tx, yl2 + 1, SH_CLIFFS_GRASS, c, 16); }
                    SetCSmart(sc, tx, yl2, SH_CLIFFS_GRASS, c, 17);
                    for (int r = 18; r <= 21; r++) SetCSmart(sc, tx, yl2 - (r - 17), SH_CLIFFS_GRASS, c, r);
                    if (c >= 8) SetCSmart(sc, tx, yl2 - 5, SH_CLIFFS_GRASS, c, 22);
                }
                if (Hash2(x, yl, 301) % 100 < 55)
                    sc.props.Add(new Prop { rel = @"04_Rocks_And_Cliffs\wildernessObjectsCliffOutcroppingsLargeSW1.png", x = x + 0.1f, y = yl2 - 5.1f, order = 2, remapGrey = true });
                i += 6; continue;
            }

            if (i + 6 <= maxAdv && ys[i + 1] == yl && ys[i + 2] == yl && ys[i + 3] == yl && ys[i + 4] == yl + 3 && ys[i + 5] == yl + 3)
            {
                int ylHi = yl + 3;
                for (int dc = 1; dc < 4; dc++)
                    for (int dr = 0; dr <= 6; dr++)
                        SetCSmart(sc, x + 2 + dc, ylHi - dr, SH_CLIFFS_GRASS, 18 + dc, 12 + dr);
                for (int dc = 0; dc < 4; dc++)
                {
                    int c = 10 + dc, tx = x + dc;
                    if (dc <= 2) { SetCSmart(sc, tx, yl + 2, SH_CLIFFS_GRASS, c, 15); SetCSmart(sc, tx, yl + 1, SH_CLIFFS_GRASS, c, 16); }
                    SetCSmart(sc, tx, yl, SH_CLIFFS_GRASS, c, 17);
                    for (int r = 18; r <= 21; r++) SetCSmart(sc, tx, yl - (r - 17), SH_CLIFFS_GRASS, c, r);
                    if (c <= 11) SetCSmart(sc, tx, yl - 5, SH_CLIFFS_GRASS, c, 22);
                }
                if (Hash2(x, yl, 307) % 100 < 55)
                    sc.props.Add(new Prop { rel = @"04_Rocks_And_Cliffs\wildernessObjectsCliffOutcroppingsLargeSE1.png", x = x + 2.8f, y = yl - 5.1f, order = 2, remapGrey = true });
                i += 6; continue;
            }

            int prevY = (i > 0) ? ys[i - 1] : yl;
            if (prevY == yl + 1 && i + 2 <= maxAdv && ys[i + 1] == yl)
            {
                for (int dc = 0; dc < 2; dc++)
                    for (int r = 16; r <= 22; r++) SetCSmart(sc, x + dc, yl - (r - 17), SH_CLIFFS_GRASS, 8 + dc, r);
                i += 2; continue;
            }
            if (i + 2 <= maxAdv && i + 2 < n && ys[i + 1] == yl && ys[i + 2] == yl + 1)
            {
                for (int dc = 0; dc < 2; dc++)
                    for (int r = 16; r <= 22; r++) SetCSmart(sc, x + dc, yl - (r - 17), SH_CLIFFS_GRASS, 10 + dc, r);
                i += 2; continue;
            }

            int sCol = 2 + (x & 1);
            for (int r = 16; r <= 22; r++) SetCSmart(sc, x, yl - (r - 17), SH_CLIFFS_GRASS, sCol, r);
            i++;
        }
    }

    static void EmitNorth(PanelScene sc, List<int> xs, List<int> ys)
    {
        int n = xs.Count; if (n == 0) return;
        bool atW = (xs[0] == 0), atE = (xs[n - 1] == sc.W - 1);
        bool openWest = !atW && !sc.h1[xs[0] - 1, ys[0]];
        bool openEast = !atE && !sc.h1[xs[n - 1] + 1, ys[n - 1]];
        int maxAdv = openEast ? (n - 4) : (!atE ? (n - 3) : (n - 1));

        int i = 0;
        while (i < n)
        {
            int x = xs[i], yt = ys[i];
            if (i == 0 && openWest && n >= 4 && ys[1] == yt && ys[2] == yt && ys[3] == yt)
            {
                for (int dc = 0; dc < 4; dc++)
                    for (int r = 0; r <= 2; r++) SetNC(sc, x + dc, yt + 1 - r, SH_CLIFFS_GRASS, 6 + dc, r);
                i += 4; continue;
            }
            if (openEast && i == n - 4 && ys[i + 1] == yt && ys[i + 2] == yt && ys[i + 3] == yt)
            {
                for (int dc = 0; dc < 4; dc++)
                    for (int r = 0; r <= 2; r++) SetNC(sc, x + dc, yt + 1 - r, SH_CLIFFS_GRASS, 11 + dc, r);
                i += 4; continue;
            }
            if (!openEast && !atE && i == n - 3 && ys[i + 1] == yt && ys[i + 2] == yt)
            {
                for (int dc = 0; dc < 3; dc++) { SetNC(sc, x + dc, yt + 1, SH_CLIFFS_GRASS, 18 + dc, 3); SetNC(sc, x + dc, yt, SH_CLIFFS_GRASS, 18 + dc, 4); }
                int xWall = x + 3;
                for (int ty = yt + 2; ty < sc.H - 1 && xWall < sc.W && sc.h1[xWall, ty] && !sc.h1[xWall - 1, ty]; ty++)
                {
                    if (sc.L_c0[xWall - 1, ty] != 0) break;
                    int rr = 13 + ((ty - yt) % 3);
                    SetCSmart(sc, xWall - 1, ty, SH_CLIFFS_GRASS, 0, rr);
                    SetCSmart(sc, xWall,     ty, SH_CLIFFS_GRASS, 1, rr);
                }
                i += 3; continue;
            }
            if (!openWest && !atW && i == 0 && n >= 3 && ys[1] == yt && ys[2] == yt)
            {
                for (int dc = 0; dc < 3; dc++) { SetNC(sc, x + dc, yt + 1, SH_CLIFFS_GRASS, 15 + dc, 3); SetNC(sc, x + dc, yt, SH_CLIFFS_GRASS, 15 + dc, 4); }
                int xWall = x - 1;
                for (int ty = yt + 2; ty < sc.H - 1 && xWall >= 0 && sc.h1[xWall, ty] && !sc.h1[xWall + 1, ty]; ty++)
                {
                    if (sc.L_c0[xWall + 1, ty] != 0) break;
                    int rr = 13 + ((ty - yt) % 3);
                    SetCSmart(sc, xWall,     ty, SH_CLIFFS_GRASS, 4, rr);
                    SetCSmart(sc, xWall + 1, ty, SH_CLIFFS_GRASS, 5, rr);
                }
                i += 3; continue;
            }
            if (i + 2 <= maxAdv && i + 2 < n && ys[i + 1] == yt && ys[i + 2] == yt + 1)
            {
                for (int dc = 0; dc < 2; dc++)
                    for (int r = 0; r <= 2; r++) SetNC(sc, x + dc, yt + 2 - r, SH_CLIFFS_GRASS, 8 + dc, r);
                i += 2; continue;
            }
            int prevYT = (i > 0) ? ys[i - 1] : yt;
            if (prevYT == yt + 1 && i + 2 <= maxAdv && ys[i + 1] == yt)
            {
                for (int dc = 0; dc < 2; dc++)
                    for (int r = 0; r <= 2; r++) SetNC(sc, x + dc, yt + 2 - r, SH_CLIFFS_GRASS, 11 + dc, r);
                i += 2; continue;
            }
            int nc = 2 + (x & 1);
            SetNC(sc, x, yt + 1, SH_CLIFFS_GRASS, nc, 0);
            SetNC(sc, x, yt,     SH_CLIFFS_GRASS, nc, 1);
            i++;
        }
    }

    static Bitmap ToGreyRock(Bitmap src)
    {
        var bmp = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
        for (int y = 0; y < src.Height; y++)
            for (int x = 0; x < src.Width; x++)
            {
                var p = src.GetPixel(x, y);
                if (p.A < 16) { bmp.SetPixel(x, y, Color.Transparent); continue; }
                double lum = (0.299 * p.R + 0.587 * p.G + 0.114 * p.B) / 255.0;
                double gLum = Math.Min(1.0, 0.19 + Math.Pow(lum, 0.80) * 0.73);
                bmp.SetPixel(x, y, Color.FromArgb(p.A, Clamp((int)Math.Round(gLum * 236), 45, 220), Clamp((int)Math.Round(gLum * 240), 49, 224), Clamp((int)Math.Round(gLum * 246), 56, 228)));
            }
        return bmp;
    }

    static Bitmap RenderPanel(PanelScene sc, Bitmap sh1, Bitmap sh2, Bitmap sh4, Bitmap chiTham, Func<string, bool, Bitmap> loadProp)
    {
        CompileScene(sc);
        var bmp = new Bitmap(sc.W * 32, sc.H * 32, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            Func<int, Bitmap> GetS = s => s == 1 ? sh1 : (s == 2 ? sh2 : sh4);
            foreach (var lyr in new[] { sc.L_g0, sc.L_gl0, sc.L_gs0, sc.L_c0, sc.L_ch0, sc.L_nc0, sc.L_gl1, sc.L_gs1 })
                for (int y = 0; y < sc.H; y++)
                    for (int x = 0; x < sc.W; x++)
                    {
                        int v = lyr[x, y]; if (v == 0) continue;
                        var sb = GetS((v >> 16) & 0xFF);
                        g.DrawImage(sb, new Rectangle(x * 32, (sc.H - 1 - y) * 32, 32, 32), new Rectangle(((v >> 8) & 0xFF) * 32, (v & 0xFF) * 32, 32, 32), GraphicsUnit.Pixel);
                    }
            sc.props.Sort((a, b) => a.order != b.order ? a.order.CompareTo(b.order) : b.y.CompareTo(a.y));
            foreach (var p in sc.props)
            {
                var pb = loadProp(p.rel, p.remapGrey);
                int px = (int)Math.Round(p.x * 32), py = (int)Math.Round((sc.H - p.y) * 32) - pb.Height;
                g.DrawImage(pb, new Rectangle(px, py, pb.Width, pb.Height));
            }
            if (chiTham != null)
                foreach (var cp in sc.chars)
                    g.DrawImage(chiTham, new Rectangle((int)(cp.X * 32) - 8, (int)((sc.H - cp.Y) * 32) - 64, 48, 64));
        }
        return bmp;
    }

    static void SaveSheet4(string outPath, PanelScene[] panels, Bitmap sh1, Bitmap sh2, Bitmap sh4, Bitmap chiTham, Func<string, bool, Bitmap> loadProp)
    {
        int pw = panels[0].W * 32, ph = panels[0].H * 32, pad = 20, hdr = 46;
        using (var sheet = new Bitmap(pw * 2 + pad * 3, (ph + hdr) * 2 + pad * 3, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(sheet))
        using (var fnt = new Font("Segoe UI", 21, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var bgBr = new SolidBrush(Color.FromArgb(255, 18, 22, 28)))
        using (var barBr = new SolidBrush(Color.FromArgb(255, 28, 36, 48)))
        using (var txtBr = new SolidBrush(Color.FromArgb(255, 236, 246, 214)))
        {
            g.FillRectangle(bgBr, 0, 0, sheet.Width, sheet.Height);
            for (int k = 0; k < 4; k++)
            {
                int col = k % 2, row = k / 2;
                int dx = pad + col * (pw + pad), dy = pad + row * (ph + hdr + pad);
                g.FillRectangle(barBr, dx, dy, pw, hdr - 4);
                g.DrawString(panels[k].title, fnt, txtBr, dx + 14, dy + 9);
                using (var pBmp = RenderPanel(panels[k], sh1, sh2, sh4, chiTham, loadProp))
                    g.DrawImage(pBmp, dx, dy + hdr);
            }
            sheet.Save(outPath, ImageFormat.Png);
            Console.WriteLine("SAVED " + outPath);
        }
    }

    public static void Main()
    {
        string palDir = @"C:\Users\JARVIS\.gemini\antigravity\brain\4ead2f35-c5c4-490e-80e9-ad3b6391e4d3\scratch\compiled_448_v9_master\Pack_ValleyV2_GreyRock";
        string bakDir = @"C:\Users\JARVIS\.gemini\antigravity\brain\4ead2f35-c5c4-490e-80e9-ad3b6391e4d3\scratch\backup_original_01A";
        string u6Dir  = @"C:\Users\JARVIS\.gemini\antigravity\scratch\RenderMap_Unity6\Assets\_Project\Art\Tilesets\Overworld_01A_32px";
        string artDir = @"C:\Users\JARVIS\.gemini\antigravity\brain\4ead2f35-c5c4-490e-80e9-ad3b6391e4d3";

        var cache = new Dictionary<string, Bitmap>();
        Func<string, bool, Bitmap> LoadProp = (r, grey) =>
        {
            string key = r + (grey ? "#G" : "");
            Bitmap cb; if (cache.TryGetValue(key, out cb)) return cb;
            foreach (var dir in new[] { grey ? bakDir : palDir, palDir, bakDir, u6Dir })
            {
                string p = Path.Combine(dir, r);
                if (File.Exists(p)) { var b = new Bitmap(p); cb = grey ? ToGreyRock(b) : b; cache[key] = cb; return cb; }
            }
            cb = new Bitmap(32, 32); cache[key] = cb; return cb;
        };
        var sh1 = LoadProp(@"01_Tiles\wildernessTilesCliffs.png", false);
        var sh2 = LoadProp(@"01_Tiles\wildernessTilesCliffsGrass.png", false);
        var sh4 = LoadProp(@"01_Tiles\wildernessTilesGrass.png", false);
        string ctPath = @"C:\Users\JARVIS\.gemini\antigravity\scratch\RenderMap_Unity6\Assets\_Project\Art\Characters\ChiTham\chi_tham_idle_down_0.png";
        Bitmap chiTham = File.Exists(ctPath) ? new Bitmap(ctPath) : null;

        int PW = 64, PH = 54;

        // =====================================================================
        // SHEET A: 4 SLANTED / DIAGONAL S-CURVED MOUNTAIN ANGLES!
        //    Notice exact 1-col overlap (Col 19 == Col 13 and Col 24 == Col 6)
        //    + Smooth Undulating North Envelope -> ZERO sticks, ZERO 1-tile shift!
        // =====================================================================

        // A1: SW -> NE S-Curved Multi-Lobe Ridge (~40 deg, matching Reference Image 1!)
        var a1 = new PanelScene(PW, PH, "MAU A1: GOC CHEO SW -> NE UON LUON CHIEU SAU (NHU ANH MAU 1)");
        // Seg 1 (NE Headland, x=38..59, yLip=36 -> 33 -> 36)
        PaintLobe(a1, 38, new[] { 0, -3, +3, 0 }, new[] { 4, 8, 6, 4 }, 36, new[] { 0 }, new[] { 22 }, 46);
        // Seg 2 (Mid Rib, x=21..38 -> xE=38 overlaps x=38 by 1 col so Col 13 aligns with Col 19!, yLip=27 -> 24 -> 27, 36-27=9!)
        PaintLobe(a1, 21, new[] { 0, -3, +3, 0 }, new[] { 4, 6, 4, 4 }, 27, new[] { 0 }, new[] { 18 }, 40);
        // Seg 3 (SW Cove & Headland, x=4..21 -> xE=21 overlaps x=21 by 1 col!, yLip=16 -> 13 -> 16 -> 19, 27-19=8!)
        PaintLobe(a1, 4,  new[] { 0, -3, +3, +3, 0 }, new[] { 4, 6, 4, 2, 2 }, 16, new[] { 0 }, new[] { 18 }, 30);
        // Wait: ensure last 4 cols of Seg 3 (18..21) are flat at yLip=18 (27-18=9 exact!):
        a1 = new PanelScene(PW, PH, "MAU A1: GOC CHEO SW -> NE UON LUON CHIEU SAU (NHU ANH MAU 1)");
        PaintLobe(a1, 38, new[] { 0, -3, +3, 0 }, new[] { 4, 8, 6, 4 }, 36, new[] { 0 }, new[] { 22 }, 46);
        PaintLobe(a1, 21, new[] { 0, -3, +3, 0 }, new[] { 4, 6, 4, 4 }, 27, new[] { 0 }, new[] { 18 }, 40);
        PaintLobe(a1, 4,  new[] { 0, -3, +3, 0 }, new[] { 4, 6, 4, 4 }, 18, new[] { 0 }, new[] { 18 }, 30);
        ApplySmoothNorthEnvelope(a1, 4, 59, 24, 45, 5.5, 901);
        AddDirtPatch(a1, 28, 12, 4.8, 3.4, 101);
        AddDirtPatch(a1, 46, 23, 4.8, 3.4, 107);
        a1.chars.Add(new PointF(21f, 11f));

        // A2: NW -> SE S-Curved Promontory + Cove + Recessed Stairs (~40 deg, matching Reference Image 5!)
        var a2 = new PanelScene(PW, PH, "MAU A2: GOC CHEO NW -> SE + MUI DA LOI RUONG BAU & THANG DA (ANH MAU 5)");
        // Seg 1 (NW Stair Headland, x=4..22, yLip=38 on 4..15 -> -3 -> 35 on 16..22)
        PaintLobe(a2, 4,  new[] { 0, -3, 0 },     new[] { 11, 6, 2 },   38, new[] { 0 }, new[] { 19 }, 47);
        // Seg 2 (Jutting Treasure-Chest Promontory! x=22..41 -> starts at 22 overlapping Seg1's x=22 so Col 24 == Col 6!, yLip=26 -> 23 -> 26, 35-26=9!)
        PaintLobe(a2, 22, new[] { 0, -3, +3, 0 }, new[] { 4,  8, 4, 4 }, 26, new[] { 0 }, new[] { 20 }, 39);
        // Seg 3 (SE Sweeping Peninsula, x=41..59 -> overlaps x=41!, yLip=17 -> 14 -> 17, 26-17=9!)
        PaintLobe(a2, 41, new[] { 0, -3, +3, 0 }, new[] { 4,  6, 5, 4 }, 17, new[] { 0 }, new[] { 19 }, 30);
        ApplySmoothNorthEnvelope(a2, 4, 59, 46, 23, 5.0, 919);
        a2.stairs.Add(new Stair { sx = 7, yLip = 38 });
        AddDirtPatch(a2, 8.5f, 30.5f, 4.2, 3.2, 113, false);
        AddDirtPatch(a2, 22, 12, 5.2, 3.6, 119);
        a2.props.Add(new Prop { rel = @"04_Rocks_And_Cliffs\wildernessObjectsRocks01Shadow.png", x = 25.9f, y = 24.9f, order = 1 });
        a2.props.Add(new Prop { rel = @"04_Rocks_And_Cliffs\wildernessObjectsRocks01.png", x = 26f, y = 25f, order = 2, remapGrey = true });
        a2.props.Add(new Prop { rel = @"07_ExtractedOriginalProps\treasure_closed.png", x = 28.5f, y = 23.5f, order = 2 });
        a2.chars.Add(new PointF(8.5f, 31f));

        // A3: Steep NE -> SW Cascading S-Lobe Spine (~50 deg, matching Reference Image 3!)
        // Every lobe has full >=6 col room for curves -> ZERO square notches!
        var a3 = new PanelScene(PW, PH, "MAU A3: GOC CHEO DOC NE -> SW (~50 DO) 4 TANG THUY DA UON LUON (ANH MAU 3)");
        PaintLobe(a3, 43, new[] { 0, -3, 0 },     new[] { 5, 6, 6 },    43, new[] { 0 }, new[] { 17 }, 50); // 43..59 (yLip: 43 -> 40)
        PaintLobe(a3, 30, new[] { 0, -1, +1, 0 }, new[] { 4, 3, 3, 4 }, 34, new[] { 0 }, new[] { 14 }, 44); // 30..43 (overlaps 43! 43-34=9!)
        PaintLobe(a3, 17, new[] { 0, -1, +1, 0 }, new[] { 4, 3, 3, 4 }, 25, new[] { 0 }, new[] { 14 }, 35); // 17..30 (overlaps 30! 34-25=9!)
        PaintLobe(a3, 4,  new[] { 0, -3, 0 },     new[] { 4, 6, 4 },    16, new[] { 0 }, new[] { 14 }, 26); // 4..17  (overlaps 17, ends at 13? Wait: +3 instead: 13 -> 16 so 25-16=9!)
        a3 = new PanelScene(PW, PH, "MAU A3: GOC CHEO DOC NE -> SW (~50 DO) 4 TANG THUY DA UON LUON (ANH MAU 3)");
        PaintLobe(a3, 43, new[] { 0, -3, 0 },     new[] { 5, 6, 6 },    43, new[] { 0 }, new[] { 17 }, 50); // 43..59 (starts 43 at x=43!)
        PaintLobe(a3, 30, new[] { 0, -1, +1, 0 }, new[] { 4, 3, 3, 4 }, 34, new[] { 0 }, new[] { 14 }, 44); // 30..43 (34 -> 33 -> 34 at x=43!)
        PaintLobe(a3, 17, new[] { 0, -1, +1, 0 }, new[] { 4, 3, 3, 4 }, 25, new[] { 0 }, new[] { 14 }, 35); // 17..30 (25 -> 24 -> 25 at x=30!)
        PaintLobe(a3, 4,  new[] { 0, +3, 0 },     new[] { 4, 6, 4 },    13, new[] { 0 }, new[] { 14 }, 26); // 4..17  (13 -> 16 at x=17! 25-16=9!)
        ApplySmoothNorthEnvelope(a3, 4, 59, 18, 49, 4.0, 937);
        AddDirtPatch(a3, 44, 18, 5.0, 3.6, 127);
        AddDirtPatch(a3, 52, 29, 4.5, 3.4, 131);
        a3.chars.Add(new PointF(35f, 18f));

        // A4: Steep NW -> SE Cascading S-Lobe Spine (~50 deg mirror!)
        var a4 = new PanelScene(PW, PH, "MAU A4: GOC CHEO DOC NW -> SE (~50 DO) 4 TANG THUY DA UON LUON");
        PaintLobe(a4, 4,  new[] { 0, -3, 0 },     new[] { 6, 6, 5 },    43, new[] { 0 }, new[] { 17 }, 50); // 4..20  (43 -> 40 at x=20!)
        PaintLobe(a4, 20, new[] { 0, -1, +1, 0 }, new[] { 4, 3, 3, 4 }, 31, new[] { 0 }, new[] { 14 }, 42); // 20..33 (overlaps 20! 40-31=9!)
        PaintLobe(a4, 33, new[] { 0, -1, +1, 0 }, new[] { 4, 3, 3, 4 }, 22, new[] { 0 }, new[] { 14 }, 33); // 33..46 (overlaps 33! 31-22=9!)
        PaintLobe(a4, 46, new[] { 0, -3, 0 },     new[] { 4, 6, 4 },    16, new[] { 0 }, new[] { 14 }, 25); // 46..59 (overlaps 46? Set start 13! 22-13=9!)
        a4 = new PanelScene(PW, PH, "MAU A4: GOC CHEO DOC NW -> SE (~50 DO) 4 TANG THUY DA UON LUON");
        PaintLobe(a4, 4,  new[] { 0, -3, 0 },     new[] { 6, 6, 5 },    43, new[] { 0 }, new[] { 17 }, 50); // 4..20  (ends 40 at x=20)
        PaintLobe(a4, 20, new[] { 0, -1, +1, 0 }, new[] { 4, 3, 3, 4 }, 31, new[] { 0 }, new[] { 14 }, 43); // 20..33 (31 at x=20, 31 at x=33)
        PaintLobe(a4, 33, new[] { 0, -1, +1, 0 }, new[] { 4, 3, 3, 4 }, 22, new[] { 0 }, new[] { 14 }, 34); // 33..46 (22 at x=33, 22 at x=46)
        PaintLobe(a4, 46, new[] { 0, -1, +1, 0 }, new[] { 4, 3, 3, 4 }, 13, new[] { 0 }, new[] { 14 }, 25); // 46..59 (13 at x=46! 22-13=9!)
        ApplySmoothNorthEnvelope(a4, 4, 59, 49, 18, 4.5, 941);
        AddDirtPatch(a4, 18, 18, 5.0, 3.6, 137);
        AddDirtPatch(a4, 10, 29, 4.5, 3.4, 149);
        a4.chars.Add(new PointF(28f, 18f));

        SaveSheet4(Path.Combine(artDir, "V10_CLIFF_SET_A_4SlantedAngles_1to1.png"), new[] { a1, a2, a3, a4 }, sh1, sh2, sh4, chiTham, LoadProp);

        // =====================================================================
        // SHEET B: LEFT/RIGHT N->S WALLS, HORSESHOE CANYON & MULTI-LOBE ISLAND!
        // =====================================================================
        // B1: Left Side Wall (North -> South East-Facing S-Wave, matching Reference Image 2 & ShadyGlen Top-Left!)
        var b1 = new PanelScene(PW, PH, "MAU B1: VACH BEN TRAI (N -> S NHIN SANG PHAI) UON LUON LIEN TUC (ANH MAU 2)");
        PaintLobe(b1, 0, new[] { 0, -3, +3, 0 }, new[] { 14, 8, 8, 9 }, 45, new[] { 0 }, new[] { 39 }, 53);
        PaintLobe(b1, 0, new[] { 0, +3, -3, 0 }, new[] { 8,  6, 6, 8 }, 36, new[] { 0 }, new[] { 28 }, 48);
        PaintLobe(b1, 0, new[] { 0, -3, +3, 0 }, new[] { 14, 8, 8, 9 }, 27, new[] { 0 }, new[] { 39 }, 34, 0, 27, 39);
        PaintLobe(b1, 0, new[] { 0, +3, -3, 0 }, new[] { 8,  6, 6, 7 }, 18, new[] { 0 }, new[] { 27 }, 30);
        PaintLobe(b1, 0, new[] { 0, -3, +3, 0 }, new[] { 12, 8, 6, 9 }, 9,  new[] { 0 }, new[] { 35 }, 16, 0, 26, 21);
        AddDirtPatch(b1, 48, 34, 5.2, 3.8, 151);
        AddDirtPatch(b1, 46, 16, 5.0, 3.6, 157);
        b1.chars.Add(new PointF(40f, 22f));

        // B2: Right Side Wall (North -> South West-Facing S-Wave, matching Reference Image 4!)
        var b2 = new PanelScene(PW, PH, "MAU B2: VACH BEN PHAI (N -> S NHIN SANG TRAI) UON LUON LIEN TUC (ANH MAU 4)");
        PaintLobe(b2, 25, new[] { 0, -3, +3, 0 }, new[] { 9, 8, 8, 14 }, 45, new[] { 0 }, new[] { 39 }, 53);
        PaintLobe(b2, 36, new[] { 0, -3, +3, 0 }, new[] { 8, 6, 6, 8 },  36, new[] { 0 }, new[] { 28 }, 48);
        PaintLobe(b2, 24, new[] { 0, +3, -3, 0 }, new[] { 9, 8, 8, 15 }, 27, new[] { 0 }, new[] { 40 }, 34, 36, 63, 39);
        PaintLobe(b2, 37, new[] { 0, -3, +3, 0 }, new[] { 7, 6, 6, 8 },  18, new[] { 0 }, new[] { 27 }, 30);
        PaintLobe(b2, 27, new[] { 0, -3, +3, 0 }, new[] { 9, 6, 8, 14 }, 9,  new[] { 0 }, new[] { 37 }, 16, 37, 63, 21);
        AddDirtPatch(b2, 14, 34, 5.2, 3.8, 163);
        AddDirtPatch(b2, 16, 16, 5.0, 3.6, 167);
        b2.chars.Add(new PointF(22f, 22f));

        // B3: 180-Degree Horseshoe Canyon Amphitheater (Flawless U-Canyon with Cascading Multi-Lobe Wings!)
        var b3 = new PanelScene(PW, PH, "MAU B3: VACH VONG CUNG HEM NUI CHU U (180 DO) + 2 CANH THUY DA & THANG HOM");
        // Upper horseshoe arch (x=4..59: 35 on 4..20 -> +3 -> 38 -> +3 -> 41(stairs!) -> -3 -> 38 -> -3 -> 35 on 43..59!)
        PaintLobe(b3, 4,
            new[] { 0, +3, +3, 0, -3, -3, 0 },
            new[] { 13, 6, 6,  8, 6,  6,  11 }, 35,
            new[] { 0, +1, +1, +1, +1, -1, 0, +1, -1, -1, -1, -1, 0 },
            new[] { 5, 4,  4,  4,  5,  4,  6, 4,  4,  4,  4,  4,  4 }, 44);
        // Left cascading canyon wing (x=4..20 -> overlaps x=20 of arch! 35-26=9!, then x=4..14 -> 26-17=9? Wait: keep 2 clean tiers: 35 -> 26 -> 17 with x=4..20 then x=4..13? No: let Left Wing jut INWARD at x=4..20, yLip=26 -> 23 -> 26, and outer tip x=4..12? No: keep x=4..20 single lush lobe at yLip=26 -> 23 -> 26, and smooth West flank!)
        PaintLobe(b3, 4,  new[] { 0, -3, +3, 0 }, new[] { 4, 6, 3, 4 }, 26, new[] { 0 }, new[] { 17 }, 38); // wait: +3 needs 6 cols! Use 4,6,3 -> -1/+1 instead!
        b3 = new PanelScene(PW, PH, "MAU B3: VACH VONG CUNG HEM NUI CHU U (180 DO) + 2 CANH THUY DA & THANG HOM");
        PaintLobe(b3, 4,
            new[] { 0, +3, +3, 0, -3, -3, 0 },
            new[] { 13, 6, 6,  8, 6,  6,  11 }, 35,
            new[] { 0, +1, +1, +1, +1, -1, 0, +1, -1, -1, -1, -1, 0 },
            new[] { 5, 4,  4,  4,  5,  4,  6, 4,  4,  4,  4,  4,  4 }, 44);
        // Left Wing (x=4..20, overlaps x=20 where arch is 35! 35-26=9!):
        PaintLobe(b3, 4,  new[] { 0, -3, 0 },     new[] { 5, 6, 6 },    26, new[] { 0 }, new[] { 17 }, 38); // 26 on 4..10 -> 23 on 11..20? Wait: 35-23=12 -> 3-row cheek! Even better: +3: 23 on 4..9 -> 26 on 10..20 (35-26=9)!
        b3 = new PanelScene(PW, PH, "MAU B3: VACH VONG CUNG HEM NUI CHU U (180 DO) + 2 CANH THUY DA & THANG HOM");
        PaintLobe(b3, 4,
            new[] { 0, +3, +3, 0, -3, -3, 0 },
            new[] { 13, 6, 6,  8, 6,  6,  11 }, 35,
            new[] { 0, +1, +1, +1, +1, -1, 0, +1, -1, -1, -1, -1, 0 },
            new[] { 5, 4,  4,  4,  5,  4,  6, 4,  4,  4,  4,  4,  4 }, 44);
        // Left Wing (x=4..20: yLip rises 20 -> 23 -> 26 at x=16..20, meeting arch 35 at x=20 -> 35-26=9 exact!):
        PaintLobe(b3, 4,  new[] { 0, +3, +3, 0 }, new[] { 4, 6, 3, 4 }, 20, new[] { 0 }, new[] { 17 }, 38);
        // Wait: 2 +3 steps need 6+6=12 cols: 4 + 6 + 7 = 17 cols (x=4..20)! Let's use { 0, +3, +3 } with { 5, 6, 6 } = 17 cols -> 20(5) -> 23(6) -> 26(6: 4 at 23 + 2 at 26? Need 4 flat at end: { 4, 6, 7 } = 17 cols -> 4 at 20, 6 (+3 -> 4 at 20..23? No: d=+3 puts 4 at old cy and len-4 at cy+3!).
        // Check PaintLobe d=+3: k<4 -> cy, k>=4 -> cy+3! So for 1 step +3 ending with >=4 cols at cy+3, len >= 8!
        // With 17 cols (x=4..20): { 0, +3, +1, 0 } with { 4, 8, 2, 3 } -> 4 at 22, then +3 (4 at 22 + 4 at 25), then +1 (3 at 26 -> x=16..20 has 5 cols at 26!! 35-26=9!!):
        b3 = new PanelScene(PW, PH, "MAU B3: VACH VONG CUNG HEM NUI CHU U (180 DO) + 2 CANH THUY DA & THANG HOM");
        PaintLobe(b3, 4,
            new[] { 0, +3, +3, 0, -3, -3, 0 },
            new[] { 13, 6, 6,  8, 6,  6,  11 }, 35,
            new[] { 0, +1, +1, +1, +1, -1, 0, +1, -1, -1, -1, -1, 0 },
            new[] { 5, 4,  4,  4,  5,  4,  6, 4,  4,  4,  4,  4,  4 }, 44);
        PaintLobe(b3, 4,  new[] { 0, +3, +1, 0 }, new[] { 2, 8, 3, 4 }, 22, new[] { 0 }, new[] { 17 }, 38);
        // Exact mirror on Right Wing: 5 cols at 26 (x=43..47), -1 -> 25 (x=48..50), -3 -> 2 cols at 25 + 6 cols at 22 (x=51..59)!
        PaintLobe(b3, 43, new[] { 0, -1, -3, 0 }, new[] { 5, 3, 6, 3 }, 26, new[] { 0 }, new[] { 17 }, 38);
        b3.stairs.Add(new Stair { sx = 28, yLip = 41 });
        AddDirtPatch(b3, 29.5f, 33f, 4.4, 3.2, 173, false);
        AddDirtPatch(b3, 31, 16, 5.2, 3.6, 179);
        b3.chars.Add(new PointF(29.5f, 34f));

        // B4: Organic Multi-Lobe Free-Standing Highland Island / Mesa (Asymmetric Twin-Lobe Crown — ZERO triangle!)
        var b4 = new PanelScene(PW, PH, "MAU B4: CAO NGUYEN / DAO NUI DA THUY TU DO (LOI LOM CA 4 PHIA)");
        PaintLobe(b4, 6,
            new[] { 0, -3, -3, 0, +3, -3, +3, 0 },
            new[] { 5, 6,  6,  9, 8,  6,  8,  5 }, 24, // 53 cols (x=6..58), both -3 & +3 have full room!
            new[] { 0, +1, +1, +1, +1, -1, -1, 0, +1, +1, +1, -1, -1, -1, -1, 0 },
            new[] { 5, 3,  3,  3,  4,  3,  3,  4, 3,  3,  4,  3,  3,  3,  2,  4 }, 30); // Asymmetric twin-knoll + concave saddle bay!
        b4.stairs.Add(new Stair { sx = 21, yLip = 18 });
        AddDirtPatch(b4, 22.5f, 10f, 4.6, 3.0, 181, false);
        AddDirtPatch(b4, 44, 11, 4.8, 3.2, 191);
        b4.chars.Add(new PointF(22.5f, 11f));

        SaveSheet4(Path.Combine(artDir, "V10_CLIFF_SET_B_SideWalls_And_Canyons_1to1.png"), new[] { b1, b2, b3, b4 }, sh1, sh2, sh4, chiTham, LoadProp);
    }
}
