using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

public static class Program
{
    static readonly string Pack01ADir   = @"C:\Users\JARVIS\.gemini\antigravity\scratch\RenderMap_Unity6\Assets\_Project\Art\Tilesets\Overworld_01A_32px";
    static readonly string CompiledDir  = @"C:\Users\JARVIS\.gemini\antigravity\brain\4ead2f35-c5c4-490e-80e9-ad3b6391e4d3\scratch\compiled_448_v6";
    static readonly string DstUnityProj = @"C:\Users\JARVIS\.gemini\antigravity\brain\4ead2f35-c5c4-490e-80e9-ad3b6391e4d3\scratch\Unity6_PatchPreview";

    static Color RGB(int r, int g, int b) { return Color.FromArgb(255, Clamp(r, 0, 255), Clamp(g, 0, 255), Clamp(b, 0, 255)); }
    static Color Hex(int hex) { return Color.FromArgb(255, (hex >> 16) & 0xFF, (hex >> 8) & 0xFF, hex & 0xFF); }
    static int Clamp(int v, int lo, int hi) { return v < lo ? lo : (v > hi ? hi : v); }

    static Color Lerp(Color a, Color b, double t)
    {
        if (t < 0) t = 0; if (t > 1) t = 1;
        return Color.FromArgb(255,
            (int)Math.Round(a.R + (b.R - a.R) * t),
            (int)Math.Round(a.G + (b.G - a.G) * t),
            (int)Math.Round(a.B + (b.B - a.B) * t));
    }

    static int Hash2(int x, int y, int seed)
    {
        unchecked
        {
            int n = x * 374761393 + y * 668265263 + seed * 1442695041;
            n = (n ^ (n >> 13)) * 1274126177;
            return Math.Abs(n ^ (n >> 16));
        }
    }

    // Periodic wrap noise on period P (guarantees 100% seamless tiling across every 32x32 edge!)
    static double PNoise(double x, double y, int px, int py, int seed)
    {
        int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
        double fx = x - x0, fy = y - y0;
        double ux = fx * fx * (3.0 - 2.0 * fx), uy = fy * fy * (3.0 - 2.0 * fy);
        int ix0 = ((x0 % px) + px) % px, ix1 = (ix0 + 1) % px;
        int iy0 = ((y0 % py) + py) % py, iy1 = (iy0 + 1) % py;
        double h00 = (Hash2(ix0, iy0, seed) & 0xFFFF) / 65535.0;
        double h10 = (Hash2(ix1, iy0, seed) & 0xFFFF) / 65535.0;
        double h01 = (Hash2(ix0, iy1, seed) & 0xFFFF) / 65535.0;
        double h11 = (Hash2(ix1, iy1, seed) & 0xFFFF) / 65535.0;
        return (h00 * (1 - ux) + h10 * ux) * (1 - uy) + (h01 * (1 - ux) + h11 * ux) * uy;
    }

    // Approved Granite Grey Rock Swap (ZERO dirt keys here — dirt pixels are painted with full custom Valley textures!)
    static readonly Dictionary<int, int> GreyRockSwap = new Dictionary<int, int> {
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

    static bool IsOriginalDirtKey(int rgb)
    {
        return rgb == ((188 << 16) | (168 << 8) | 140)  // #BCA88C
            || rgb == ((162 << 16) | (141 << 8) | 115)  // #A28D73
            || rgb == ((136 << 16) | (116 << 8) |  94); // #88745E
    }

    static bool IsSharedWarmDirtPebbleKey(int rgb)
    {
        return rgb == ((188 << 16) | (179 << 8) | 164)  // #BCB3A4
            || rgb == ((190 << 16) | (180 << 8) | 163)  // #BEB4A3
            || rgb == ((152 << 16) | (142 << 8) | 132)  // #988E84
            || rgb == ((201 << 16) | (191 << 8) | 174)  // #C9BFAE
            || rgb == ((166 << 16) | (156 << 8) | 142)  // #A69C8E
            || rgb == ((211 << 16) | (201 << 8) | 182)  // #D3C9B6
            || rgb == ((213 << 16) | (203 << 8) | 184)  // #D5CBB8
            || rgb == ((223 << 16) | (214 << 8) | 197)  // #DFD6C5
            || rgb == ((136 << 16) | (128 << 8) | 124); // #88807C
    }

    static bool IsDarkCliffRockKey(int rgb)
    {
        return rgb == (( 19 << 16) | ( 25 << 8) |  50)  // #131932
            || rgb == (( 28 << 16) | ( 33 << 8) |  59)  // #1C213B
            || rgb == (( 35 << 16) | ( 39 << 8) |  64)  // #232740
            || rgb == (( 42 << 16) | ( 45 << 8) |  70)  // #2A2D46
            || rgb == (( 60 << 16) | ( 60 << 8) |  82)  // #3C3C52
            || rgb == (( 73 << 16) | ( 72 << 8) |  93)  // #49485D
            || rgb == (( 74 << 16) | ( 78 << 8) | 106)  // #4A4E6A
            || rgb == (( 82 << 16) | ( 79 << 8) |  97)  // #524F61
            || rgb == (( 90 << 16) | ( 87 << 8) | 103)  // #5A5767
            || rgb == (( 96 << 16) | ( 91 << 8) | 106); // #605B6A
    }

    // =========================================================================
    // SYNTHESIZE 4 SEAMLESS 64x64 (2x2 TILE) VALLEY DIRT TEXTURES!
    // Exact Valley Brown-Gold Palette from user reference chart:
    //   cHi   = #BE811D (warm golden highlight)
    //   cBase = #B67A29 (main golden-brown Valley base)
    //   cMid  = #B27028 (warm ochre-brown grain)
    //   cDark = #9E6313 (deep earth shadow / dimple)
    //   cPeb1 = #CB8724 / #D49635 (sunlit pebble highlight)
    // EVERY 32x32 quadrant wraps seamlessly on 32px borders AND varies subtly in interior!
    // =========================================================================
    static Color[,] BuildValleyDirt64(int mode)
    {
        var tex = new Color[64, 64];
        Color cHi   = Hex(0xBE811D);
        Color cBase = Hex(0xB67A29);
        Color cMid  = Hex(0xB27028);
        Color cDark = Hex(0x9E6313);
        Color cSoft = Hex(0xA96E21);
        Color cLit  = Hex(0xC6892B);
        Color cPebH = Hex(0xD49836);
        Color cPebM = Hex(0xCB8724);

        // Seamless 32px-periodic base field (identical borders at x%32==0/31 and y%32==0/31 so random 2x2 hash tiles NEVER show seams!)
        // Plus interior-weighted quadrant variation (0 on border, 1 in tile interior) so the 4 tiles look hand-varied!
        Func<int, int, double> InteriorWeight = (lx, ly) =>
        {
            int dx = Math.Min(lx, 31 - lx), dy = Math.Min(ly, 31 - ly);
            int d = Math.Min(dx, dy);
            if (d <= 2) return 0.0;
            if (d >= 7) return 1.0;
            return (d - 2) / 5.0;
        };

        if (mode == 0)
        {
            // -----------------------------------------------------------------
            // V0: EXACT VALLEY ORIGINAL (16x16 chunky pixels scaled 2x -> 32x32)
            // Faithful to user's Valley Phần 1B & Phần 3 ("Trên nền Đất nâu Valley")!
            // -----------------------------------------------------------------
            for (int cy = 0; cy < 32; cy++)
                for (int cx = 0; cx < 32; cx++)
                {
                    int qx = cx / 16, qy = cy / 16;
                    int lx = cx % 16, ly = cy % 16;
                    double w = InteriorWeight(lx * 2 + 1, ly * 2 + 1);
                    // 16px-periodic soft base + subtle interior variation
                    double nBase = PNoise(lx * 0.25, ly * 0.25, 4, 4, 101) * 0.6 + PNoise(lx * 0.5, ly * 0.5, 8, 8, 107) * 0.4;
                    double nVar  = PNoise(cx * 0.375, cy * 0.375, 12, 12, 131);
                    double v = nBase * (1.0 - w * 0.45) + nVar * (w * 0.45);
                    int h = Hash2(cx, cy, 211) % 100;

                    Color col = cBase;
                    if (v > 0.64) col = cHi;
                    else if (v < 0.34) col = cMid;
                    // Authentic Valley ultra-clean sparse 2x2 grain (matches Phần 1B & Phần 3 right side!)
                    if (w > 0.45 && h < 2) col = cDark;
                    else if (w > 0.45 && h >= 2 && h < 7) col = cHi;
                    else if (w > 0.45 && h >= 7 && h < 12) col = cMid;

                    tex[cx * 2,     cy * 2]     = col;
                    tex[cx * 2 + 1, cy * 2]     = col;
                    tex[cx * 2,     cy * 2 + 1] = col;
                    tex[cx * 2 + 1, cy * 2 + 1] = col;
                }
            // Sparse authentic Valley 2x2-pixel smooth pebbles (different spot in each quadrant, strictly interior!)
            int[,] peb = { { 6, 5 }, { 22, 10 }, { 10, 23 }, { 25, 25 }, { 11, 11 }, { 26, 4 } };
            for (int k = 0; k < peb.GetLength(0); k++)
            {
                int px = peb[k, 0] * 2, py = peb[k, 1] * 2;
                // 4x2 Valley pebble (lit golden top + soft shadow bottom)
                for (int dx = 0; dx < 4; dx++) { tex[px + dx, py] = (dx < 2 ? cPebM : cHi); tex[px + dx, py + 1] = (dx < 2 ? cPebM : cHi); }
                for (int dx = 0; dx < 4; dx++) { tex[px + dx, py + 2] = cDark; tex[px + dx, py + 3] = cDark; }
            }
        }
        else if (mode == 1)
        {
            // -----------------------------------------------------------------
            // V1: SILKY FINE LOAM (32x32 Native HD — Ultra-clean, velvety smooth, restful!)
            // Exact Valley palette upgraded to silky fine 32px micro-loam with soft sunlit swells & minimal noise!
            // -----------------------------------------------------------------
            Color cSoftBase = Lerp(cBase, cHi, 0.35);
            Color cSoftMid  = Lerp(cBase, cMid, 0.55);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    int lx = x % 32, ly = y % 32;
                    double w = InteriorWeight(lx, ly);
                    // Broad, silky horizontally-brushed packed loam swells (100% 32px-periodic on borders!)
                    double f0 = PNoise(lx * 0.125, ly * 0.25, 4, 8, 307) * 0.65
                              + PNoise(lx * 0.25,  ly * 0.50, 8, 16, 313) * 0.35;
                    double f1 = PNoise(x * 0.125, y * 0.25, 8, 16, 347) * 0.65
                              + PNoise(x * 0.25,  y * 0.50, 16, 32, 353) * 0.35;
                    double v = f0 * (1.0 - w * 0.50) + f1 * (w * 0.50);

                    Color col;
                    if (v > 0.70) col = cLit;
                    else if (v > 0.54) col = cSoftBase;
                    else if (v > 0.36) col = cBase;
                    else col = cSoftMid;

                    // Ultra-delicate 1px sunlit fine-sand micro-sparkle (only ~0.5%!)
                    int h = Hash2(x, y, 367) % 240;
                    if (w > 0.45 && h == 0) col = cPebH;
                    else if (w > 0.45 && h == 1) col = cSoft;
                    tex[x, y] = col;
                }
        }
        else if (mode == 2)
        {
            // -----------------------------------------------------------------
            // V2: SCULPTED PEBBLE TRAIL (32x32 Native HD — Rich tactile trail with crisp rounded pebbles & dappled earth!)
            // Exact Valley palette with clearly readable hand-drawn golden-ochre pebbles + worn trail patches!
            // -----------------------------------------------------------------
            Color cBrightPeb = Hex(0xDCA03E);
            Color cDeepShad  = Hex(0x8D5411);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    int lx = x % 32, ly = y % 32;
                    double w = InteriorWeight(lx, ly);
                    double c0 = PNoise(lx * 0.125, ly * 0.125, 4, 4, 503) * 0.55
                              + PNoise(lx * 0.25,  ly * 0.25,  8, 8, 509) * 0.30
                              + PNoise(lx * 0.50,  ly * 0.50, 16, 16, 521) * 0.15;
                    double c1 = PNoise(x * 0.125, y * 0.125, 8, 8, 541) * 0.60
                              + PNoise(x * 0.375, y * 0.375, 24, 24, 547) * 0.40;
                    double v = c0 * (1.0 - w * 0.55) + c1 * (w * 0.55);

                    Color col;
                    if (v > 0.64) col = cHi;
                    else if (v > 0.44) col = cBase;
                    else if (v > 0.28) col = cMid;
                    else col = cSoft;

                    int h = Hash2(x, y, 563) % 100;
                    if (w > 0.25 && h < 2) col = cDark;
                    else if (w > 0.25 && h >= 2 && h < 6) col = cLit;
                    tex[x, y] = col;
                }
            // Crisp hand-pixelated 32px native rounded trail pebbles (5x3, 4x3, 2x2) with bright golden caps & cast shadow!
            Action<int, int, int> DrawPebble = (px, py, sz) =>
            {
                if (sz == 2)
                {
                    // 5x3 hand-sculpted smooth trail stone
                    tex[px + 1, py]     = cBrightPeb; tex[px + 2, py]     = cBrightPeb; tex[px + 3, py]     = cPebM;
                    tex[px,     py + 1] = cPebM;      tex[px + 1, py + 1] = cPebH;      tex[px + 2, py + 1] = cLit;  tex[px + 3, py + 1] = cHi;   tex[px + 4, py + 1] = cSoft;
                    tex[px + 1, py + 2] = cDeepShad;  tex[px + 2, py + 2] = cDeepShad;  tex[px + 3, py + 2] = cDark;
                }
                else if (sz == 1)
                {
                    // 3x2 medium golden pebble
                    tex[px,     py]     = cBrightPeb; tex[px + 1, py]     = cPebH; tex[px + 2, py]     = cHi;
                    tex[px,     py + 1] = cDark;      tex[px + 1, py + 1] = cDeepShad; tex[px + 2, py + 1] = cSoft;
                }
                else
                {
                    // 2x2 crisp tiny pebble
                    tex[px, py]     = cBrightPeb; tex[px + 1, py]     = cLit;
                    tex[px, py + 1] = cDark;      tex[px + 1, py + 1] = cSoft;
                }
            };
            // Organic non-repeating scatter across all 4 quadrants!
            DrawPebble(8,  9,  2); DrawPebble(21, 16, 1); DrawPebble(13, 23, 0); DrawPebble(24, 7,  0);
            DrawPebble(44, 12, 2); DrawPebble(38, 22, 1); DrawPebble(53, 8,  0); DrawPebble(49, 24, 0);
            DrawPebble(17, 42, 2); DrawPebble(8,  52, 1); DrawPebble(24, 51, 0); DrawPebble(11, 39, 0);
            DrawPebble(40, 48, 2); DrawPebble(52, 40, 1); DrawPebble(47, 56, 0); DrawPebble(38, 39, 0);
        }
        else
        {
            // -----------------------------------------------------------------
            // V3: PAINTERLY SCULPTED EARTH BRUSHWORK (32x32 Handcraft — Sea of Stars / Forge of the Fae style!)
            // Exact Valley palette with sculpted overlapping rounded packed-earth cushions & sunlit top rims!
            // -----------------------------------------------------------------
            Color cRimLit   = Hex(0xCF9232);
            Color cCrease   = Hex(0x975D13);
            double[,] cx = new double[4, 4], cy = new double[4, 4];
            for (int gy = 0; gy < 4; gy++)
                for (int gx = 0; gx < 4; gx++)
                {
                    cx[gx, gy] = gx * 8.0 + 1.5 + ((Hash2(gx, gy, 701) & 0xFF) / 255.0) * 5.0;
                    cy[gx, gy] = gy * 8.0 + 1.5 + ((Hash2(gx, gy, 709) & 0xFF) / 255.0) * 5.0;
                }
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    int lx = x % 32, ly = y % 32;
                    double w = InteriorWeight(lx, ly);
                    double wx = lx + (PNoise(lx * 0.25, ly * 0.25, 8, 8, 727) - 0.5) * 2.4;
                    double wy = ly + (PNoise(lx * 0.25, ly * 0.25, 8, 8, 733) - 0.5) * 2.4;

                    double d1 = 999, d2 = 999, bestDy = 0;
                    for (int gy = 0; gy < 4; gy++)
                        for (int gx = 0; gx < 4; gx++)
                        {
                            double dx = wx - cx[gx, gy]; if (dx > 16) dx -= 32; if (dx < -16) dx += 32;
                            double dy = wy - cy[gx, gy]; if (dy > 16) dy -= 32; if (dy < -16) dy += 32;
                            double d = Math.Sqrt((dx * 0.78) * (dx * 0.78) + (dy * 1.18) * (dy * 1.18));
                            if (d < d1) { d2 = d1; d1 = d; bestDy = dy; }
                            else if (d < d2) { d2 = d; }
                        }
                    double ridge = d2 - d1;
                    double macro = PNoise(x * 0.125, y * 0.125, 8, 8, 751) * w + PNoise(lx * 0.125, ly * 0.125, 4, 4, 757) * (1 - w);

                    Color col;
                    if (ridge < 0.75 && bestDy > 0.25)
                        col = (ridge < 0.40) ? cCrease : cSoft;    // Crisp painterly underside contour!
                    else if (ridge < 1.30 && bestDy < -0.45)
                        col = (macro > 0.45) ? cRimLit : cLit;     // Sunlit upper crescent on every sculpted earth cushion!
                    else if (macro > 0.60)
                        col = cHi;
                    else if (macro < 0.34)
                        col = cMid;
                    else
                        col = cBase;

                    tex[x, y] = col;
                }
            int[,] spots = { { 11, 14 }, { 45, 10 }, { 19, 46 }, { 50, 51 }, { 23, 21 }, { 38, 23 }, { 10, 52 }, { 44, 39 } };
            for (int k = 0; k < spots.GetLength(0); k++)
            {
                int sx = spots[k, 0], sy = spots[k, 1];
                tex[sx, sy] = cPebH; tex[sx + 1, sy] = cPebM;
                tex[sx, sy + 1] = cLit; tex[sx + 1, sy + 1] = cCrease;
            }
        }
        return tex;
    }

    // Apply Granite Grey rock swap + paint custom seamless 64x64 Valley dirt into ALL dirt pixels (with subtle 1px rock contact AO!)
    static void BuildRemappedSheet(string src, string dst, Color[,] dirt64)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(dst));
        using (var raw = new Bitmap(src))
        using (var bmp = new Bitmap(raw.Width, raw.Height, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(bmp)) { g.CompositingMode = CompositingMode.SourceCopy; g.DrawImage(raw, 0, 0, raw.Width, raw.Height); }
            int W = bmp.Width, H = bmp.Height;
            var bd = bmp.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            int stride = Math.Abs(bd.Stride);
            byte[] px = new byte[stride * H];
            System.Runtime.InteropServices.Marshal.Copy(bd.Scan0, px, 0, px.Length);

            // Pass 1A: Identify core dirt pixels, shared warm pebble pixels, and dark cliff rock pixels
            bool[] isDirt = new bool[W * H];
            bool[] isSharedWarm = new bool[W * H];
            bool[] isDarkRock = new bool[W * H];
            bool[] isOpaque = new bool[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int o = y * stride + x * 4;
                    if (px[o + 3] < 20) continue;
                    int idx = y * W + x;
                    isOpaque[idx] = true;
                    int rgb = (px[o + 2] << 16) | (px[o + 1] << 8) | px[o];
                    if (IsOriginalDirtKey(rgb)) isDirt[idx] = true;
                    else if (IsSharedWarmDirtPebbleKey(rgb)) isSharedWarm[idx] = true;
                    else if (IsDarkCliffRockKey(rgb)) isDarkRock[idx] = true;
                }

            // Pass 1B (2 iterations): Absorb ALL warm-tan dirt pebble highlights (#BCB3A4, #988E84, #C9BFAE, etc.) that sit inside dirt (NOT adjacent to dark cliff rocks!)
            for (int pass = 0; pass < 3; pass++)
            {
                bool[] addDirt = new bool[W * H];
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int idx = y * W + x;
                        if (!isSharedWarm[idx] || isDirt[idx]) continue;
                        int tx0 = (x / 32) * 32, ty0 = (y / 32) * 32;
                        int adjDirt = 0, adjDarkRock = 0;
                        for (int dy = -2; dy <= 2; dy++)
                            for (int dx = -2; dx <= 2; dx++)
                            {
                                int nx = x + dx, ny = y + dy;
                                if (nx < tx0 || nx >= tx0 + 32 || ny < ty0 || ny >= ty0 + 32) continue;
                                int ni = ny * W + nx;
                                if (isDirt[ni] && Math.Abs(dx) <= 1 && Math.Abs(dy) <= 1) adjDirt++;
                                if (isDarkRock[ni]) adjDarkRock++;
                            }
                        if (adjDirt >= 1 && adjDarkRock == 0) addDirt[idx] = true;
                    }
                for (int i = 0; i < W * H; i++) if (addDirt[i]) isDirt[i] = true;
            }

            bool[] isNonDirtOpaque = new bool[W * H];
            for (int i = 0; i < W * H; i++) isNonDirtOpaque[i] = isOpaque[i] && !isDirt[i];

            // Pass 2: Remap rock -> Granite Grey, and replace EVERY dirt pixel (100% including warm dirt highlights — ZERO white specks!) with custom seamless 64x64 Valley texture!
            Color cAO = Hex(0x955B12);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int o = y * stride + x * 4;
                    if (px[o + 3] < 20) continue;
                    if (isDirt[y * W + x])
                    {
                        Color dc = dirt64[x & 63, y & 63];
                        // Check 1px adjacency to opaque rock/cliff edge (stay inside same 32x32 tile!) for grounded contact shadow
                        int tx0 = (x / 32) * 32, ty0 = (y / 32) * 32;
                        bool adjRock = false;
                        for (int dy = -1; dy <= 1 && !adjRock; dy++)
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int nx = x + dx, ny = y + dy;
                                if (nx >= tx0 && nx < tx0 + 32 && ny >= ty0 && ny < ty0 + 32 && isNonDirtOpaque[ny * W + nx])
                                    adjRock = true;
                            }
                        if (adjRock) dc = Lerp(dc, cAO, 0.32);
                        px[o + 2] = dc.R; px[o + 1] = dc.G; px[o] = dc.B;
                    }
                    else
                    {
                        int rgb = (px[o + 2] << 16) | (px[o + 1] << 8) | px[o];
                        int mapped;
                        if (GreyRockSwap.TryGetValue(rgb, out mapped))
                        {
                            px[o + 2] = (byte)((mapped >> 16) & 0xFF);
                            px[o + 1] = (byte)((mapped >> 8) & 0xFF);
                            px[o]     = (byte)(mapped & 0xFF);
                        }
                    }
                }
            System.Runtime.InteropServices.Marshal.Copy(px, 0, bd.Scan0, px.Length);
            bmp.UnlockBits(bd);
            bmp.Save(dst, ImageFormat.Png);
        }
    }

    // =========================================================================
    // BUILD EXACT VALLEY PHAN 2 & PHAN 3 4x4 AUTOTILE TILLED FARM SOIL (DRY & WET)!
    // 128x128 (4x4 tiles of 32x32), bitmask = (N:1 | E:2 | S:4 | W:8), c = mask%4, r = mask/4
    // Specs from user chart: 2px inset on open edges + 4px rounded outer corners + crisp furrows!
    // =========================================================================
    static void BuildValleyFarmSoilSheet(string dst, bool wet)
    {
        Color cRimLit = wet ? Hex(0x8B522F) : Hex(0xD0913D);
        Color cLit    = wet ? Hex(0x764224) : Hex(0xBC7B2F);
        Color cMain   = wet ? Hex(0x63351C) : Hex(0xA86726);
        Color cGroove = wet ? Hex(0x4D2613) : Hex(0x8F511F);
        Color cBorder = wet ? Hex(0x3A1B0D) : Hex(0x753F18);

        using (var bmp = new Bitmap(128, 128, PixelFormat.Format32bppArgb))
        {
            for (int mask = 0; mask < 16; mask++)
            {
                bool hasN = (mask & 1) != 0, hasE = (mask & 2) != 0, hasS = (mask & 4) != 0, hasW = (mask & 8) != 0;
                int ox = (mask % 4) * 32, oy = (mask / 4) * 32;
                int xMin = hasW ? 0 : 2, xMax = hasE ? 31 : 29;
                int yMin = hasN ? 0 : 2, yMax = hasS ? 31 : 29;

                for (int ly = 0; ly < 32; ly++)
                    for (int lx = 0; lx < 32; lx++)
                    {
                        if (lx < xMin || lx > xMax || ly < yMin || ly > yMax) continue;
                        // 4px rounded outer corners (exposes Valley dirt cleanly at corners!)
                        if (!hasN && !hasW && (lx - xMin) + (ly - yMin) < 2) continue;
                        if (!hasN && !hasE && (xMax - lx) + (ly - yMin) < 2) continue;
                        if (!hasS && !hasW && (lx - xMin) + (yMax - ly) < 2) continue;
                        if (!hasS && !hasE && (xMax - lx) + (yMax - ly) < 2) continue;

                        // Distance to open outer edges (for crisp 2px Valley border & 2px top highlight bevel!)
                        int dN = hasN ? 99 : (ly - yMin);
                        int dS = hasS ? 99 : (yMax - ly);
                        int dW = hasW ? 99 : (lx - xMin);
                        int dE = hasE ? 99 : (xMax - lx);
                        int dMin = Math.Min(Math.Min(dN, dS), Math.Min(dW, dE));
                        bool cornerDiag = (!hasN && !hasW && (lx - xMin) + (ly - yMin) < 4)
                                       || (!hasN && !hasE && (xMax - lx) + (ly - yMin) < 4)
                                       || (!hasS && !hasW && (lx - xMin) + (yMax - ly) < 4)
                                       || (!hasS && !hasE && (xMax - lx) + (yMax - ly) < 4);

                        Color col;
                        if (dMin < 2 || cornerDiag)
                        {
                            // Crisp 2px dark Valley outer frame (slightly lighter on inner pixel of top edge)
                            col = (dMin == 1 && dN == 1 && dW > 1 && dE > 1) ? cGroove : cBorder;
                        }
                        else if (dN == 2 || dN == 3)
                        {
                            // Sunlit top bevel inside border
                            col = (dN == 2 && (lx % 4 != 0)) ? cRimLit : cLit;
                        }
                        else if (dS == 2)
                        {
                            col = cGroove;
                        }
                        else
                        {
                            // Hand-textured Stardew horizontal plow furrows (4 furrows per 32px tile = 8px pitch!)
                            int fy = ly % 8;
                            int jitter = (Hash2(lx / 2, ly / 2, wet ? 911 : 811) % 3) - 1;
                            if (fy == 0 || fy == 1) col = (jitter > 0) ? cRimLit : cLit;
                            else if (fy == 2 || fy == 3 || fy == 4) col = (jitter < 0) ? cMain : ((jitter > 0 && fy == 2) ? cLit : cMain);
                            else if (fy == 5) col = (jitter < 0) ? cGroove : cMain;
                            else col = (jitter > 0 && fy == 6) ? cMain : cGroove;
                        }
                        bmp.SetPixel(ox + lx, oy + ly, col);
                    }
            }
            bmp.Save(dst, ImageFormat.Png);
        }
    }

    // Re-filter PatchSlices.bin ALSO fixing L04_GRASS_SHADOW0 diagonal spillover (C26..27, R7..8 on bare dirt)!
    static bool InAnyPatch(float ux, float uy)
    {
        if (ux >= 214 && ux <= 308 && uy >= 120 && uy <= 168) return true;
        if (ux >= 112 && ux <= 156 && uy >= 146 && uy <= 182) return true;
        if (ux >= 208 && ux <= 256 && uy >= 64  && uy <= 120) return true;
        return false;
    }

    static void RefreshCleanPatchBin()
    {
        string srcBin = Path.Combine(CompiledDir, "WorldData_448x320_20Layer.bin");
        string dstBin = Path.Combine(DstUnityProj, @"Assets\PatchPreview\Data\PatchSlices.bin");

        var rawLayers = new List<Tuple<string, int, List<Tuple<ushort, ushort, byte, byte, byte, byte>>>>();
        var keptProps = new List<Tuple<string, float, float, string, int, bool, bool>>();
        int magic, ver, mw, mh, lc;
        var hasLight0 = new HashSet<int>();

        using (var br = new BinaryReader(File.OpenRead(srcBin)))
        {
            magic = br.ReadInt32(); ver = br.ReadInt32(); mw = br.ReadInt32(); mh = br.ReadInt32(); lc = br.ReadInt32();
            for (int l = 0; l < lc; l++)
            {
                string lname = br.ReadString(); int lorder = br.ReadInt32(); int cnt = br.ReadInt32();
                var list = new List<Tuple<ushort, ushort, byte, byte, byte, byte>>();
                for (int i = 0; i < cnt; i++)
                {
                    ushort ux = br.ReadUInt16(), uy = br.ReadUInt16();
                    byte sh = br.ReadByte(), c = br.ReadByte(), r = br.ReadByte(), fl = br.ReadByte();
                    if (!InAnyPatch(ux, uy)) continue;
                    if (l == 3 && c >= 1 && c <= 2 && r >= 1 && r <= 2) hasLight0.Add(uy * mw + ux); // Only full interior L03_GRASS_LIGHT0
                    list.Add(Tuple.Create(ux, uy, sh, c, r, fl));
                }
                rawLayers.Add(Tuple.Create(lname, lorder, list));
            }
            int cellCnt = br.ReadInt32(); br.ReadBytes(cellCnt);
            int propCnt = br.ReadInt32();
            for (int i = 0; i < propCnt; i++)
            {
                string rel = br.ReadString(); float ux = br.ReadSingle(), uy = br.ReadSingle();
                string sl = br.ReadString(); int so = br.ReadInt32(); bool a4 = br.ReadBoolean(), fx = br.ReadBoolean();
                if (InAnyPatch(ux, uy)) keptProps.Add(Tuple.Create(rel, ux, uy, sl, so, a4, fx));
            }
        }

        // Remove any L04_GRASS_SHADOW0 (l==4) diagonal pocket tile (C26..27, R7..8) sitting outside L03_GRASS_LIGHT0!
        var shadow0 = rawLayers[4].Item3;
        shadow0.RemoveAll(t => t.Item3 == 4 && t.Item4 >= 26 && t.Item4 <= 27 && t.Item5 >= 7 && t.Item5 <= 8 && !hasLight0.Contains(t.Item2 * mw + t.Item1));

        using (var bw = new BinaryWriter(File.Open(dstBin, FileMode.Create)))
        {
            bw.Write(magic); bw.Write(ver); bw.Write(mw); bw.Write(mh); bw.Write(lc);
            foreach (var lr in rawLayers)
            {
                bw.Write(lr.Item1); bw.Write(lr.Item2); bw.Write(lr.Item3.Count);
                foreach (var t in lr.Item3) { bw.Write(t.Item1); bw.Write(t.Item2); bw.Write(t.Item3); bw.Write(t.Item4); bw.Write(t.Item5); bw.Write(t.Item6); }
            }
            bw.Write(0);
            bw.Write(keptProps.Count);
            foreach (var p in keptProps) { bw.Write(p.Item1); bw.Write(p.Item2); bw.Write(p.Item3); bw.Write(p.Item4); bw.Write(p.Item5); bw.Write(p.Item6); bw.Write(p.Item7); }
        }
    }

    public static void Main()
    {
        string artRoot = Path.Combine(DstUnityProj, @"Assets\PatchPreview\Art");
        string[] versions = { "V0_Valley_Exact", "V1_ValleyHD_SilkyLoam", "V2_ValleyHD_PebbleTrail", "V3_ValleyHD_PainterlyClods" };
        string[] sheets   = { "wildernessTilesCliffs.png", "wildernessTilesCliffsGrass.png", "wildernessTilesCliffsWater.png", "wildernessTilesGrass_Tufts01A.png" };

        for (int m = 0; m < versions.Length; m++)
        {
            var dirt64 = BuildValleyDirt64(m);
            string vDir = Path.Combine(artRoot, versions[m]);
            foreach (var fn in sheets)
                BuildRemappedSheet(Path.Combine(Pack01ADir, @"01_Tiles\" + fn), Path.Combine(vDir, fn), dirt64);

            // Also save a clean 128x128 swatch tile preview (2x2 seamless tile zoomed 2x) for quick visual inspection!
            using (var sw = new Bitmap(128, 128, PixelFormat.Format32bppArgb))
            {
                for (int y = 0; y < 128; y++)
                    for (int x = 0; x < 128; x++)
                        sw.SetPixel(x, y, dirt64[(x / 2) & 63, (y / 2) & 63]);
                sw.Save(Path.Combine(DstUnityProj, @"..\valley_swatch_" + versions[m] + ".png"), ImageFormat.Png);
            }
            Console.WriteLine("Generated Valley texture pack: " + versions[m]);
        }

        // Upgrade Farm Soil Dry + Wet to exact Valley Phần 2 rounded 4x4 autotiles!
        BuildValleyFarmSoilSheet(Path.Combine(artRoot, "FARM_Soil_01A_Dry_16tile.png"), false);
        BuildValleyFarmSoilSheet(Path.Combine(artRoot, "FARM_Soil_01A_Wet_16tile.png"), true);
        RefreshCleanPatchBin();
        Console.WriteLine("VALLEY_TEXTURES_READY");
    }
}
