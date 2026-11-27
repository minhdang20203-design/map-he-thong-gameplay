# Kho Dữ Liệu Bàn Giao Làm Map `Forge of the Fae` & Bộ Mẫu Đã Duyệt

👉 **ĐỌC TÀI LIỆU TỔNG HỢP ĐẦY ĐỦ TẠI ĐÂY:** **[`../TONG_HOP_MAP_FORGE_OF_THE_FAE.md`](../TONG_HOP_MAP_FORGE_OF_THE_FAE.md)**

## Danh mục 6 thư mục con

1. **[`01_Coordinate_Atlases_And_20Layer_Grammar/`](./01_Coordinate_Atlases_And_20Layer_Grammar/)**:
   - Atlas đánh số lưới `(col, row)` của `wildernessTilesCliffsGrass`, `wildernessTilesCliffs`, `wildernessTilesGrass`, `wildernessTilesCliffsWater`.
   - File `forestPathRiverBend_NoTrees_Blueprint.json` (bản thiết kế JSON đầy đủ 20 lớp của map gốc) & 3 file dump ma trận 2D (`exact_cliff_grids_2d.txt`, `exact_secret_tall_cliffs_2d.txt`, `exact_grass_2d.txt`).
   - Tài liệu giải phẫu 20 lớp: [`ExactOriginal_forestPathRiverBend_01A_Extraction.md`](./01_Coordinate_Atlases_And_20Layer_Grammar/ExactOriginal_forestPathRiverBend_01A_Extraction.md).
2. **[`02_Textures_ForgeOfTheFae_01A_32px/`](./02_Textures_ForgeOfTheFae_01A_32px/)**:
   - Trọn bộ 266 texture `32×32 px` bảng màu `01A` thuần trước khi thay đất Valley.
3. **[`03_Textures_Approved_ValleyV2_GraniteGrey/`](./03_Textures_Approved_ValleyV2_GraniteGrey/)**:
   - **Bộ Texture chính thức đã duyệt (284 file độc lập)**: Đất sỏi mòn `Valley V2 Pebble Trail` + Ô đất cuốc Khô/Ướt `4×4` chuẩn Valley + Đá Xám Granite + Cầu thang đá xám đã khóa bảo vệ màu + Cầu gỗ, hoa cỏ, đạo cụ gốc.
4. **[`04_Original_ForgeOfTheFae_Maps/`](./04_Original_ForgeOfTheFae_Maps/)**:
   - Toàn bộ **24 bản đồ gốc 1:1** trích xuất sạch từ *Forge of the Fae Demo* + bộ map rừng `Wilderness_01A_NoTrees`.
   - Xem toàn bộ 24 map ngay trên GitHub: [`All_Original_ForgeOfTheFae_Maps_Complete.md`](./04_Original_ForgeOfTheFae_Maps/All_Original_ForgeOfTheFae_Maps_Complete.md).
5. **[`05_Approved_Renders_And_V10_Cliffs/`](./05_Approved_Renders_And_V10_Cliffs/)**:
   - Chỉ lưu giữ các bản render đẹp đã được duyệt (`Unity6_Live_Approved/`, `Valley_V2_Approved/`) và bộ đột phá vách núi đa góc độ cao `160px` (`V10_MultiAngle_Cliffs/`).
   - Xem catalog vách núi đa góc độ `V10`: [`V10_MultiAngle_Cliff_Catalog.md`](./05_Approved_Renders_And_V10_Cliffs/V10_MultiAngle_Cliff_Catalog.md).
6. **[`06_Tools_Extractors_And_Unity_Builders/`](./06_Tools_Extractors_And_Unity_Builders/)**:
   - Mã nguồn C# trích xuất dữ liệu map từ `resources.assets`, phân tích ngữ pháp tile, sinh texture `Valley V2`, biên dịch vách `V10` và dựng 20 lớp Tilemap trong Unity 6.
