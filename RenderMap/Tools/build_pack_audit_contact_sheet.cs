using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;

public static class PackAuditContactSheet
{
    static void DrawText(Graphics g, string text, float x, float y, float size, Color color, bool bold = true)
    {
        using (var font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
        using (var shBr = new SolidBrush(Color.FromArgb(220, 8, 12, 20)))
        using (var fgBr = new SolidBrush(color))
        {
            g.DrawString(text, font, shBr, x + 1, y + 1);
            g.DrawString(text, font, fgBr, x, y);
        }
    }

    static void DrawCard(Graphics g, int x, int y, int w, int h, string title, string subtitle, string badge, Color badgeColor, Action<Graphics, Rectangle> drawContent)
    {
        using (var bg = new SolidBrush(Color.FromArgb(255, 24, 30, 44)))
        using (var bd = new Pen(Color.FromArgb(255, 62, 76, 106), 1))
        {
            g.FillRectangle(bg, x, y, w, h);
            g.DrawRectangle(bd, x, y, w, h);
        }
        // Header strip
        using (var hdr = new SolidBrush(Color.FromArgb(255, 32, 40, 58)))
            g.FillRectangle(hdr, x + 1, y + 1, w - 2, 40);

        DrawText(g, title, x + 10, y + 5, 13, Color.FromArgb(252, 244, 210), true);
        DrawText(g, subtitle, x + 10, y + 22, 11, Color.FromArgb(174, 194, 224), false);

        if (!string.IsNullOrEmpty(badge))
        {
            using (var font = new Font("Segoe UI", 10, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                var sz = g.MeasureString(badge, font);
                int bw = (int)Math.Ceiling(sz.Width) + 10;
                using (var br = new SolidBrush(badgeColor))
                    g.FillRectangle(br, x + w - bw - 8, y + 9, bw, 20);
                using (var fg = new SolidBrush(Color.White))
                    g.DrawString(badge, font, fg, x + w - bw - 3, y + 12);
            }
        }

        // Subtle checkerboard/dark slate backdrop for pixel art legibility
        var contentRect = new Rectangle(x + 8, y + 46, w - 16, h - 54);
        using (var cbg = new SolidBrush(Color.FromArgb(255, 17, 21, 31)))
            g.FillRectangle(cbg, contentRect);

        drawContent(g, contentRect);
    }

    static void DrawFitNearest(Graphics g, string imgPath, Rectangle dst, Rectangle? srcCrop = null)
    {
        if (!File.Exists(imgPath)) return;
        using (var bmp = new Bitmap(imgPath))
        {
            Rectangle src = srcCrop ?? new Rectangle(0, 0, bmp.Width, bmp.Height);
            double sx = (double)dst.Width / src.Width;
            double sy = (double)dst.Height / src.Height;
            double sc = Math.Min(sx, sy);
            int dw = Math.Max(1, (int)Math.Round(src.Width * sc));
            int dh = Math.Max(1, (int)Math.Round(src.Height * sc));
            int dx = dst.X + (dst.Width - dw) / 2;
            int dy = dst.Y + (dst.Height - dh) / 2;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(bmp, new Rectangle(dx, dy, dw, dh), src, GraphicsUnit.Pixel);
        }
    }

    static void DrawSpriteRow(Graphics g, Rectangle area, string[] paths, string[] labels)
    {
        int n = paths.Length;
        int cellW = area.Width / n;
        for (int i = 0; i < n; i++)
        {
            var slot = new Rectangle(area.X + i * cellW + 4, area.Y + 4, cellW - 8, area.Height - 24);
            DrawFitNearest(g, paths[i], slot);
            DrawText(g, labels[i], area.X + i * cellW + 6, area.Bottom - 17, 10, Color.FromArgb(196, 214, 236), false);
        }
    }

    public static void Build(string rawRoot, string outDir, string artifactDir)
    {
        string wTiles = Path.Combine(rawRoot, @"01_Tilesets\01_Tilesets\Wilderness\Tiles");
        string wObj   = Path.Combine(rawRoot, @"01_Tilesets\01_Tilesets\Wilderness\Objects");
        string wCamp  = Path.Combine(rawRoot, @"01_Tilesets\01_Tilesets\Wilderness\Campsite");
        string wCave  = Path.Combine(rawRoot, @"01_Tilesets\01_Tilesets\Wilderness\CaveEntrance");
        string bogObj = Path.Combine(rawRoot, @"01_Tilesets\01_Tilesets\Bog\Objects");
        string props  = Path.Combine(rawRoot, @"02_MapProps_Interactive\02_MapProps_Interactive");
        string caveT  = Path.Combine(rawRoot, @"01_Tilesets\01_Tilesets\Cave\Tiles");
        string finalT = Path.Combine(rawRoot, @"01_Tilesets\01_Tilesets\Final");

        int W = 1920, H = 1480;
        using (var canvas = new Bitmap(W, H, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(canvas))
        {
            g.Clear(Color.FromArgb(255, 14, 18, 28));
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            // Banner
            using (var topBr = new SolidBrush(Color.FromArgb(255, 22, 28, 44)))
                g.FillRectangle(topBr, 0, 0, W, 72);
            DrawText(g, "KIEM DUYET GOI TEXTURE (813 FILES) — BO CHON LOC CHUAN 32x32 PX (PPU 32) DE RENDER MAP OVERWORLD", 24, 14, 21, Color.FromArgb(255, 240, 190), true);
            DrawText(g, "NGUON CHINH: 01_Tilesets/Wilderness/ + Bog/Objects/ + 02_MapProps_Interactive/  |  CHUA DUNG UNITY — BUOC TIEP THEO SE CHINH MAU SANG CHUAN 01A (OPTION B)", 24, 44, 13, Color.FromArgb(164, 220, 255), false);

            Color cCore  = Color.FromArgb(255, 36, 138, 84);
            Color cRecol = Color.FromArgb(255, 186, 122, 34);
            Color cLater = Color.FromArgb(255, 76, 98, 168);
            Color cRej   = Color.FromArgb(255, 168, 48, 56);

            // ================= ROW 1: CORE TERRAIN TILESETS (4 CARDS) =================
            int r1Y = 86, r1H = 315;
            DrawCard(g, 20, r1Y, 456, r1H,
                "1. CO DONG BANG & CO RUNG (TilesGrass)",
                "1024x1024 (32px) — Co sang H2 + Co dam H3, 90/45 do & mep ru",
                "CHON CHINH", cCore,
                (gg, r) => DrawFitNearest(gg, Path.Combine(wTiles, "wildernessTilesGrass.png"), r, new Rectangle(0, 0, 960, 480)));

            DrawCard(g, 490, r1Y, 456, r1H,
                "2. VACH NUI PHU CO 2 TANG (CliffsGrass)",
                "1024x1024 — Vach thap 1T + cao 2-3T, 90/45 do, cau thang",
                "CHON + DOI MAU 01A", cRecol,
                (gg, r) => DrawFitNearest(gg, Path.Combine(wTiles, "wildernessTilesCliffsGrass.png"), r, new Rectangle(0, 0, 840, 720)));

            DrawCard(g, 960, r1Y, 456, r1H,
                "3. DAT MON, VACH DAT & CAT BIEN (Cliffs)",
                "1024x1024 — Duong dat + Vach dat; RECOLOR 1 ban -> Cat Bien!",
                "CHON + RECOLOR CAT", cRecol,
                (gg, r) => DrawFitNearest(gg, Path.Combine(wTiles, "wildernessTilesCliffs.png"), r, new Rectangle(0, 0, 840, 720)));

            DrawCard(g, 1430, r1Y, 470, r1H,
                "4. NUOC, BO DA & THAC 4 FRAME (CliffsWater)",
                "1344x576 — Bo 90/45 do, dao noi, Thac Cao & Bac Thap (4f)",
                "CHON + SAPPHIRE 01A", cRecol,
                (gg, r) => DrawFitNearest(gg, Path.Combine(wTiles, "wildernessTilesCliffsWater.png"), r, new Rectangle(0, 0, 672, 288)));

            // ================= ROW 2: TREES, FLOWERS, BRIDGES & ROCKS (3 CARDS) =================
            int r2Y = 416, r2H = 330;
            DrawCard(g, 20, r2Y, 630, r2H,
                "5. HE CAY CO THU & RUNG DA TANG (32px + TACH *Above)",
                "Soi (5 co), Thong (4 co), Cay La Thu (4 mau) — Khop ti le Chi Tham 32x64",
                "CHON CHINH (22 FILES)", cCore,
                (gg, r) => DrawSpriteRow(gg, r, new[] {
                    Path.Combine(wObj, "wildernessObjectTreeOakElder.png"),
                    Path.Combine(wObj, "wildernessObjectTreeOakMature.png"),
                    Path.Combine(wObj, "wildernessObjectTreePineElder.png"),
                    Path.Combine(wObj, "wildernessObjectTreePineMature.png"),
                    Path.Combine(wObj, "wildernessObjectsTreesAutumnalElderA.png"),
                    Path.Combine(wObj, "wildernessObjectsTreesAutumnalElderB.png")
                }, new[] { "OakElder 6x7T", "OakMat 3x5T", "PineElder 4x7T", "PineMat 2.4x5T", "AutumnA 6x7T", "AutumnB 6x7T" }));

            DrawCard(g, 666, r2Y, 610, r2H,
                "6. CAU VOM GO, CAU VAN PHANG & CAU REU (4 HUONG)",
                "Wilderness/Objects/Bridge* + wildernessTilesBridge (tach lan can *Above)",
                "CHON CHINH (33 FILES)", cCore,
                (gg, r) => DrawSpriteRow(gg, r, new[] {
                    Path.Combine(wObj, "wildernessObjectsBridgeWoodenArchHorizontalBase.png"),
                    Path.Combine(wObj, "wildernessObjectsBridgeWoodenArchVerticalBase.png"),
                    Path.Combine(wObj, "wildernessObjectsBridgeWoodenArchSoutheastBase.png"),
                    Path.Combine(wObj, "wildernessBridgePlankVert00.png"),
                    Path.Combine(wTiles, "wildernessTilesBridge.png")
                }, new[] { "Arch Hor", "Arch Vert", "Arch SE/SW", "Plank Mod", "Mossy Vert" }));

            DrawCard(g, 1292, r2Y, 608, r2H,
                "7. HOA, BUI RAM, DA NOI NUOC 4F & MOM DA VACH",
                "wildernessTilesFlowers + Rocks00..11 (+Shadow) + RockWater (4f) + Outcrops",
                "CHON CHINH (86 FILES)", cCore,
                (gg, r) => {
                    int cellW = r.Width / 5;
                    DrawFitNearest(gg, Path.Combine(wTiles, "wildernessTilesFlowers.png"), new Rectangle(r.X + 4, r.Y + 4, cellW - 8, r.Height - 24), new Rectangle(0, 0, 352, 320));
                    DrawText(gg, "Flowers 32px", r.X + 6, r.Bottom - 17, 10, Color.FromArgb(196, 214, 236), false);
                    string[] rest = {
                        Path.Combine(wObj, "wildernessObjectsPlantsBushHuge.png"),
                        Path.Combine(wObj, "wildernessObjectsRocks00.png"),
                        Path.Combine(wObj, "wildernessRockWater03a.png"),
                        Path.Combine(wObj, "wildernessObjectsCliffOutcroppingsLargeGroundS1.png")
                    };
                    string[] lbls = { "BushHuge", "LandRocks x12", "WaterRock 4f", "CliffOutcrop" };
                    for (int i = 0; i < 4; i++)
                    {
                        DrawFitNearest(gg, rest[i], new Rectangle(r.X + (i + 1) * cellW + 4, r.Y + 4, cellW - 8, r.Height - 24));
                        DrawText(gg, lbls[i], r.X + (i + 1) * cellW + 6, r.Bottom - 17, 10, Color.FromArgb(196, 214, 236), false);
                    }
                });

            // ================= ROW 3: LANDMARKS, BOG WATER DECOR & INTERACTIVE PROPS (3 CARDS) =================
            int r3Y = 762, r3H = 315;
            DrawCard(g, 20, r3Y, 630, r3H,
                "8. SET-PIECES THIEN NHIEN: CUA HANG THAC (8f), TRAI & RUNG THIENG",
                "Wilderness/CaveEntrance (8f) + Campsite + SecludedGrove + SignPost",
                "CHON CHINH", cCore,
                (gg, r) => DrawSpriteRow(gg, r, new[] {
                    Path.Combine(wCave, "wildernessCaveRight.png"),
                    Path.Combine(wCamp, "wildernessCampsiteTent.png"),
                    Path.Combine(wCamp, "wildernessCampsiteFirepit.png"),
                    Path.Combine(rawRoot, @"01_Tilesets\01_Tilesets\Wilderness\SetPieces\wildernessSetPieceSecludedGrove01.png"),
                    Path.Combine(wObj, "wildernessSignPost.png")
                }, new[] { "CaveEntrance 8f", "Campsite Tent", "Firepit", "SecludedGrove", "SignPost" }));

            DrawCard(g, 666, r3Y, 610, r3H,
                "9. BO HO NUOC NGOT & TIEU DAO (Bog/Objects — CUNG HE 32x32!)",
                "Dao noi lon/nho, la sen don/cum, hoa sen nuoc, beo tay, goc cay ven ho",
                "CHON BO TRO HO", cCore,
                (gg, r) => DrawSpriteRow(gg, r, new[] {
                    Path.Combine(bogObj, "bogIslandLarge_a.png"),
                    Path.Combine(bogObj, "bogIslandMedium_a.png"),
                    Path.Combine(bogObj, "bogLilypadsGroupLargeWater_a.png"),
                    Path.Combine(bogObj, "bogFlowerWater01_a.png"),
                    Path.Combine(bogObj, "bogTreeMature01.png")
                }, new[] { "IslandLarge", "IslandMed", "Lilypads", "WaterFlower", "BogTree" }));

            DrawCard(g, 1292, r3Y, 608, r3H,
                "10. TUONG TAC, THU HOACH & ANH SANG (02_MapProps_Interactive)",
                "Bui qua mong/hoa hue hai duoc (anim), Ruong bau 3 huong, Tia nang, Suong mu",
                "CHON BO TRO", cCore,
                (gg, r) => DrawSpriteRow(gg, r, new[] {
                    Path.Combine(props, @"Treasures_And_Harvestables\treasureBerriesClosed.png"),
                    Path.Combine(props, @"Treasures_And_Harvestables\treasureLiliesClosed.png"),
                    Path.Combine(props, @"Treasures_And_Harvestables\charsetTreasureSouthClosed.png"),
                    Path.Combine(props, @"Lighting_And_Atmosphere\pfxWildernessLightingSunBeam.png"),
                    Path.Combine(props, @"Lighting_And_Atmosphere\pfxFog.png")
                }, new[] { "Berries (Anim)", "Lilies (Anim)", "Chest (3 dir)", "SunBeam VFX", "Fog VFX" }));

            // ================= ROW 4: PHASE 2 KEEP + REJECTED + COLOR PALETTE REMAP PLAN =================
            int r4Y = 1092, r4H = 368;
            DrawCard(g, 20, r4Y, 630, r4H,
                "NHOM GIU LAI CHO GIAI DOAN SAU (CUNG HE 32x32 — CHUA DUNG NGAY)",
                "Cave/Tiles (Hang mo & Boss Arena Option C!), Interiors (Noi that nha), Workshop (Xien 3/4)",
                "DE GIAI DOAN SAU", cLater,
                (gg, r) => DrawSpriteRow(gg, r, new[] {
                    Path.Combine(caveT, "caveTilesCliffs.png"),
                    Path.Combine(caveT, "caveTilesWater.png"),
                    Path.Combine(rawRoot, @"01_Tilesets\01_Tilesets\Cave\Objects\caveCrystalFountainOn.png"),
                    Path.Combine(wObj, "wildernessObjectsBuildingFiorasworkshop_main.png")
                }, new[] { "CaveCliffs (Boss C)", "CaveWater (4f)", "CrystalFountain", "Workshop (3/4 skew)" }));

            DrawCard(g, 666, r4Y, 610, r4H,
                "NHOM LOAI BO / KHONG TRON VAO MAP OVERWORLD 32x32!",
                "Final/*.png (He 16px cu vien den tho!), 04_Extra_TiledAtlases (Trung lap nen hong #FF0080)",
                "LOAI BO (KHAC HE)", cRej,
                (gg, r) => DrawSpriteRow(gg, r, new[] {
                    Path.Combine(finalT, "desert.png"),
                    Path.Combine(finalT, "deepwoods.png"),
                    Path.Combine(finalT, "enviroMarshPlains.png"),
                    Path.Combine(rawRoot, @"04_Extra_TiledAtlases\04_Extra_TiledAtlases\Atlas_wildernessTilesCliffsWaterRamps_1.png")
                }, new[] { "Final/desert (16px!)", "deepwoods (16px!)", "MarshPlains (16px)", "Atlas (Magenta Dup)" }));

            DrawCard(g, 1292, r4Y, 608, r4H,
                "KE HOACH CHINH MAU VE CHUAN 01A (OPTION B) + BO SUNG CON THIEU",
                "Truoc khi vao Unity, toan bo bo chon se duoc khoa bang mau dong nhat 01A!",
                "BUOC KE TIEP", cRecol,
                (gg, r) =>
                {
                    int ty = r.Y + 10;
                    Action<string, Color[], Color[]> drawRampCompare = (lbl, srcCols, dstCols) =>
                    {
                        DrawText(gg, lbl, r.X + 10, ty, 11, Color.FromArgb(236, 242, 250), true);
                        ty += 18;
                        int sx = r.X + 10;
                        foreach (var c in srcCols) { using (var br = new SolidBrush(c)) gg.FillRectangle(br, sx, ty, 24, 18); sx += 26; }
                        DrawText(gg, " -> ", sx + 4, ty + 1, 12, Color.FromArgb(255, 224, 118), true);
                        sx += 34;
                        foreach (var c in dstCols) { using (var br = new SolidBrush(c)) gg.FillRectangle(br, sx, ty, 24, 18); sx += 26; }
                        ty += 28;
                    };

                    drawRampCompare("1) Vach da (Tim-nau goc -> Da voi 01A sang + bong cham):",
                        new[] { Color.FromArgb(42,25,42), Color.FromArgb(74,44,59), Color.FromArgb(116,74,80), Color.FromArgb(148,118,92) },
                        new[] { Color.FromArgb(19,25,50), Color.FromArgb(55,55,74), Color.FromArgb(148,139,129), Color.FromArgb(223,214,197) });

                    drawRampCompare("2) Nuoc & Thac (Xanh tim goc -> Ho/Bien Sapphire 01A):",
                        new[] { Color.FromArgb(52,58,112), Color.FromArgb(73,82,143), Color.FromArgb(108,124,186), Color.FromArgb(196,220,255) },
                        new[] { Color.FromArgb(17,38,71), Color.FromArgb(33,98,145), Color.FromArgb(51,138,168), Color.FromArgb(230,247,255) });

                    drawRampCompare("3) Co & Cay (Reu vang goc -> Co xanh xuan trung tinh 01A):",
                        new[] { Color.FromArgb(42,64,48), Color.FromArgb(88,108,58), Color.FromArgb(124,142,72), Color.FromArgb(166,174,90) },
                        new[] { Color.FromArgb(28,56,48), Color.FromArgb(60,106,62), Color.FromArgb(106,158,74), Color.FromArgb(162,204,98) });

                    drawRampCompare("4) Tao nhanh Cat Vang Bien (Recolor tu dat min Wilderness 32px):",
                        new[] { Color.FromArgb(98,74,60), Color.FromArgb(136,108,82), Color.FromArgb(164,134,102) },
                        new[] { Color.FromArgb(173,134,98), Color.FromArgb(212,184,126), Color.FromArgb(236,216,158) });

                    ty += 6;
                    DrawText(gg, "• 100% texture chon loc deu chuan 32x32 (PPU 32), KHONG mixels!", r.X + 10, ty, 11, Color.FromArgb(168, 245, 196), false); ty += 19;
                    DrawText(gg, "• Can bo sung them sau: Dat cay Farm (Kho/Uot), Nha Khoi Dau top-down,", r.X + 10, ty, 11, Color.FromArgb(255, 224, 152), false); ty += 18;
                    DrawText(gg, "  Shipping Bin & Cay The Gioi 14x16 (hoac dung Cay Thu lon lam moc).", r.X + 10, ty, 11, Color.FromArgb(255, 224, 152), false); ty += 19;
                    DrawText(gg, "• Bo da 29 manh Spec02 truoc day van giu lam phuong an du phong!", r.X + 10, ty, 11, Color.FromArgb(184, 212, 245), false);
                });

            Directory.CreateDirectory(outDir);
            Directory.CreateDirectory(artifactDir);
            string outPath = Path.Combine(outDir, "PREVIEW_23_ExternalPack_MapRenderKit_Audit.png");
            canvas.Save(outPath, ImageFormat.Png);
            canvas.Save(Path.Combine(artifactDir, "PREVIEW_23_ExternalPack_MapRenderKit_Audit.png"), ImageFormat.Png);
            Console.WriteLine("Saved " + outPath);
        }
    }
}
