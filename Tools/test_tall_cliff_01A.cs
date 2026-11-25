using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;

public static class TallCliffTest01A
{
    static void BlitTile(Graphics g, Bitmap sheet, int srcCol, int srcRow, int dstCol, int dstRow, int cols = 1, int rows = 1)
    {
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.DrawImage(sheet,
            new Rectangle(dstCol * 32, dstRow * 32, cols * 32, rows * 32),
            new Rectangle(srcCol * 32, srcRow * 32, cols * 32, rows * 32),
            GraphicsUnit.Pixel);
    }

    static void BlitRect(Graphics g, Bitmap src, Rectangle sRect, int dx, int dy)
    {
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.DrawImage(src, new Rectangle(dx, dy, sRect.Width, sRect.Height), sRect, GraphicsUnit.Pixel);
    }

    // Build modular seamless 01A Limestone Stairs of ANY height from the exact 12px step pitch of cliffsGrass (0..2, 7..8)!
    // extraSteps = 0 -> original 3-step short stairs (~40px face)
    // extraSteps = 2 -> 5-step standard 01A stairs (~68-70px face -> matches R17+R21+R22 3-row cliff!)
    // extraSteps = 5 -> 8-step grand mountain stairs (~102px face -> matches R17+R20+R21+R22 4-row cliff!)
    static Bitmap BuildModularStairs(Bitmap cliffsGrass, int extraSteps)
    {
        int w = 96;
        int h = 64 + extraSteps * 12;
        var dst = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(dst))
        {
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            int sx = 0, sy = 7 * 32; // source 3x2 stairs at (0, 224)
            // Top landing + Step 1 (y = 0..27)
            BlitRect(g, cliffsGrass, new Rectangle(sx, sy, w, 28), 0, 0);
            int curY = 28;
            // Repeat alternating authentic 12px steps (Step 1 y=16..28 and Step 2 y=28..40) with zero seam!
            for (int i = 0; i < extraSteps; i++)
            {
                int srcStepY = (i % 2 == 0) ? (sy + 28) : (sy + 16);
                BlitRect(g, cliffsGrass, new Rectangle(sx, srcStepY, w, 12), 0, curY);
                curY += 12;
            }
            // Bottom step + lower shadow riser + stone feet (y = 28..64)
            BlitRect(g, cliffsGrass, new Rectangle(sx, sy + 28, w, 36), 0, curY);
        }
        return dst;
    }

    // 1-Click Option C (Boss Arena — Rung Linh Thu Huyen Ao) swap directly from 01A Option B!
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
            if (g > r + 10 && g > b + 6) // Spring grass/pine -> Emerald-Teal Moss (Option C)
            {
                double sat = (g - Math.Max(r, b)) / 255.0;
                nr = luma * 0.44 + 10 - sat * 10;
                ng = luma * 0.74 + 14 + sat * 18;
                nb = luma * 0.78 + 22 + sat * 12;
            }
            else if (b > r + 18 && b > g) // Sapphire water -> Deep Indigo Moon Lake (Option C)
            {
                nr = r * 0.74 + 22;
                ng = g * 0.56 + 12;
                nb = b * 0.88 + 20;
            }
            else // Sunlit limestone/dirt/wood -> Smoky Purple Basalt (Option C)
            {
                double t = Math.Max(0, Math.Min(1, luma / 225.0));
                nr = r * 0.76 + 18 * (1 - t) + 6 * t;
                ng = g * 0.65 + 10 * (1 - t) + 4 * t;
                nb = b * 0.92 + 30 * (1 - t) + 12 * t;
            }
            db[i]     = (byte)Math.Max(0, Math.Min(255, (int)Math.Round(nb)));
            db[i + 1] = (byte)Math.Max(0, Math.Min(255, (int)Math.Round(ng)));
            db[i + 2] = (byte)Math.Max(0, Math.Min(255, (int)Math.Round(nr)));
            db[i + 3] = a;
        }
        Marshal.Copy(db, 0, dbd.Scan0, len);
        dst.UnlockBits(dbd);
        return dst;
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

    static void DrawText(Graphics g, string text, float x, float y, float size, Color color, bool bold = true)
    {
        using (var font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
        using (var shBr = new SolidBrush(Color.FromArgb(230, 8, 12, 22)))
        using (var fgBr = new SolidBrush(color))
        {
            g.DrawString(text, font, shBr, x + 1, y + 1);
            g.DrawString(text, font, fgBr, x, y);
        }
    }

    static Bitmap RenderDiorama(
        Bitmap grass, Bitmap cliffsGrass, Bitmap cliffsDirt, Bitmap water, Bitmap flowers,
        Bitmap archBridge, Bitmap oakElder, Bitmap pineElder, Bitmap autumnElder,
        Bitmap rock0, Bitmap rockWater, Bitmap bushHuge, Bitmap chiTham,
        int[] cliffRows, int extraStairSteps)
    {
        // cliffRows: e.g. {17, 21, 22} (~70px = 1.1x Chi Tham!) OR {17, 20, 21, 22} (~102px = 1.6x Chi Tham!)
        int TW = 18, TH = 14;
        int cliffStartRow = 3;
        int cliffCount = cliffRows.Length;
        int lowerGroundRow = cliffStartRow + cliffCount; // where lower meadow starts cleanly below cliff feet!

        var stairs = BuildModularStairs(cliffsGrass, extraStairSteps);
        var bmp = new Bitmap(TW * 32, TH * 32, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;

            // 1) Base sunlit meadow grass
            for (int r = 0; r < TH; r++)
                for (int c = 0; c < TW; c++)
                    BlitTile(g, grass, 1 + ((c + r) % 2), 1 + ((c * 3 + r) % 2), c, r);

            BlitTile(g, flowers, 0, 0, 13, 9, 4, 4);
            BlitTile(g, flowers, 0, 4, 0, 11, 4, 1);

            // 2) Tall Cascading Sapphire Waterfall & River (cols 1..7)
            for (int r = 0; r < 3; r++)
                for (int c = 2; c <= 4; c++)
                    BlitTile(g, water, 2, 2, c, r);

            // Place cascading waterfall aligned cleanly with the tall cliff drop!
            BlitTile(g, water, 3, 6, 2, cliffStartRow - 1, 3, 1); // Upper cascade crest
            BlitTile(g, water, 0, 6, 2, cliffStartRow, 3, 3);     // Full tall waterfall (3x3 = 96px!)
            if (cliffCount >= 4)
            {
                // Extra waterfall height row seamlessly repeating middle water stream!
                BlitTile(g, water, 0, 7, 2, cliffStartRow + 1, 3, 1);
                BlitTile(g, water, 0, 6, 2, cliffStartRow + 1, 3, 3);
            }

            int riverStartRow = cliffStartRow + Math.Max(3, cliffCount);
            for (int r = riverStartRow; r < TH; r++)
                for (int c = 2; c <= 6; c++)
                    BlitTile(g, water, 2, 2, c, r);

            // Rocky water banks
            BlitTile(g, water, 0, 0, 1, riverStartRow - 1);
            for (int r = riverStartRow; r < TH; r++) BlitTile(g, water, 1, 2, 1, r);
            BlitTile(g, water, 4, 1, 7, riverStartRow - 1);
            for (int r = riverStartRow; r < TH; r++) BlitTile(g, water, 4, 2, 7, r);
            BlitTile(g, water, 2, 1, 5, riverStartRow - 1);
            BlitTile(g, water, 3, 1, 6, riverStartRow - 1);

            // 3) TALL 01A LIMESTONE CLIFF TERRACE (Left cols 0..1, Right cols 5..17)!
            // Upper plateau grass fill (rows 0..cliffStartRow-1)
            for (int r = 0; r < cliffStartRow; r++)
            {
                BlitTile(g, cliffsGrass, 2, 14, 0, r);
                BlitTile(g, cliffsGrass, 5, 14, 1, r);
                BlitTile(g, cliffsGrass, 0, 14, 5, r);
                for (int c = 6; c < TW; c++)
                    BlitTile(g, cliffsGrass, 2 + (c % 2), 14 + (r % 2), c, r);
            }
            // Stack the modular tall cliff rows!
            for (int i = 0; i < cliffCount; i++)
            {
                int sr = cliffRows[i];
                int dr = cliffStartRow + i;
                // Left gorge wall
                BlitTile(g, cliffsGrass, 2, sr, 0, dr);
                BlitTile(g, cliffsGrass, 5, sr, 1, dr);
                // Right plateau west corner + south wall!
                BlitTile(g, cliffsGrass, 0, sr, 5, dr);
                for (int c = 6; c < TW; c++)
                {
                    if (c >= 10 && c <= 12) continue; // opening for tall limestone stairs!
                    BlitTile(g, cliffsGrass, 1 + ((c + 1) % 4), sr, c, dr);
                }
            }

            // 4) Sunlit Dirt Path with feathery grass edges (upper plateau + lower meadow)
            for (int r = 0; r < cliffStartRow; r++)
            {
                for (int c = 10; c <= 12; c++) BlitTile(g, cliffsDirt, 2 + (c % 2), 2 + (r % 2), c, r);
                BlitTile(g, grass, 6, 5 + (r % 2), 10, r);
                BlitTile(g, grass, 9, 5 + (r % 2), 12, r);
            }

            // Place the modular tall 01A Limestone Stairs dead-flush into the tall cliff opening!
            // Align top landing right at (cliffStartRow * 32 + 6) so treads drop smoothly down to lower ground!
            int stairY = cliffStartRow * 32 + 6;
            // Fill dark cliff shadow backing behind stairs edges so 0px grass pokes through sides
            for (int i = 0; i < cliffCount; i++)
                for (int c = 10; c <= 12; c++)
                    BlitTile(g, cliffsGrass, 2 + (c % 2), cliffRows[i], c, cliffStartRow + i);

            int lowerPathRow = lowerGroundRow;
            for (int r = lowerPathRow - 1; r <= lowerPathRow + 2; r++)
                for (int c = 10; c <= 12; c++)
                    BlitTile(g, cliffsDirt, 2 + (c % 2), 2 + (r % 2), c, r);
            for (int c = 6; c <= 10; c++)
            {
                BlitTile(g, cliffsDirt, 2 + (c % 2), 2, c, lowerPathRow + 1);
                BlitTile(g, cliffsDirt, 2 + (c % 2), 3, c, lowerPathRow + 2);
            }
            // Feathery grass edges around lower path
            BlitTile(g, grass, 6, 5, 10, lowerPathRow);
            BlitTile(g, grass, 9, 5, 12, lowerPathRow);
            BlitTile(g, grass, 9, 6, 12, lowerPathRow + 1);
            BlitTile(g, grass, 9, 7, 12, lowerPathRow + 2);
            BlitTile(g, grass, 7, 7, 11, lowerPathRow + 2);
            BlitTile(g, grass, 8, 7, 10, lowerPathRow + 2);
            for (int c = 7; c <= 9; c++)
            {
                BlitTile(g, grass, 7 + (c % 2), 4, c, lowerPathRow + 1);
                BlitTile(g, grass, 7 + (c % 2), 7, c, lowerPathRow + 2);
            }
            // West bank landing past Arch Bridge
            BlitTile(g, cliffsDirt, 2, 2, 0, lowerPathRow + 1); BlitTile(g, cliffsDirt, 3, 2, 1, lowerPathRow + 1);
            BlitTile(g, cliffsDirt, 2, 3, 0, lowerPathRow + 2); BlitTile(g, cliffsDirt, 3, 3, 1, lowerPathRow + 2);
            BlitTile(g, grass, 7, 4, 0, lowerPathRow + 1); BlitTile(g, grass, 8, 4, 1, lowerPathRow + 1);
            BlitTile(g, grass, 7, 7, 0, lowerPathRow + 2); BlitTile(g, grass, 8, 7, 1, lowerPathRow + 2);

            // Stamp the tall modular stairs cleanly ON TOP of the cliff opening & lower landing!
            g.DrawImage(stairs, new Rectangle(10 * 32, stairY, stairs.Width, stairs.Height));

            // 5) Warm Oak Arched Bridge spanning river right below waterfall!
            g.DrawImage(archBridge, new Rectangle(64, (lowerPathRow + 1) * 32 - 14, archBridge.Width, archBridge.Height));

            // 6) Water rocks, land rock, bush & lush trees!
            g.DrawImage(rockWater, new Rectangle(152, (lowerPathRow + 4) * 32 - 8, rockWater.Width, rockWater.Height));
            g.DrawImage(rockWater, new Rectangle(78,  (lowerPathRow + 5) * 32 - 12, rockWater.Width, rockWater.Height));
            g.DrawImage(rock0,     new Rectangle(256, (lowerPathRow + 3) * 32 - 4, rock0.Width, rock0.Height));
            g.DrawImage(bushHuge,  new Rectangle(416, (lowerPathRow) * 32 + 12, bushHuge.Width, bushHuge.Height));

            g.DrawImage(pineElder,   new Rectangle(448, -76, pineElder.Width, pineElder.Height));
            g.DrawImage(pineElder,   new Rectangle(200, -84, pineElder.Width, pineElder.Height));
            g.DrawImage(oakElder,    new Rectangle(-54, -98, oakElder.Width, oakElder.Height));
            g.DrawImage(autumnElder, new Rectangle(428, (lowerPathRow + 1) * 32 - 14, autumnElder.Width, autumnElder.Height));

            // 7) CHI THAM (32x64 px) standing RIGHT BESIDE THE CLIFF FOOT & STAIRS for exact 1:1 height comparison!
            // Feet aligned at (lowerGroundRow * 32 + 4) so user can directly measure Chi Tham (64px) vs Cliff height!
            g.DrawImage(chiTham, new Rectangle(276, lowerGroundRow * 32 - 54, 32, 64), new Rectangle(0, 0, 32, 64), GraphicsUnit.Pixel);
            // Also show a 2nd reference Chi Tham walking on the path near stairs!
            g.DrawImage(chiTham, new Rectangle(352, (lowerGroundRow + 1) * 32 - 22, 32, 64), new Rectangle(0, 0, 32, 64), GraphicsUnit.Pixel);
        }
        stairs.Dispose();
        return bmp;
    }

    public static void Run(string rawRoot, string pilotDir, string chiThamPath, string outDir, string artifactDir)
    {
        Directory.CreateDirectory(outDir);
        Directory.CreateDirectory(artifactDir);

        string wT = Path.Combine(rawRoot, @"01_Tilesets\01_Tilesets\Wilderness\Tiles");
        string wO = Path.Combine(rawRoot, @"01_Tilesets\01_Tilesets\Wilderness\Objects");

        // Load already-recolored 01A tiles + recolor remaining objects via RecolorPilot01A!
        var grass     = new Bitmap(Path.Combine(pilotDir, "wildernessTilesGrass_01A.png"));
        var cliffG    = new Bitmap(Path.Combine(pilotDir, "wildernessTilesCliffsGrass_01A.png"));
        var cliffD    = new Bitmap(Path.Combine(pilotDir, "wildernessTilesCliffs_01A.png"));
        var water     = new Bitmap(Path.Combine(pilotDir, "wildernessTilesCliffsWater_01A.png"));
        var flowers   = RecolorPilot01A.Recolor(new Bitmap(Path.Combine(wT, "wildernessTilesFlowers.png")), RecolorPilot01A.Profile.FlowersAndPlants);
        var bridge    = RecolorPilot01A.Recolor(new Bitmap(Path.Combine(wO, "wildernessObjectsBridgeWoodenArchHorizontalBase.png")), RecolorPilot01A.Profile.OakWood);
        var oak       = RecolorPilot01A.Recolor(new Bitmap(Path.Combine(wO, "wildernessObjectTreeOakElder.png")), RecolorPilot01A.Profile.TreeOakPine);
        var pine      = RecolorPilot01A.Recolor(new Bitmap(Path.Combine(wO, "wildernessObjectTreePineElder.png")), RecolorPilot01A.Profile.TreeOakPine);
        var autumn    = RecolorPilot01A.Recolor(new Bitmap(Path.Combine(wO, "wildernessObjectsTreesAutumnalElderA.png")), RecolorPilot01A.Profile.TreeAutumnal);
        var rock0     = RecolorPilot01A.Recolor(new Bitmap(Path.Combine(wO, "wildernessObjectsRocks00.png")), RecolorPilot01A.Profile.PureLimestone);
        var rockWater = RecolorPilot01A.Recolor(new Bitmap(Path.Combine(wO, "wildernessRockWater03a.png")), RecolorPilot01A.Profile.WaterAndCliffs);
        var bush      = RecolorPilot01A.Recolor(new Bitmap(Path.Combine(wO, "wildernessObjectsPlantsBushHuge.png")), RecolorPilot01A.Profile.TreeOakPine);
        var chiTham   = new Bitmap(chiThamPath);

        // 1) STANDARD 01A HEIGHT (~72px = 1.12x Chi Tham 64px!): R17 + R21 + R22 (3 tile rows!) + 5-step stairs!
        var dio72  = RenderDiorama(grass, cliffG, cliffD, water, flowers, bridge, oak, pine, autumn, rock0, rockWater, bush, chiTham,
                                   new[] { 17, 21, 22 }, 2);
        // 2) GRAND MOUNTAIN HEIGHT (~102px = 1.6x Chi Tham 64px!): R17 + R20 + R21 + R22 (4 tile rows!) + 7-step stairs!
        var dio102 = RenderDiorama(grass, cliffG, cliffD, water, flowers, bridge, oak, pine, autumn, rock0, rockWater, bush, chiTham,
                                   new[] { 17, 20, 21, 22 }, 4);
        // 3) BONUS 1-CLICK OPTION C BOSS ARENA SWAP on the 72px Tall Cliff diorama!
        var dio72_BossC = SwapToOptionC(dio72);

        // Save modular stairs PNGs for later kit!
        using (var st5 = BuildModularStairs(cliffG, 2)) st5.Save(Path.Combine(outDir, "MODULAR_Stairs_01A_Standard3T_96x88.png"), ImageFormat.Png);
        using (var st7 = BuildModularStairs(cliffG, 4)) st7.Save(Path.Combine(outDir, "MODULAR_Stairs_01A_Grand4T_96x112.png"), ImageFormat.Png);

        // Compose PREVIEW 28: Big 2x Standard 72px (left) + 2x Crop of 102px Grand Mountain (top-right) + 1x Boss C Proof (bottom-right)!
        var dio72_2x = UpscaleNearest(dio72, 2); // 1152 x 896!
        int W = 1810, H = 986;
        using (var board = new Bitmap(W, H, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(board))
        {
            g.Clear(Color.FromArgb(255, 14, 18, 30));
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;

            DrawText(g, "NANG CHIEU CAO VACH DA CHUAN 01A — CHIEU SAU 3D SO TRUC TIEP VOI CHI THAM (64px) O ZOOM 2x!", 22, 12, 19, Color.FromArgb(255, 240, 190));
            DrawText(g, "Dung dung block vach cao co san trong wildernessTilesCliffsGrass (R17..R22) + Cau thang da modular (5 bac & 7 bac) — 100% luoi 32x32!", 22, 38, 12.5f, Color.FromArgb(168, 224, 255), false);

            // Left: BIG 2x Zoom of 72px Standard 01A Cliff (slightly taller than Chi Tham 64px!)
            g.DrawImage(dio72_2x, 22, 68);
            using (var bd = new Pen(Color.FromArgb(255, 118, 232, 174), 2)) g.DrawRectangle(bd, 22, 68, dio72_2x.Width, dio72_2x.Height);
            DrawText(g, "A. VACH CHUAN 01A (~72px = 1.15x CHI THAM — 3 HANG TILE: R17 + R21 + R22 + CAU THANG 5 BAC) — DE XUAT CHINH!", 32, 76, 12.5f, Color.FromArgb(255, 246, 172));

            // Right Top: 2x Focused Zoom of 102px Grand Mountain Cliff (1.6x Chi Tham!)
            int rx = 1196;
            DrawText(g, "B. VACH NUI CAO HUNG VI (~102px = 1.6x CHI THAM — 4 HANG TILE: R17+R20+R21+R22):", rx, 68, 11.5f, Color.FromArgb(255, 220, 142));
            // Crop 296x212 around stairs + cliff + waterfall + Chi Tham and draw at 2x = 592x424!
            var crop102 = new Rectangle(128, 86, 296, 212);
            g.DrawImage(dio102, new Rectangle(rx, 90, 592, 424), crop102, GraphicsUnit.Pixel);
            using (var bd = new Pen(Color.FromArgb(255, 238, 186, 102), 2)) g.DrawRectangle(bd, rx, 90, 592, 424);

            // Right Bottom: 1x Option C Boss Arena Swap Proof on the exact same 72px Tall Cliff!
            DrawText(g, "C. KIEM CHUNG 1-CLICK SWAP SANG OPTION C (MAP BOSS — RUNG LINH THU HUYEN AO):", rx, 526, 11.5f, Color.FromArgb(214, 182, 255));
            // Fit 576x448 cleanly into 592x416!
            g.DrawImage(dio72_BossC, new Rectangle(rx, 548, 576, 416), new Rectangle(0, 16, 576, 416), GraphicsUnit.Pixel);
            using (var bd = new Pen(Color.FromArgb(255, 162, 124, 232), 2)) g.DrawRectangle(bd, rx, 548, 576, 416);

            string p28 = Path.Combine(outDir, "PREVIEW_28_Pilot_01A_CliffHeight_Comparison_2x.png");
            board.Save(p28, ImageFormat.Png);
            board.Save(Path.Combine(artifactDir, "PREVIEW_28_Pilot_01A_CliffHeight_Comparison_2x.png"), ImageFormat.Png);
            Console.WriteLine("Saved " + p28);
        }
    }
}
