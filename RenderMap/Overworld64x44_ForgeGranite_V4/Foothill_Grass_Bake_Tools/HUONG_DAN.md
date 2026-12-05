# Công cụ bake cỏ Foothill cho Unity

Bộ này có source bake gốc và bản có thể chạy trên map khác kích thước. Hai lớp dùng hai loại đầu ra.

| Lớp trong Unity | Đầu ra | Đầu vào |
| --- | --- | --- |
| Cỏ động theo gió (WindGrass) | Mesh `CoDong_*.asset` theo chunk 512 px | Danh sách gốc cỏ và hoa trong JSON |
| Cỏ đan liền (BladeField) | Sprite PNG `BladeField_*.png`, `Chunks.json` và `MeadowVariations.png` | Map Tiled JSON và alpha của các lớp cản |

## Bake WindGrass trong Unity

1. Chép `Unity/Editor/FoothillGrassBaker.cs` vào `Assets/Editor`.
2. Mở **Tools → Foothill → Grass Baker**. Chọn `Examples/WindGrassPlacement_64x44.json` để bake bố cục gốc. Kích thước của file gốc là **64×44 ô**.
3. Chọn **Bake WindGrass mesh assets**. Mỗi lần bake tạo một thư mục con mới trong `Assets` hoặc thư mục bạn chọn.
4. Với scene hiện tại, gán mesh theo tên chunk cho hai `MeshFilter` của mỗi chunk WindGrass. Lớp sau chân và lớp trước chân dùng chung mesh, lần lượt dùng material WindGrass và WindGrassAtFeet của project. Với map mới, giữ transform của nhóm mesh tại gốc map. Duy trì `MeadowWind` và cấu hình player/lớp ngọn cỏ như scene hiện tại.

| Thuộc tính vertex WindGrass | Dữ liệu |
| --- | --- |
| `POSITION` | `float3` vị trí local theo world unit, 32 px = 1 unit |
| `TEXCOORD0` | `float2` tọa độ gốc chung của các vertex thuộc một thân hoặc bông |
| `TEXCOORD1` | `float3(t, side, blossom)`. Shader lấy độ cong theo `t²`, `side` là −1 hoặc +1, `blossom` là 0 hoặc 1 |
| `COLOR` | `Color32` (UNorm8 RGBA), gồm sắc độ và alpha |

JSON mới có `widthPx`, `heightPx` và `stems`. Mỗi phần tử có `x`, `y`, `height`, `lean`, `width`, `shade`, `kind`, `gold`. Tọa độ theo pixel từ góc trên trái, `shade` từ 0 đến 1, `kind` từ 0 đến 4 cho cỏ, hoa trắng, tím, hồng và vàng.

## Đổi kích thước map, đường mòn hoặc cụm hoa

Chạy từ thư mục của bộ công cụ. Map Tiled dùng ô 32×32, dạng orthogonal hữu hạn, layer JSON dạng mảng và atlas ảnh có đường dẫn hợp lệ. Đặt tiền tố tên lớp như ví dụ `01` đường, `02` nước, `04` cầu và `05` đá. Lớp trống được hỗ trợ. Bốn lớp mask dùng tile chưa lật hoặc xoay. Tileset dùng dữ liệu nhúng hoặc file JSON `.tsj`.

```powershell
python -m pip install -r Python/requirements.txt
python Python/place_windgrass.py --map Examples/Overworld_64x44_Da_Moi.tmj --out Output/WindGrassPlacement.json --patches Examples/Patches.json
python Python/bake_bladefield.py --map Examples/Overworld_64x44_Da_Moi.tmj --out Output/BladeField
```

- Thay đường dẫn `--map` bằng bản xuất Tiled của map mới. Vị trí sinh cỏ đọc lại alpha của đường, nước, cầu và đá. `Examples/Patches.json` cho thấy cách đặt cụm hoa và bụi cỏ bằng tọa độ pixel. Bỏ `--patches` để chỉ sinh cỏ. Kích thước đi cùng JSON mới và được Unity đọc trực tiếp.
- BladeField bám lại lề đường, bờ nước và vệt cỏ theo alpha của map đầu vào. Các chunk ở rìa giữ kích thước thực.
- Để đặt BladeField vào scene, chép thư mục bake PNG vào `Assets`, kéo `Chunks.json` và material `Foothill/PainterlyBladeField` vào cửa sổ rồi bấm **Place BladeField sprites in active scene**. Tool nhập sprite theo 32 PPU, Point filter và sắp theo tọa độ chunk. Có thể dùng `MeadowVariations.png` với material nền phù hợp.
- Khi đổi map, cập nhật `_MapBounds` trên vật liệu theo vị trí và kích thước map tính bằng world unit. Cập nhật các texture `_BankClear` hoặc `_BankTrim` theo map mới nếu đang dùng chúng. Hai texture này thuộc xử lý riêng của bờ sông.

## Source gốc

`Original/` giữ nguyên các script tìm được từ đợt bake trước. `FlowerPlainsPreview.cs` chứa thuật toán mesh và bước dựng scene thử. `PainterlyMeadowPreview.cs` nhập và đặt PNG. `build_foothill_painterly_grass.py` sinh PNG. Ba script `place_foothill_*.py` sinh bố trí WindGrass qua các phiên bản.

Các bản gốc mang đường dẫn tạm, bố cục 64×44 và logic dựng scene thử. Dùng thư mục `Python/` và `Unity/Editor/` cho workflow chạy thường xuyên. Mesh WindGrass gốc được tái tạo từ JSON trong `Examples/`.


## Kiểm tra

Trên Unity 6000.6.9f1, 12 mesh từ JSON mẫu khớp vertex, UV, màu và chỉ số tam giác của project hiện tại. Đã thử bake mesh trên kích thước mới và nhập một chunk PNG ở 32 PPU. Tool Python sinh lại 12 PNG khớp từng pixel và chạy trên map thử 21×17 ô.
