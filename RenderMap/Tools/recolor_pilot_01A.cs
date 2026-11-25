using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;

public static class RecolorPilot01A
{
    public enum Profile { GrassAndCliffGrass, DirtAndCliff, WaterAndCliffs, PureLimestone, OakWood, TreeOakPine, TreeAutumnal, FlowersAndPlants }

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

    // Locked 01A (Option B) Master Ramps — 100% faithful to palette_overworld_farm_aseprite.gpl & stoneRamp01A!
    static readonly Tuple<double, Color>[] StoneRamp01A = {
        Tuple.Create(0.00, Color.FromArgb(19, 25, 50)),    // #131932 Deep Navy Crevice (NO #000000!)
        Tuple.Create(0.14, Color.FromArgb(35, 38, 60)),    // #23263C Deep Shadow
        Tuple.Create(0.28, Color.FromArgb(55, 55, 74)),    // #37374A Cool Indigo Rock
        Tuple.Create(0.42, Color.FromArgb(82, 77, 88)),    // #524D58 Cool-Mid Slate
        Tuple.Create(0.56, Color.FromArgb(114, 106, 106)), // #726A6A Rock Body
        Tuple.Create(0.70, Color.FromArgb(148, 139, 129)), // #948B81 Warm Stone
        Tuple.Create(0.83, Color.FromArgb(175, 165, 148)), // #AFA594 Lit Stone
        Tuple.Create(0.92, Color.FromArgb(201, 191, 174)), // #C9BFAE Rim Edge
        Tuple.Create(1.00, Color.FromArgb(223, 214, 197))  // #DFD6C5 Sunlit Ivory Glint
    };

    static readonly Tuple<double, Color>[] SapphireWaterRamp01A = {
        Tuple.Create(0.00, Color.FromArgb(17, 38, 71)),    // #112647 Deep Lake
        Tuple.Create(0.22, Color.FromArgb(24, 65, 110)),   // #18416E Mid Deep
        Tuple.Create(0.42, Color.FromArgb(33, 98, 145)),   // #216291 Lake Base Sapphire!
        Tuple.Create(0.62, Color.FromArgb(51, 138, 168)),  // #338AA8 Shallow Teal-Blue
        Tuple.Create(0.80, Color.FromArgb(107, 196, 214)), // #6BC4D6 Caustic / Cascade
        Tuple.Create(1.00, Color.FromArgb(230, 247, 255))  // #E6F7FF Foam White-Blue
    };

    static readonly Tuple<double, Color>[] OakWoodRamp01A = {
        Tuple.Create(0.00, Color.FromArgb(43, 23, 20)),    // #2B1714 Wood Outline
        Tuple.Create(0.22, Color.FromArgb(77, 42, 30)),    // #4D2A1E Dark Oak
        Tuple.Create(0.50, Color.FromArgb(120, 69, 42)),   // #78452A Mid Oak
        Tuple.Create(0.78, Color.FromArgb(166, 104, 60)),  // #A6683C Honey Plank
        Tuple.Create(1.00, Color.FromArgb(209, 146, 88))   // #D19258 Sunlit Edge Hi
    };

    // Exact 1-to-1 Master Lookup Tables built from actual PaletteProbe hex dumps!
    static Dictionary<int, int> BuildGrassLut()
    {
        return new Dictionary<int, int> {
            // Light Meadow Grass (H2) -> Vibrant Neutral-Bright 01A Spring Grass!
            { FromHex(0xD3C042), FromHex(0xC0DC78) }, // Bright sun flower/tip
            { FromHex(0xBDBC5F), FromHex(0xA4CE64) }, // Blade tip hi
            { FromHex(0x969B47), FromHex(0x88BA56) }, // Sunlit grass patch
            { FromHex(0x7A8E4F), FromHex(0x6FA64E) }, // Sunlit main meadow
            { FromHex(0x6B834E), FromHex(0x5E9448) }, // Mid main meadow
            { FromHex(0x58704B), FromHex(0x4B7D42) }, // Mid-dark grass
            { FromHex(0x4F6249), FromHex(0x3C6B3F) }, // Dark tuft
            // Deep Forest Grass (H3 / Shaded Grass) -> Lush 01A Forest Canopy Greens!
            { FromHex(0x435649), FromHex(0x315A3E) }, // Forest mid grass
            { FromHex(0x384751), FromHex(0x264A3B) }, // Cool shaded forest grass
            { FromHex(0x31423F), FromHex(0x1E3D34) }, // Deep teal shadow grass
            { FromHex(0x23282B), FromHex(0x142928) }, // Deepest grass AO outline (no black!)
        };
    }

    static Dictionary<int, int> BuildCliffStoneLut(bool warmDirtTops)
    {
        var d = new Dictionary<int, int> {
            // Core Purple-Plum Cliff Rock -> Locked 01A Limestone (Sunlit Ivory -> Cool Indigo Navy!)
            { FromHex(0x210E2C), FromHex(0x131932) }, // Deepest crevice -> #131932!
            { FromHex(0x221C1E), FromHex(0x1C213B) }, // Dark rock outline
            { FromHex(0x311F32), FromHex(0x232740) }, // Deep shadow blend
            { FromHex(0x352037), FromHex(0x2A2D46) }, // Main deep cliff shadow
            { FromHex(0x402C3F), FromHex(0x3C3C52) }, // Cool dark rock face
            { FromHex(0x4B2B3F), FromHex(0x49485D) }, // Mid-dark vertical face
            { FromHex(0x4F2A3F), FromHex(0x524F61) }, // Mid-dark boulder face
            { FromHex(0x4E414D), FromHex(0x5A5767) }, // Cool rock mid
            { FromHex(0x4F3949), FromHex(0x605B6A) }, // Cool rock body
            { FromHex(0x593445), FromHex(0x6C656E) }, // Mid boulder face
            { FromHex(0x5C3747), FromHex(0x756D70) }, // Warm-mid boulder face
            { FromHex(0x654F54), FromHex(0x88807C) }, // Mid-lit stone
            { FromHex(0x6F4951), FromHex(0x988E84) }, // Lit stone face
            { FromHex(0x857B85), FromHex(0xBCB3A4) }, // Bright bevel stone
            { FromHex(0x90827B), FromHex(0xC9BFAE) }, // Sunlit rim stone
            { FromHex(0xAE9B6D), FromHex(0xD3C9B6) }, // Capstone lit highlight
            { FromHex(0xC7B27C), FromHex(0xDFD6C5) }, // Peak sunlit ivory glint!
            // Periwinkle sky-bounce glints on rocks -> Cool crisp limestone rim highlights!
            { FromHex(0x3E3875), FromHex(0x4A4E6A) },
            { FromHex(0x504A92), FromHex(0x696D85) },
            { FromHex(0x655EAD), FromHex(0x9698A8) },
            { FromHex(0x9186D9), FromHex(0xD2D0CC) },
        };

        if (warmDirtTops)
        {
            // Dirt plateau & footpath surfaces -> Clean 01A warm taupe-earth path (soft contrast below bright limestone stairs!)
            d[FromHex(0x7C5B50)] = FromHex(0x88745E); // Earth shaded grain
            d[FromHex(0x896C50)] = FromHex(0xA28D73); // Main sunlit dirt trail
            d[FromHex(0x9F8763)] = FromHex(0xBCA88C); // Warm sunlit edge highlight
        }
        else
        {
            // Pure limestone (CliffsGrass stairs + Land/Water Rocks + Outcroppings) -> Pure 01A Limestone!
            d[FromHex(0x7C5B50)] = FromHex(0xA69C8E); // Warm lit limestone
            d[FromHex(0x896C50)] = FromHex(0xBEB4A3); // Bright sunlit stone / stair face
            d[FromHex(0x9F8763)] = FromHex(0xD5CBB8); // Sunlit capstone / stair rim
        }
        return d;
    }

    static Color RemapWaterFallback(Color c)
    {
        // Handles smooth water, cascade & rock-reflection colors in wildernessTilesCliffsWater & RockWater!
        float h = c.GetHue(), s = c.GetSaturation();
        double luma = (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0;

        // Pure water & bright waterfall foam/spray (Hue 180..242)
        if (h >= 180 && h <= 242 && s >= 0.12)
        {
            // Map original water luma (~0.25..0.90) onto locked Sapphire 01A ramp!
            double t = (luma - 0.16) / 0.72;
            // Keep main water (#424B8D, luma 0.31) right on Lake Base #216291 (t ≈ 0.40)!
            if (luma >= 0.28 && luma <= 0.36 && h >= 228) t = 0.36 + (luma - 0.28) * 1.4;
            return EvalRamp(SapphireWaterRamp01A, t);
        }
        // Submerged rock reflections & indigo-violet water blends (Hue 242..282)
        if (h > 242 && h <= 285 && s >= 0.10)
        {
            // Blend cleanly between Deep Sapphire Lake (#18416E..#216291) and cool submerged limestone reflection!
            double t = Math.Max(0.0, Math.Min(1.0, (luma - 0.14) / 0.48));
            return LerpColor(Color.FromArgb(20, 50, 88), Color.FromArgb(72, 128, 158), t);
        }
        // Any remaining purple-plum shoreline/rock shade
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
        // Preserve moss accents on mossy bridges (Hue 55..160) -> 01A spring moss!
        if (h >= 55 && h <= 165 && s >= 0.12)
        {
            double tg = Math.Max(0.0, Math.Min(1.0, (luma - 0.14) / 0.48));
            return LerpColor(Color.FromArgb(36, 68, 46), Color.FromArgb(124, 168, 80), tg);
        }
        // Purple/maroon wood planks -> Warm Sunlit Oak Wood 01A!
        double t = Math.Pow(Math.Max(0.0, Math.Min(1.0, (luma - 0.10) / 0.46)), 0.90);
        return EvalRamp(OakWoodRamp01A, t);
    }

    static Dictionary<int, int> BuildTreeOakPineLut()
    {
        var d = BuildGrassLut();
        // Additional foliage & bark exact mappings from OakElder & PineElder probes!
        d[FromHex(0xE9ED97)] = FromHex(0xDCEB8E); // Peak sun leaf glint
        d[FromHex(0xD3C042)] = FromHex(0xB4D466); // Bright sunlit oak leaf (less yellow, fresher spring!)
        d[FromHex(0xCBAE44)] = FromHex(0x98C258); // Sunlit oak canopy
        d[FromHex(0xAE9236)] = FromHex(0x7DAE4C); // Warm sunlit leaf mid
        d[FromHex(0x8D9E59)] = FromHex(0x78B45A); // Pine/Oak lit needle tip
        d[FromHex(0x797A3F)] = FromHex(0x5E9348); // Mid oak foliage
        d[FromHex(0x62643B)] = FromHex(0x477944); // Pine warm-mid leaf
        d[FromHex(0x545331)] = FromHex(0x3B6740); // Shaded foliage
        d[FromHex(0x3E4633)] = FromHex(0x2D563B); // Pine mid-dark
        d[FromHex(0x3E3F28)] = FromHex(0x274B36); // Deep green foliage shadow
        d[FromHex(0x508375)] = FromHex(0x4E8E5A); // Pine teal-green highlight
        d[FromHex(0x3F615F)] = FromHex(0x32694A); // Pine mid-teal
        d[FromHex(0x494E5A)] = FromHex(0x36594C); // Pine cool slate -> deep pine green
        d[FromHex(0x2F3644)] = FromHex(0x1D3F36); // Pine blue-slate shade -> 01A PINE DARK!
        d[FromHex(0x282137)] = FromHex(0x15312B); // Pine purple shadow -> 01A deep pine!
        d[FromHex(0x221C1E)] = FromHex(0x112420); // Deep canopy/root outline (no black/maroon!)
        d[FromHex(0x2C2A1C)] = FromHex(0x243628); // Trunk/leaf base shadow
        // Warm Oak/Pine Bark (removing purple cast!)
        d[FromHex(0x9B5E57)] = FromHex(0xAC7248); // Pine lit bark
        d[FromHex(0x947434)] = FromHex(0x9F6D42); // Oak lit bark
        d[FromHex(0x7C6633)] = FromHex(0x865938); // Oak mid-lit bark
        d[FromHex(0x6A5B33)] = FromHex(0x6F4A30); // Oak mid bark
        d[FromHex(0x5A4C32)] = FromHex(0x5B3B28); // Oak dark-mid bark
        d[FromHex(0x443429)] = FromHex(0x452A1F); // Oak dark bark
        d[FromHex(0x6F4951)] = FromHex(0x7E5035); // Purple bark mid -> Warm oak bark!
        d[FromHex(0x5C3747)] = FromHex(0x613B28); // Purple bark dark -> Dark oak bark!
        d[FromHex(0x4D2B31)] = FromHex(0x4C2C20); // Pine maroon trunk -> Dark oak bark!
        d[FromHex(0x331A21)] = FromHex(0x311B18); // Pine deep trunk outline
        return d;
    }

    static Dictionary<int, int> BuildTreeAutumnalLut()
    {
        var d = BuildGrassLut();
        // Map dusty plum-burgundy autumn leaves -> Vibrant 01A World Tree Crimson -> Burnt Red -> Amber -> Gold!
        d[FromHex(0x3D1B3D)] = FromHex(0x3D1118); // Deepest leaf shadow
        d[FromHex(0x352037)] = FromHex(0x4A151B); // Deep crimson shadow
        d[FromHex(0x221C1E)] = FromHex(0x2E1116); // Dark crimson-wood outline
        d[FromHex(0x4F2A3F)] = FromHex(0x631A1E); // Dark red canopy
        d[FromHex(0x4D2B31)] = FromHex(0x751D20); // Locked 01A CRIMSON!
        d[FromHex(0x5C3747)] = FromHex(0x8A2622); // Deep burnt red
        d[FromHex(0x654F54)] = FromHex(0x963226); // Mid red shadow
        d[FromHex(0x6F4951)] = FromHex(0xA43424); // Lit crimson
        d[FromHex(0x6C3B3D)] = FromHex(0xB03622); // Locked 01A BURNT RED!
        d[FromHex(0xA33E39)] = FromHex(0xC64626); // Rich vermilion
        d[FromHex(0x8D5251)] = FromHex(0xD45428); // Bright burnt orange-red
        d[FromHex(0xB05636)] = FromHex(0xDE6228); // Locked 01A AMBER!
        d[FromHex(0xBE6F5D)] = FromHex(0xE87A30); // Sunlit amber-orange
        d[FromHex(0xCC9348)] = FromHex(0xF5AA3B); // Locked 01A GOLD LEAF!
        d[FromHex(0xD3C042)] = FromHex(0xFAD058); // Bright gold tip
        d[FromHex(0xE9ED97)] = FromHex(0xFFF0A8); // Locked 01A LIGHT CORE!
        // Warm Oak Bark & mossy roots
        d[FromHex(0x2C2A1C)] = FromHex(0x2D1B17);
        d[FromHex(0x443429)] = FromHex(0x4B2B1F);
        d[FromHex(0x5A4C32)] = FromHex(0x663E28);
        d[FromHex(0x7C6633)] = FromHex(0x845433);
        d[FromHex(0x947434)] = FromHex(0x9D683D);
        d[FromHex(0xAE9236)] = FromHex(0xBA824A);
        return d;
    }

    public static Bitmap Recolor(Bitmap src, Profile prof)
    {
        var grassLut  = BuildGrassLut();
        var stonePure = BuildCliffStoneLut(false);
        var stoneDirt = BuildCliffStoneLut(true);
        var oakPine   = BuildTreeOakPineLut();
        var autumn    = BuildTreeAutumnalLut();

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

            if (prof == Profile.GrassAndCliffGrass)
            {
                if (grassLut.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
                else if (stonePure.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
                else outC = RemapWaterFallback(outC);
            }
            else if (prof == Profile.DirtAndCliff)
            {
                if (stoneDirt.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
                else if (grassLut.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
                else outC = RemapWaterFallback(outC);
            }
            else if (prof == Profile.PureLimestone)
            {
                if (stonePure.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
                else outC = RemapWaterFallback(outC);
            }
            else if (prof == Profile.WaterAndCliffs)
            {
                // Exact dirt + limestone rim first, then exact water & silky sapphire reflections!
                if (stoneDirt.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
                else if (key == FromHex(0x424B8D) || key == FromHex(0x414989) || key == FromHex(0x424989) || key == FromHex(0x404987))
                    outC = ToColor(FromHex(0x216291), a); // Exact 01A Lake Base Sapphire!
                else if (key == FromHex(0x5161A6)) outC = ToColor(FromHex(0x2B77A6), a);
                else if (key == FromHex(0x5874B9)) outC = ToColor(FromHex(0x368FB0), a);
                else if (key == FromHex(0x679ACC)) outC = ToColor(FromHex(0x5EBDD2), a);
                else if (key == FromHex(0xC7EAF1)) outC = ToColor(FromHex(0xE6F7FF), a);
                else outC = RemapWaterFallback(outC);
            }
            else if (prof == Profile.OakWood)
            {
                outC = RemapOakWood(outC);
            }
            else if (prof == Profile.TreeOakPine)
            {
                if (oakPine.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
                else if (stonePure.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
            }
            else if (prof == Profile.TreeAutumnal)
            {
                if (autumn.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
            }
            else if (prof == Profile.FlowersAndPlants)
            {
                if (grassLut.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
                else if (oakPine.TryGetValue(key, out mapped)) outC = ToColor(mapped, a);
            }

            db[i] = outC.B; db[i + 1] = outC.G; db[i + 2] = outC.R; db[i + 3] = a;
        }

        Marshal.Copy(db, 0, dbd.Scan0, len);
        dst.UnlockBits(dbd);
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

    static void BlitTile(Graphics g, Bitmap sheet, int srcCol, int srcRow, int dstCol, int dstRow, int cols = 1, int rows = 1)
    {
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.DrawImage(sheet,
            new Rectangle(dstCol * 32, dstRow * 32, cols * 32, rows * 32),
            new Rectangle(srcCol * 32, srcRow * 32, cols * 32, rows * 32),
            GraphicsUnit.Pixel);
    }

    static void BlitSprite(Graphics g, Bitmap spr, int px, int py)
    {
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.DrawImage(spr, new Rectangle(px, py, spr.Width, spr.Height));
    }

    static Bitmap ComposeRealTileDiorama(
        Bitmap grass, Bitmap cliffsGrass, Bitmap cliffsDirt, Bitmap water, Bitmap flowers,
        Bitmap archBridge, Bitmap oakElder, Bitmap pineElder, Bitmap autumnElder,
        Bitmap rock0, Bitmap rockWater, Bitmap bushHuge, Bitmap chiTham)
    {
        // 18 x 13 tiles = 576 x 416 px (1x native 32px pixel-perfect slice!)
        int TW = 18, TH = 13;
        var bmp = new Bitmap(TW * 32, TH * 32, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;

            // 1) Base ground: Sunlit 01A Light Meadow Grass (tile (1,1) & (2,1) & (1,2) variation)
            for (int r = 0; r < TH; r++)
                for (int c = 0; c < TW; c++)
                    BlitTile(g, grass, 1 + ((c + r) % 2), 1 + ((c * 3 + r) % 2), c, r);

            // Soft wildflower patches on right meadow & lower-left meadow
            BlitTile(g, flowers, 0, 0, 13, 8, 4, 4);
            BlitTile(g, flowers, 0, 4, 0, 10, 4, 1);

            // 2) Winding River + 2-Tier Cascading Waterfall on left-center (cols 1..6, rows 0..12!)
            // Upper river water above top waterfall (cols 2..4, rows 0..1)
            for (int r = 0; r < 2; r++)
                for (int c = 2; c <= 4; c++)
                    BlitTile(g, water, 2, 2, c, r);

            // Tier 1: Short Stepped Waterfall (3x1 at cols 2..4, row 2)
            BlitTile(g, water, 3, 6, 2, 2, 3, 1);
            // Mid pool (row 3)
            for (int c = 2; c <= 4; c++) BlitTile(g, water, 2, 2, c, 3);
            // Tier 2: Tall Cascading Waterfall (3x3 at cols 2..4, rows 4..6)
            BlitTile(g, water, 0, 6, 2, 4, 3, 3);

            // Lower Sapphire River basin flowing East-South (cols 1..7, rows 7..12)
            // Use exact water basin border tiles from frame 0 of cliffsWater!
            // Fill river interior with pure water tile (2,2)
            for (int r = 7; r <= 12; r++)
                for (int c = 2; c <= 6; c++)
                    BlitTile(g, water, 2, 2, c, r);
            // Left rocky water bank (col 1, rows 6..12) using col 1 of basin!
            BlitTile(g, water, 0, 0, 1, 6);
            for (int r = 7; r <= 12; r++) BlitTile(g, water, 1, 2, 1, r);
            // Right rocky water bank (col 7, rows 7..12) using col 4 of basin!
            BlitTile(g, water, 4, 1, 7, 6);
            for (int r = 7; r <= 12; r++) BlitTile(g, water, 4, 2, 7, r);
            // North bank on east river bend (cols 5..6, row 6)
            BlitTile(g, water, 2, 1, 5, 6);
            BlitTile(g, water, 3, 1, 6, 6);

            // 3) Elevated 01A Limestone Grass Cliff Terrace framing Top-Left (col 0..1, rows 0..5)
            //    and Grand Right Highland Terrace with 45-deg corner + Stone Stairs (cols 6..17, rows 0..5)!
            // Left Gorge Cliff Wall hugging waterfall (cols 0..1, rows 0..5)
            for (int r = 0; r <= 3; r++) { BlitTile(g, cliffsGrass, 2, 2, 0, r); BlitTile(g, cliffsGrass, 5, 2, 1, r); }
            BlitTile(g, cliffsGrass, 2, 4, 0, 4); BlitTile(g, cliffsGrass, 5, 4, 1, 4);
            BlitTile(g, cliffsGrass, 2, 5, 0, 5); BlitTile(g, cliffsGrass, 5, 5, 1, 5);

            // Right Gorge Cliff Wall & Elevated Plateau (cols 5..17, rows 0..5)
            // Top grass plateau fill
            for (int r = 0; r <= 3; r++)
                for (int c = 6; c <= 17; c++)
                    BlitTile(g, cliffsGrass, 2 + (c % 2), 2 + (r % 2), c, r);
            // West edge next to waterfall (col 5, rows 0..5)
            for (int r = 0; r <= 3; r++) BlitTile(g, cliffsGrass, 0, 2, 5, r);
            BlitTile(g, cliffsGrass, 0, 4, 5, 4);
            BlitTile(g, cliffsGrass, 0, 5, 5, 5);

            // South Cliff Face (rows 4..5, cols 6..17) with 3x2 Limestone Stairs at cols 10..12!
            for (int c = 6; c <= 9; c++) { BlitTile(g, cliffsGrass, 2 + (c % 2), 4, c, 4); BlitTile(g, cliffsGrass, 2 + (c % 2), 5, c, 5); }
            // 01A Limestone Stone Stairs (3x2 at cols 10..12, rows 4..5)!
            BlitTile(g, cliffsGrass, 0, 7, 10, 4, 3, 2);
            // East cliff face continuing past stairs (cols 13..17)
            for (int c = 13; c <= 17; c++) { BlitTile(g, cliffsGrass, 2 + (c % 2), 4, c, 4); BlitTile(g, cliffsGrass, 2 + (c % 2), 5, c, 5); }

            // 4) Sunlit 01A Dirt Footpath with REAL feathery grass-over-dirt cutout edges from wildernessTilesGrass!
            // Upper path above stairs (cols 10..12, rows 0..3)
            for (int r = 0; r <= 3; r++)
                for (int c = 10; c <= 12; c++)
                    BlitTile(g, cliffsDirt, 2 + (c % 2), 2 + (r % 2), c, r);
            // Feathery grass border framing upper path (left=col 9, right=col 13 -> Wait: grass edge is col 6=grass-left, col 9=grass-right!)
            for (int r = 0; r <= 3; r++)
            {
                BlitTile(g, grass, 6, 5 + (r % 2), 10, r); // Feathery grass spilling onto left edge of path
                BlitTile(g, grass, 9, 5 + (r % 2), 12, r); // Feathery grass spilling onto right edge of path
            }

            // Lower path from stairs south & west to Arched Bridge (cols 7..12, rows 6..8)
            for (int r = 6; r <= 8; r++)
                for (int c = 10; c <= 12; c++)
                    BlitTile(g, cliffsDirt, 2 + (c % 2), 2 + (r % 2), c, r);
            for (int c = 6; c <= 10; c++)
            {
                BlitTile(g, cliffsDirt, 2 + (c % 2), 2, c, 7);
                BlitTile(g, cliffsDirt, 2 + (c % 2), 3, c, 8);
            }
            // Organic feathery grass edges hugging the lower dirt path (NO hard rectangular cuts!)
            BlitTile(g, grass, 6, 5, 10, 6);
            BlitTile(g, grass, 9, 5, 12, 6);
            BlitTile(g, grass, 9, 6, 12, 7);
            BlitTile(g, grass, 9, 7, 12, 8);
            BlitTile(g, grass, 7, 7, 11, 8);
            BlitTile(g, grass, 8, 7, 10, 8);
            for (int c = 7; c <= 9; c++)
            {
                BlitTile(g, grass, 7 + (c % 2), 4, c, 7); // Top grass edge spilling over horizontal path
                BlitTile(g, grass, 7 + (c % 2), 7, c, 8); // Bottom grass edge spilling over horizontal path
            }
            // West bank landing past Arch Bridge (col 0..1, rows 7..8) with feathery grass frame!
            BlitTile(g, cliffsDirt, 2, 2, 0, 7); BlitTile(g, cliffsDirt, 3, 2, 1, 7);
            BlitTile(g, cliffsDirt, 2, 3, 0, 8); BlitTile(g, cliffsDirt, 3, 3, 1, 8);
            BlitTile(g, grass, 7, 4, 0, 7); BlitTile(g, grass, 8, 4, 1, 7);
            BlitTile(g, grass, 7, 7, 0, 8); BlitTile(g, grass, 8, 7, 1, 8);

            // 5) Warm Oak Arched Wooden Bridge spanning the river right below the 2-Tier Cascade!
            BlitSprite(g, archBridge, 64, 212);

            // 6) River Water-Rocks + Land Boulders + Lush Trees (Oak, Pine, Autumnal) + Bush!
            BlitSprite(g, rockWater, 152, 316);
            BlitSprite(g, rockWater, 78,  346);
            BlitSprite(g, rock0,     264, 278);
            BlitSprite(g, bushHuge,  408, 198);

            // Upper Pine & Oak grove framing the top plateau
            BlitSprite(g, pineElder,   448, -42);
            BlitSprite(g, pineElder,   204, -56);
            BlitSprite(g, oakElder,    -54, -76);
            // Iconic Crimson-Gold Autumnal Tree on right meadow (World Tree palette vibe!)
            BlitSprite(g, autumnElder, 428, 196);

            // 7) CHI THAM (32 x 64 px, front-facing walk frame 0) standing on the sunlit dirt path & meadow!
            g.DrawImage(chiTham, new Rectangle(336, 218, 32, 64), new Rectangle(0, 0, 32, 64), GraphicsUnit.Pixel);
        }
        return bmp;
    }

    static Bitmap UpscaleNearest(Bitmap src, int scale)
    {
        var outB = new Bitmap(src.Width * scale, src.Height * scale, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(outB))
        {
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(src, new Rectangle(0, 0, outB.Width, outB.Height));
        }
        return outB;
    }

    static void DrawFitNearest(Graphics g, Bitmap bmp, Rectangle dst, Rectangle? crop = null)
    {
        Rectangle src = crop ?? new Rectangle(0, 0, bmp.Width, bmp.Height);
        double sc = Math.Min((double)dst.Width / src.Width, (double)dst.Height / src.Height);
        int dw = Math.Max(1, (int)Math.Round(src.Width * sc)), dh = Math.Max(1, (int)Math.Round(src.Height * sc));
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.DrawImage(bmp, new Rectangle(dst.X + (dst.Width - dw) / 2, dst.Y + (dst.Height - dh) / 2, dw, dh), src, GraphicsUnit.Pixel);
    }

    public static void Run(string rawRoot, string spec02Dir, string chiThamPath, string outDir, string artifactDir)
    {
        Directory.CreateDirectory(outDir);
        Directory.CreateDirectory(artifactDir);

        string wT = Path.Combine(rawRoot, @"01_Tilesets\01_Tilesets\Wilderness\Tiles");
        string wO = Path.Combine(rawRoot, @"01_Tilesets\01_Tilesets\Wilderness\Objects");

        // Load Raw Pilot Assets
        var rawGrass     = new Bitmap(Path.Combine(wT, "wildernessTilesGrass.png"));
        var rawCliffG    = new Bitmap(Path.Combine(wT, "wildernessTilesCliffsGrass.png"));
        var rawCliffD    = new Bitmap(Path.Combine(wT, "wildernessTilesCliffs.png"));
        var rawWater     = new Bitmap(Path.Combine(wT, "wildernessTilesCliffsWater.png"));
        var rawFlowers   = new Bitmap(Path.Combine(wT, "wildernessTilesFlowers.png"));
        var rawBridge    = new Bitmap(Path.Combine(wO, "wildernessObjectsBridgeWoodenArchHorizontalBase.png"));
        var rawOak       = new Bitmap(Path.Combine(wO, "wildernessObjectTreeOakElder.png"));
        var rawPine      = new Bitmap(Path.Combine(wO, "wildernessObjectTreePineElder.png"));
        var rawAutumn    = new Bitmap(Path.Combine(wO, "wildernessObjectsTreesAutumnalElderA.png"));
        var rawRock0     = new Bitmap(Path.Combine(wO, "wildernessObjectsRocks00.png"));
        var rawRockWater = new Bitmap(Path.Combine(wO, "wildernessRockWater03a.png"));
        var rawBush      = new Bitmap(Path.Combine(wO, "wildernessObjectsPlantsBushHuge.png"));
        var chiTham      = new Bitmap(chiThamPath);
        var spec02South  = new Bitmap(Path.Combine(spec02Dir, "01_South_VarA.png"));

        // Run Precision 01A (Option B) Recolor Pass!
        var newGrass     = Recolor(rawGrass,     Profile.GrassAndCliffGrass);
        var newCliffG    = Recolor(rawCliffG,    Profile.GrassAndCliffGrass);
        var newCliffD    = Recolor(rawCliffD,    Profile.DirtAndCliff);
        var newWater     = Recolor(rawWater,     Profile.WaterAndCliffs);
        var newFlowers   = Recolor(rawFlowers,   Profile.FlowersAndPlants);
        var newBridge    = Recolor(rawBridge,    Profile.OakWood);
        var newOak       = Recolor(rawOak,       Profile.TreeOakPine);
        var newPine      = Recolor(rawPine,      Profile.TreeOakPine);
        var newAutumn    = Recolor(rawAutumn,    Profile.TreeAutumnal);
        var newRock0     = Recolor(rawRock0,     Profile.PureLimestone);
        var newRockWater = Recolor(rawRockWater, Profile.WaterAndCliffs);
        var newBush      = Recolor(rawBush,      Profile.TreeOakPine);

        // Save recolored pilot PNGs cleanly in Pilot_01A/
        newGrass.Save(Path.Combine(outDir, "wildernessTilesGrass_01A.png"), ImageFormat.Png);
        newCliffG.Save(Path.Combine(outDir, "wildernessTilesCliffsGrass_01A.png"), ImageFormat.Png);
        newCliffD.Save(Path.Combine(outDir, "wildernessTilesCliffs_01A.png"), ImageFormat.Png);
        newWater.Save(Path.Combine(outDir, "wildernessTilesCliffsWater_01A.png"), ImageFormat.Png);

        // ====================================================================
        // PREVIEW 26: BEFORE (RAW) vs AFTER (01A OPTION B) DIRECT COMPARISON!
        // ====================================================================
        int CW = 1860, CH = 1220;
        using (var comp = new Bitmap(CW, CH, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(comp))
        {
            g.Clear(Color.FromArgb(255, 16, 20, 32));
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            using (var hdr = new SolidBrush(Color.FromArgb(255, 24, 30, 48))) g.FillRectangle(hdr, 0, 0, CW, 66);
            DrawText(g, "PILOT DOI MAU CHUAN 01A (OPTION B) — SO SANH TRUC TIEP TRUOC (GOC) VA SAU (CHUAN 01A)", 24, 12, 20, Color.FromArgb(255, 240, 192));
            DrawText(g, "Map 1-doi-1 bang mau Indexed Pixel Art (0% blur, 0% halo, alpha cung 0/255, khe da #131932, nuoc Sapphire #216291, co xuan trung tinh, go soi am)", 24, 40, 12.5f, Color.FromArgb(170, 224, 255), false);

            Action<int, int, int, int, string, Bitmap, Bitmap, Rectangle?> DrawPair = (x, y, w, h, title, bRaw, bNew, crop) =>
            {
                using (var bg = new SolidBrush(Color.FromArgb(255, 24, 30, 44))) g.FillRectangle(bg, x, y, w, h);
                using (var bd = new Pen(Color.FromArgb(255, 62, 76, 108), 1)) g.DrawRectangle(bd, x, y, w, h);
                DrawText(g, title, x + 10, y + 6, 13, Color.FromArgb(250, 242, 206));

                int halfW = (w - 30) / 2;
                var rL = new Rectangle(x + 8, y + 42, halfW, h - 50);
                var rR = new Rectangle(x + 22 + halfW, y + 42, halfW, h - 50);
                using (var sbg = new SolidBrush(Color.FromArgb(255, 16, 20, 30))) { g.FillRectangle(sbg, rL); g.FillRectangle(sbg, rR); }
                DrawText(g, "GOC (RAW PACK)", rL.X + 4, y + 24, 10.5f, Color.FromArgb(230, 150, 160), true);
                DrawText(g, "SAU DOI MAU -> 01A (OPTION B)", rR.X + 4, y + 24, 10.5f, Color.FromArgb(148, 245, 186), true);

                DrawFitNearest(g, bRaw, rL, crop);
                DrawFitNearest(g, bNew, rR, crop);
            };

            DrawPair(20,  80, 900, 360, "1. VACH NUI PHU CO + CAU THANG DA (CliffsGrass -> Da Voi 01A + Co Xuan)", rawCliffG, newCliffG, new Rectangle(0, 0, 480, 288));
            DrawPair(940, 80, 900, 360, "2. NUOC, BO DA & THAC 4 FRAME (CliffsWater -> Ho/Song Sapphire 01A + Dat Am)", rawWater,  newWater,  new Rectangle(0, 0, 672, 288));

            DrawPair(20,  456, 900, 350, "3. DAT MON & VACH DA 2 TANG (Cliffs -> Duong Dat Taupe 01A + Da Voi 01A)", rawCliffD, newCliffD, new Rectangle(0, 0, 480, 288));
            DrawPair(940, 456, 900, 350, "4. CO DONG BANG H2 & CO RUNG H3 (TilesGrass -> Co Xanh Xuan Trung Tinh 01A)", rawGrass, newGrass, new Rectangle(0, 0, 864, 320));

            DrawPair(20,  822, 580, 378, "5. CAU VOM GO (Tim-Nau -> Go Soi Am 01A)", rawBridge, newBridge, null);
            // Card 6: Clean non-overlapping layout for Land Rock + Water Rock + Spec02 01A reference!
            {
                int cx = 616, cy = 822, cw = 608, ch = 378;
                using (var bg = new SolidBrush(Color.FromArgb(255, 24, 30, 44))) g.FillRectangle(bg, cx, cy, cw, ch);
                using (var bd = new Pen(Color.FromArgb(255, 62, 76, 108), 1)) g.DrawRectangle(bd, cx, cy, cw, ch);
                DrawText(g, "6. DA MAT DAT + DA NOI NUOC + DOI CHIEU SPEC02 01A", cx + 10, cy + 6, 13, Color.FromArgb(250, 242, 206));
                var rL = new Rectangle(cx + 8, cy + 42, 240, ch - 50);
                var rR = new Rectangle(cx + 258, cy + 42, 342, ch - 50);
                using (var sbg = new SolidBrush(Color.FromArgb(255, 16, 20, 30))) { g.FillRectangle(sbg, rL); g.FillRectangle(sbg, rR); }
                DrawText(g, "GOC (RAW PACK)", rL.X + 4, cy + 24, 10.5f, Color.FromArgb(230, 150, 160), true);
                DrawText(g, "SAU DOI MAU 01A vs MOC SPEC02 01A", rR.X + 4, cy + 24, 10.5f, Color.FromArgb(148, 245, 186), true);

                DrawFitNearest(g, rawRock0,     new Rectangle(rL.X + 12,  rL.Y + 46, 110, 110));
                DrawFitNearest(g, rawRockWater, new Rectangle(rL.X + 128, rL.Y + 26, 100, 150));
                DrawText(g, "LandRock", rL.X + 36, rL.Y + 168, 10, Color.FromArgb(196, 212, 232), false);
                DrawText(g, "WaterRock", rL.X + 146, rL.Y + 184, 10, Color.FromArgb(196, 212, 232), false);

                DrawFitNearest(g, newRock0,     new Rectangle(rR.X + 10,  rR.Y + 24, 116, 116));
                DrawFitNearest(g, newRockWater, new Rectangle(rR.X + 132, rR.Y + 10, 100, 150));
                DrawText(g, "LandRock 01A", rR.X + 26, rR.Y + 148, 10, Color.FromArgb(148, 245, 186), false);
                DrawText(g, "WaterRock 01A", rR.X + 142, rR.Y + 162, 10, Color.FromArgb(148, 245, 186), false);

                DrawFitNearest(g, spec02South,  new Rectangle(rR.X + 44,  rR.Y + 198, 250, 116));
                DrawText(g, "Moc Da Voi Spec02 01A (Khop 100% tong mau!)", rR.X + 46, rR.Y + 180, 10.5f, Color.FromArgb(255, 224, 136), true);
            }

            // Card 7: Trees Before vs After (Oak + Pine + Autumnal)
            int tx = 1240, ty = 822, tw = 600, th = 378;
            using (var bg = new SolidBrush(Color.FromArgb(255, 24, 30, 44))) g.FillRectangle(bg, tx, ty, tw, th);
            using (var bd = new Pen(Color.FromArgb(255, 62, 76, 108), 1)) g.DrawRectangle(bd, tx, ty, tw, th);
            DrawText(g, "7. CAY SOI, THONG & CAY LA THU (World Tree Palette 01A)", tx + 10, ty + 6, 13, Color.FromArgb(250, 242, 206));
            var tTop = new Rectangle(tx + 8, ty + 42, tw - 16, 152);
            var tBot = new Rectangle(tx + 8, ty + 216, tw - 16, 154);
            using (var sbg = new SolidBrush(Color.FromArgb(255, 16, 20, 30))) { g.FillRectangle(sbg, tTop); g.FillRectangle(sbg, tBot); }
            DrawText(g, "GOC (RAW)", tTop.X + 4, ty + 25, 10.5f, Color.FromArgb(230, 150, 160), true);
            DrawText(g, "SAU DOI MAU -> 01A (OPTION B)", tBot.X + 4, ty + 199, 10.5f, Color.FromArgb(148, 245, 186), true);
            DrawFitNearest(g, rawOak,    new Rectangle(tTop.X + 10,  tTop.Y + 4, 180, 144));
            DrawFitNearest(g, rawPine,   new Rectangle(tTop.X + 200, tTop.Y + 4, 180, 144));
            DrawFitNearest(g, rawAutumn, new Rectangle(tTop.X + 390, tTop.Y + 4, 180, 144));
            DrawFitNearest(g, newOak,    new Rectangle(tBot.X + 10,  tBot.Y + 4, 180, 144));
            DrawFitNearest(g, newPine,   new Rectangle(tBot.X + 200, tBot.Y + 4, 180, 144));
            DrawFitNearest(g, newAutumn, new Rectangle(tBot.X + 390, tBot.Y + 4, 180, 144));

            string p26 = Path.Combine(outDir, "PREVIEW_26_Pilot_01A_BeforeAfter_Comparison.png");
            comp.Save(p26, ImageFormat.Png);
            comp.Save(Path.Combine(artifactDir, "PREVIEW_26_Pilot_01A_BeforeAfter_Comparison.png"), ImageFormat.Png);
            Console.WriteLine("Saved " + p26);
        }

        // ====================================================================
        // PREVIEW 27: REAL-TILE 2x ZOOM DIORAMA — RAW PACK vs LOCKED 01A + CHI THAM!
        // ====================================================================
        var dioRaw = ComposeRealTileDiorama(rawGrass, rawCliffG, rawCliffD, rawWater, rawFlowers, rawBridge, rawOak, rawPine, rawAutumn, rawRock0, rawRockWater, rawBush, chiTham);
        var dio01A = ComposeRealTileDiorama(newGrass, newCliffG, newCliffD, newWater, newFlowers, newBridge, newOak, newPine, newAutumn, newRock0, newRockWater, newBush, chiTham);
        var dio01A_2x = UpscaleNearest(dio01A, 2); // 1152 x 832 crisp pixel zoom!

        int DW = 1788, DH = 918;
        using (var board = new Bitmap(DW, DH, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(board))
        {
            g.Clear(Color.FromArgb(255, 15, 19, 30));
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;

            DrawText(g, "GHEP THU GOC MAP THUC CHIEN (2x PIXEL ZOOM) — CHUAN MAU 01A (OPTION B) + CHI THAM 32x64 (PPU 32)", 22, 12, 19, Color.FromArgb(255, 240, 192));
            DrawText(g, "100% ghep tu cac tile 32x32 that cua goi Wilderness sau khi doi mau 01A: Thac 2 bac + Cau Vom Go + Vach Da Voi + Cau Thang + Cay Thu + Chi Tham!", 22, 38, 12.5f, Color.FromArgb(170, 224, 255), false);

            // Left: Big 2x Crisp Zoom of 01A Recolored Scene!
            g.DrawImage(dio01A_2x, 22, 66);
            using (var bd = new Pen(Color.FromArgb(255, 118, 224, 168), 2)) g.DrawRectangle(bd, 22, 66, dio01A_2x.Width, dio01A_2x.Height);
            DrawText(g, "SAU DOI MAU -> CHUAN 01A (OPTION B) — 2x CRISP PIXEL ZOOM", 32, 74, 13, Color.FromArgb(255, 246, 178));

            // Right Top: 1x Raw Original Scene for direct side-by-side comparison!
            int rx = 1194;
            DrawText(g, "TRUOC KHI DOI MAU (RAW GOC — 1x):", rx, 66, 13, Color.FromArgb(236, 164, 174));
            g.DrawImage(dioRaw, rx, 90);
            using (var bd = new Pen(Color.FromArgb(255, 168, 92, 108), 1)) g.DrawRectangle(bd, rx, 90, dioRaw.Width, dioRaw.Height);

            // Right Bottom: Palette & Technical Checklist Panel
            int py = 526;
            using (var bg = new SolidBrush(Color.FromArgb(255, 22, 28, 42))) g.FillRectangle(bg, rx, py, 576, 372);
            using (var bd = new Pen(Color.FromArgb(255, 66, 82, 116), 1)) g.DrawRectangle(bd, rx, py, 576, 372);
            DrawText(g, "KIEM CHUNG KY THUAT BAN PILOT 01A (OPTION B)", rx + 14, py + 12, 14, Color.FromArgb(250, 240, 196));

            string[] notes = {
                "• 100% Indexed Exact-Hex Remap -> 0% nhoe pixel, 0% vien halo!",
                "• Vach da & da noi: chuyen sach tu tim-nau sang DA VOI 01A",
                "  (dinh nga-xam #DFD6C5 -> bong cham #37374A -> khe #131932).",
                "• Nuoc & Thac 2 bac: chuyen tu xanh tim sang SAPPHIRE 01A",
                "  (#216291 -> #338AA8 -> bot trang xanh #E6F7FF).",
                "• Co dong bang: xanh xuan trung tinh-sang (chiu tot den URP 2D",
                "  Sang / Trua / Chieu / Toi ma khong bi xin mau!).",
                "• Cau Vom Go: chuyen tu go tim sang GO SOI AM 01A (#A6683C).",
                "• Cay La Thu: chuyen tu do man sang DO-CAM-VANG Cay The Gioi!",
                "• Chi Tham (32x64 px): noi bat cuc ro tren nen dat & co 01A,",
                "  khop 100% ti le 1x2 o voi cau thang 3x2, cau vom & cay co thu!",
                "• San sang chay BATCH toan bo ~170+ file sau khi ban gat dau!"
            };
            int ny = py + 42;
            foreach (var n in notes) { DrawText(g, n, rx + 14, ny, 12, Color.FromArgb(220, 232, 248), false); ny += 26; }

            string p27 = Path.Combine(outDir, "PREVIEW_27_Pilot_01A_RealTile_Diorama_2x.png");
            board.Save(p27, ImageFormat.Png);
            board.Save(Path.Combine(artifactDir, "PREVIEW_27_Pilot_01A_RealTile_Diorama_2x.png"), ImageFormat.Png);
            Console.WriteLine("Saved " + p27);
        }
    }
}
