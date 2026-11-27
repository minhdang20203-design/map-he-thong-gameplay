# TỔNG HỢP KỸ THUẬT LÀM MAP `FORGE OF THE FAE` — CÁC VẤN ĐỀ, DỮ LIỆU GỐC, TEXTURE, QUY TẮC XẾP 20 LỚP & CÁC MẪU ĐÃ DUYỆT

> [!IMPORTANT]
> **Mục đích tài liệu:** Tổng hợp toàn bộ kết quả giải phẫu dữ liệu gốc từ **`Forge of the Fae Demo`**, phân tích thẳng thắn **tất cả các lỗi/vấn đề thẩm mỹ đã gặp phải & cách khắc phục tận gốc**, bảng **kiến trúc xếp chồng 20 lớp Tilemap**, **từ điển tọa độ ghép Tile (`(col, row)`)**, trọn bộ **Texture (`01A` gốc & `Valley V2 + Đá Xám Granite`)**, **24 bản đồ gốc 1:1**, cùng **các bản Render mẫu đẹp đã duyệt & bộ đột phá vách núi đa góc độ `V10`**.
>
> *(Lưu ý: Các bản nháp map tổng bị lỗi góc xéo/răng cưa trước đó đã được lọc bỏ hoàn toàn — kho lưu trữ này chỉ giữ lại dữ liệu chuẩn của game gốc, các bản mẫu đẹp đã được duyệt và bộ mẫu đột phá `V10`.)*

---

## MỤC LỤC NHANH & CẤU TRÚC KHO DỮ LIỆU

Toàn bộ tài nguyên bàn giao nằm gọn trong thư mục [`./ForgeOfTheFae_Complete_Handoff/`](./ForgeOfTheFae_Complete_Handoff/) (hoàn toàn độc lập với `Assets/RPGCore/` và `docs/` của phần chiến đấu):

| Thư mục con | Nội dung chính | Đường dẫn nhanh |
| :--- | :--- | :--- |
| **`01_Coordinate_Atlases_And_20Layer_Grammar`** | 4 ảnh Atlas kẻ lưới tọa độ `(col, row)`, ảnh giải phẫu 4 giai đoạn xếp 20 lớp, file `forestPathRiverBend_NoTrees_Blueprint.json` và 3 file dump ma trận 2D của cỏ & vách núi thật | [`Mở thư mục 01`](./ForgeOfTheFae_Complete_Handoff/01_Coordinate_Atlases_And_20Layer_Grammar/) |
| **`02_Textures_ForgeOfTheFae_01A_32px`** | Trọn bộ **266 file PNG `32×32`** bảng màu `01A` chuẩn trước khi đổi đất Valley (`01_Tiles`, `03_Bridges`, `04_Rocks_And_Cliffs`, `05_Plants`, `06_SetPieces`, `07_ExtractedOriginalProps`) | [`Mở thư mục 02`](./ForgeOfTheFae_Complete_Handoff/02_Textures_ForgeOfTheFae_01A_32px/) |
| **`03_Textures_Approved_ValleyV2_GraniteGrey`** | **Bộ Texture chính thức đã duyệt (284 file độc lập, kéo thẳng vào Unity)**: Đất sỏi mịn `Valley V2 Pebble Trail` + Ô đất cuốc Khô/Ướt chuẩn Valley + Đá xám Granite (`#454956 → #DCE0E4`) + Cầu thang đá xám đã khóa bảo vệ màu | [`Mở thư mục 03`](./ForgeOfTheFae_Complete_Handoff/03_Textures_Approved_ValleyV2_GraniteGrey/) |
| **`04_Original_ForgeOfTheFae_Maps`** | **Trọn bộ 24/24 Map gốc 1:1 sắc nét** của *Forge of the Fae* (9 map rừng Wilderness bỏ cây, 6 map hang Troth, 3 map đầm lầy/đèo tuyết, 6 map thị trấn Seren/Cung điện/WorldMap) + bộ Wilderness màu `01A` | [`Xem Danh Mục 24 Map Gốc`](./ForgeOfTheFae_Complete_Handoff/04_Original_ForgeOfTheFae_Maps/All_Original_ForgeOfTheFae_Maps_Complete.md) |
| **`05_Approved_Renders_And_V10_Cliffs`** | **Các ảnh mẫu đẹp đã được duyệt** (`UNITY6_COMPARE_3DirtPalettes`, `UNITY6_LIVE_01..04`, `VALLEY_V2_PebbleTrail_4Shots`) + **Bộ mẫu vách núi cao đa góc độ `V10`** (`SET_A`, `SET_B` & 5 ảnh góc vách tham chiếu) | [`Xem Catalog Vách V10`](./ForgeOfTheFae_Complete_Handoff/05_Approved_Renders_And_V10_Cliffs/V10_MultiAngle_Cliff_Catalog.md) |
| **`06_Tools_Extractors_And_Unity_Builders`** | Toàn bộ script C# trích xuất `resources.assets`, giải mã tọa độ tile, sinh texture `Valley V2`, biên dịch vách đa góc độ `V10` và dựng 20 lớp Tilemap trên Unity 6 | [`Mở thư mục 06`](./ForgeOfTheFae_Complete_Handoff/06_Tools_Extractors_And_Unity_Builders/) |

---

## PHẦN 1 — TỔNG HỢP CÁC VẤN ĐỀ ĐÃ GẶP PHẢI, NGUYÊN NHÂN GỐC RỄ & CÁCH GIẢI QUYẾT

Khi chuyển từ việc trích xuất/tái hiện từng mảnh map gốc sang tự sinh bản đồ mới quy mô lớn (`448 × 320` ô), chúng ta đã va phải **8 vấn đề cốt lõi** làm giảm tính thẩm mỹ tự nhiên. Dưới đây là bản đúc kết đầy đủ để bất kỳ họa sĩ hay lập trình viên/AI nào làm tiếp đều nắm rõ và không lặp lại lỗi cũ:

### 1. Lỗi góc xéo `45°` răng cưa bậc thang & khối cao nguyên tam giác cân `/\` nhìn giả tạo
- **Triệu chứng:** Khi vẽ đường vách chéo bằng thuật toán đường thẳng (`y = a*x + b`), vách đá bị cắt thành bậc thang `1×1` lởm chởm hoặc tạo ra các khối núi hình nêm tam giác cân nhọn hoắt như đồ họa tự sinh đời cũ.
- **Nguyên nhân gốc rễ:** Áp tư duy hình học phẳng lên bộ tileset được vẽ tay theo cụm địa chất hữu cơ (`4 cột × 7 hàng`). Trong *Forge of the Fae*, **không tồn tại tile mặt đá chéo phẳng 45° kéo dài vô hạn** — mọi đường chéo đều được tạo từ **nhịp điệu lồi – lõm (`S-curve`)**.
- **Cách giải quyết chuẩn game gốc:**
  - Tuyệt đối bỏ đường vách cắt chéo thẳng tắp `45°`.
  - Ghép chuỗi **Mũi đá lồi tròn 4 cột (`Cols 6..9` cho bên trái, `Cols 10..13` cho bên phải)** nối tiếp với **Hõm đá lõm 4 cột (`Cols 18..21` và `Cols 22..25`)**, xen giữa bằng `1–4` cột vách ngang (`Cols 2..3`).
  - Khi đổ dốc chéo gắt (`~50°`, như mẫu `A3`/`A4`), tầng trên và tầng dưới phải **gối chồng đúng 1 cột theo trục X** (`Col 19` trùng cột `Col 13` ở hướng `SW→NE`/`NE→SW`; `Col 24` trùng cột `Col 6` ở hướng `NW→SE`) và cách nhau **`dy = 9` hàng** để mặt đá liền khối 100%, không hở cỏ ở khe nối.

### 2. Lỗi vách núi 2 bên Trái/Phải (`N → S`) chỉ là đường kẻ dọc `|` mảnh khảnh
- **Triệu chứng:** Ở hai rìa Đông/Tây bản đồ, vách núi chạy thẳng đuột từ trên xuống dưới chỉ rộng `1 ô`, nhìn như sợi dây viền thay vì khối núi có trọng lượng.
- **Nguyên nhân gốc rễ:** Chỉ đặt cột đơn `Col 0` hoặc `Col 5` kéo dài hàng chục ô liên tiếp mà không tạo thùy đá nhô ra.
- **Cách giải quyết chuẩn game gốc:**
  - Sườn dọc bắt buộc dùng **cặp 2 cột đầy đặn**: **`Cols 0..1, Rows 12..14`** cho vách bên Trái (nhìn sang Đông) và **`Cols 4..5, Rows 12..14`** cho vách bên Phải (nhìn sang Tây).
  - Đoạn sườn dọc chỉ được phép chạy ngắn **`2–3` hàng bên trong đáy vịnh**, sau đó phải **vươn mũi đá ra/vào từ `8–11` cột** mỗi nhịp `9` hàng (như mẫu `B1` và `B2`), biến vách dọc thành chuỗi bán đảo đá nhấp nhô có chiều sâu.

### 3. Lỗi viền cỏ & bóng tối vuông góc `90°` kiểu Minecraft / răng cưa lưỡi cưa
- **Triệu chứng:** Mảng cỏ sáng (`GrassLight`) và cỏ tối (`GrassShadow`) hiện lên từng ô vuông góc cạnh hoặc rìa xéo hình răng cưa nhỏ, làm cứng toàn bộ mặt đất dù vách đá đã uốn cong.
- **Nguyên nhân gốc rễ:** Dùng nhầm cụm autotile `Cols 0..3, Rows 0..3` trên `wildernessTilesGrass.png`. Cụm này có phần cỏ thụt lùi `6px` vào trong ô và góc bo tròn hẹp, vốn chỉ dùng cho ô vuông nhỏ đặc biệt.
- **Cách giải quyết chuẩn game gốc (đã kiểm chứng trên `exact_grass_2d.txt`):**
  - Chuyển 100% sang bộ **`Flush-Bevel Grass` vát chéo 45° sát mép ô** nằm ở **`Cols 6..9, Rows 4..7`** (`+16` cột = **`Cols 22..25, Rows 4..7`** cho cỏ tối `GrassShadow`).
  - Ở mọi bậc chuyển góc ngoài của đường chéo, đặt thêm **cặp tile bù góc vát `45°`** tại **`Cols 10..11, Rows 7..8`** (`+16` = **`Cols 26..27, Rows 7..8`** cho cỏ tối), kết hợp cụm hạt rêu tản sáng tối `(27..29, 0)` để rìa cỏ/bóng râm chảy mượt như vẽ tay.

### 4. Lỗi chiều cao núi quá thấp so với nhân vật (`Chí Thắm` cao `64px`)
- **Triệu chứng:** Vách đá chỉ cao `2 ô (64px)` ngang bằng chiều cao nhân vật `Chí Thắm (32×64 px)`, khiến dãy núi bao quanh thung lũng trông như bờ kè thấp, thiếu cảm giác hùng vĩ.
- **Cách giải quyết chuẩn game gốc:**
  - Sử dụng bộ **Vách Núi Cao 5 Hàng (`Rows 12..22` trên `wildernessTilesCliffsGrass.png`) = `160px`**, cao gấp **`2.5×` nhân vật `Chí Thắm`** (đúng bộ tile mà *Forge of the Fae* dùng ở `forestPathShadyGlenSecret`, `forestPathCaveEntrance` và `forestPathPanorama`).
  - Giữ lại bộ **Vách Thấp 2 Hàng (`Rows 0..6`, `64px`)** cho bậc thềm ven suối, tiểu đảo giữa hồ và gờ đồi nhỏ (như ở `ShadyGlen` / `RiverBend`).

### 5. Lỗi "hào đất cam" quanh chân vách đá & khe rách dọc `1 ô` tại góc lõm
- **Triệu chứng:** (1) Dưới chân vách núi xám bị viền một dải đất màu cam chói mắt; (2) Tại các góc lõm chuyển hướng, mặt đá bị chém đứt một khe dọc rộng `1 ô`.
- **Nguyên nhân gốc rễ:**
  1. Các tile chân vách (`Row 22`, `Row 18`, mũi tròn) có phần rìa dưới trong suốt (`alpha = 0`). Nếu tắt lớp `GrassLight0` bên dưới khối núi `H1`, phần trong suốt này sẽ lộ thẳng xuống lớp đất nền `L02_Ground0` màu cam.
  2. Stamp góc lõm 4 cột (`Cols 18..21` / `Cols 22..25`) có vùng biên đè lên cột cuối của mũi đá lồi kế bên; nếu ghi chung vào 1 lớp `L08_Cliffs0` thì tile sau sẽ xóa mất tile trước.
- **Cách giải quyết chuẩn game gốc:**
  1. **Luôn bật `L04_GrassLight0` phủ kín bên dưới toàn bộ diện tích núi `H1`** (trừ đúng các ô có đường đất mòn đi vào cầu thang).
  2. Khi đặt stamp trên `L08_Cliffs0` (`Order 7`), nếu ô đó đã có sẵn tile vách, tự động đẩy tile chồng lấp sang lớp **`L09_CliffGrassHack0` (`Order 8`)** và tách toàn bộ gờ lưng núi phía Bắc lên **`L10_NorthCliffs0` (`Order 10`)**.

### 6. Lỗi "lú độ cao" (ảo giác Escher khi chồng nhiều tầng không khép kín) & thang đá bị nhuộm cam
- **Triệu chứng:** Nhìn một hồi không phân biệt được đâu là mặt đất cao, đâu là thung lũng thấp; cầu thang đá bị đổi nhầm sang màu vàng cam của đất Valley.
- **Cách giải quyết:**
  - Mọi khối cao nguyên `H1` bắt buộc là **đa giác khép kín 100% (`Closed Polygon`)**: có mặt vách Nam (`Cliffs0`), hai sườn Đông/Tây khép kín và gờ lưng Bắc (`NorthCliffs0`) bao bọc trọn vẹn mặt cỏ `L12_Mountain_GrassLight1` bên trên.
  - Khi chạy thuật toán đổi màu sang đất `Valley V2`, **khóa bảo vệ vùng cầu thang đá khắc (`x < 96, y >= 224`, tức `Cols 0..2, Rows 7..8` trên `wildernessTilesCliffs.png`)** để cầu thang luôn giữ màu đá xám Granite đồng bộ với vách núi.

### 7. Thiếu mỏm đá chân vách (`CliffOutcroppings`) & gọi sai tên file đá tảng
- **Nguyên nhân & Khắc phục:** Bộ lọc cũ từng bỏ sót từ khóa `"outcroppings"` và gọi tên giả định `wildernessRockLarge01.png`. Tên chuẩn trong gói gốc là **`wildernessObjectsRocks00.png` → `11.png`** (đi kèm cặp bóng bán trong suốt `*Shadow.png`) và **`wildernessObjectsCliffOutcroppingsLarge*` / `Medium*` / `1..11.png`**. Toàn bộ 51 file này đã được đổi màu sang đúng dải **Đá Xám Granite** trong thư mục `03_Textures_Approved_ValleyV2_GraniteGrey/04_Rocks_And_Cliffs/`.

### 8. Đánh giá thẳng thắn về bộ mẫu `V10` mới nhất: Đột phá đã đạt được & Hướng tinh chỉnh tiếp theo
> [!NOTE]
> Trong bộ [`V10_MultiAngle_Cliff_Catalog.md`](./ForgeOfTheFae_Complete_Handoff/05_Approved_Renders_And_V10_Cliffs/V10_MultiAngle_Cliff_Catalog.md), chúng ta đã đạt được **bước đột phá kỹ thuật quan trọng**: giải quyết dứt điểm bài toán ghép vách cao `160px` ở mọi góc nghiêng (`~40°`, `~50°`, vách dọc Trái/Phải uốn chữ `S`, hẻm chữ `U` `180°`, đảo đa thùy) cùng thảm cỏ vát `45°` không còn góc vuông.
>
> **Tuy nhiên, vì sao nhìn tổng thể V10 vẫn chưa đạt độ "thật và tình" 100% như bản trích xuất gốc? Có 3 nguyên nhân mỹ thuật rất rõ để làm tiếp trên PC:**
> 1. **Độ cao `5 hàng (160px)` đang đồng đều suốt chiều dài vách:** Khi toàn bộ dãy núi đều cao đúng `5 ô` từ đầu đến cuối, dải vân đá giữa (`Rows 19..21`) lặp lại tạo cảm giác một bức tường thành đều tăm tắp. Trong *Forge of the Fae* (`Lakeside`, `WestEntrance`, `ShadyGlen`), họa sĩ **luôn phối 2 tầng vách**: dùng **vách thấp `2 hàng (64px, Rows 0..6)`** làm bậc thềm chân đồi nhấp nhô phía trước, rồi lùi vào trong `3–6` ô mới dựng **vách núi cao `5 hàng (160px, Rows 12..22)`**. Sự chênh lệch `64px` xen `160px` chính là chìa khóa phá vỡ cảm giác bức tường đều!
> 2. **Đường đất `Valley V2` cần chảy thành lối mòn dẫn hướng thay vì đốm tròn rời rạc:** Ở V10, các mảng đất sỏi mới chỉ đặt thử thành cụm nhỏ dưới chân núi để kiểm tra độ tương phản đá–đất. Khi ghép vào map thật, đất `Valley V2` phải uốn thành **con đường mòn liên tục ôm sát hõm núi, nối cầu thang, cầu gỗ và bờ nước** disertai hoa cỏ li ti (`wildernessTilesFlowers`) như ở bản `VALLEY_V2_PebbleTrail_4Shots.png`.
> 3. **Cần đan xen khe thác nước xẻ vách & cụm cây che mối chuyển góc:** Thêm thác nước nhiều tầng chảy từ đỉnh `H1` xuống hồ `H0` (`wildernessTilesCliffsWater` `Cols 0..5, Rows 6..8`) và đặt cây cối/bụi dương xỉ tại các điểm giao sườn Bắc – Nam sẽ làm vách núi hòa làm một với rừng.

---

## PHẦN 2 — DỮ LIỆU LÀM MAP & KIẾN TRÚC XẾP CHỒNG 20 LỚP CỦA `FORGE OF THE FAE`

### 2.1. Thông số kỹ thuật gốc từ `Forge of the Fae_Data/resources.assets`
- **Kích thước ô lưới chuẩn:** Mỗi tile là **`32 × 32 px`**.
  - Trong bản build gốc của *Forge of the Fae*, dev để sprite `PPU = 16` kết hợp `Grid.m_CellSize = (2.0, 2.0, 0)` (`16 × 2 = 32 px/cell`).
  - Trong project **Unity 6 URP 2D** của chúng ta, chuẩn hóa thành **`PPU = 32`** kết hợp **`Grid.m_CellSize = (1.0, 1.0, 0)`** → khớp **1:1 tuyệt đối từng pixel (`32 px = 1 Unity unit = 1 ô`)**, không lệch nửa pixel khi cuốc đất hay va chạm vật lý!
- **Chế độ lọc ảnh bắt buộc:** `FilterMode = Point (no filter)`, `Compression = None`, `Generate Mip Maps = false`, Alpha cứng.
- **Ma trận biến đổi ô (`m_TileMatrixArray`):** Unity lưu ma trận `4×4` trên từng ô Tilemap; game gốc thường dùng phép lật ngang (`Scale X = -1`, tức `m00 = -1`) cho một số tile bờ nước và rìa đá để tăng biến thể mà không tốn thêm dung lượng atlas.

### 2.2. Sơ đồ luồng Render 20 Lớp Tilemap + SpriteRenderer Y-Sort

```mermaid
flowchart BT
    subgraph SL0_H0["SortingLayer: Default — Tầng Thấp (Height 0)"]
        L01["Order -5/-1: L01_UnderBridge (Nước chảy ngầm dưới gầm cầu)"]
        L02["Order 0: L02_Ground0 (Đất nền liền mạch Valley V2 64x64)"]
        L03["Order 1: L03_Water0_Anim4f (Sông, hồ, bờ đá nước, thác 4 frame)"]
        L04["Order 2: L04_GrassLight0 (Cỏ sáng vát 45° — PHỦ KÍN CẢ DƯỚI CHÂN NÚI H1)"]
        L05["Order 3: L05_GrassShadow0 (Cỏ tối vát 45° + Bóng đổ chân vách 3-5 ô)"]
        L06["Order 4: L06_GroundStack0 & Cầu ván thấp (Bụi cỏ nhỏ, mép phụ)"]
        L07["Order 5-6: L07_Flowers0 & RockShadows0 (Hoa dại + Bóng đá bán trong suốt)"]
        L08["Order 7: L08_Cliffs0 (Vách đá Nam/Đông/Tây 2 ô hoặc 5 ô + Thang đá xám)"]
        L09["Order 8: L09_CliffGrassHack0 (Lớp đệm chồng mép góc lõm -3/+3 không bị rách vách)"]
        L10["Order 10: L10_NorthCliffs0 (Lớp RIÊNG cho gờ lưng núi hướng Bắc & trụ cầu)"]
        L01 --> L02 --> L03 --> L04 --> L05 --> L06 --> L07 --> L08 --> L09 --> L10
    end

    subgraph SL0_H1["SortingLayer: Default — Đỉnh Núi / Tầng Cao (Height 1)"]
        L11["Order 11: L11_Water1_Anim4f (Hồ/suối đầu nguồn trên đỉnh núi)"]
        L12["Order 12: L12_Mountain_GrassLight1 (Thảm cỏ sáng trên mặt cao nguyên H1)"]
        L13["Order 13: L13_Mountain_GrassShadow1 (Cỏ rêu tối vát 45° trên đỉnh núi)"]
        L14["Order 14-15: L14_GroundStack1, Flowers1 & RockShadows1"]
        L15["Order 16-20: L15_Bridge1 & Decor1 ( Hoa cỏ, chi tiết mặt đỉnh núi)"]
        L11 --> L12 --> L13 --> L14 --> L15
    end

    subgraph SL_TOP["Các SortingLayer Phía Trên (Tương Tác Chiều Sâu Với Nhân Vật)"]
        SLB["SortingLayer: Bridges (Sàn cầu treo / cầu vòm bắc ngang hẻm núi)"]
        SLO["SortingLayer: Objects — Custom Axis Y-Sort (0, 1, 0)\nNhân vật Chí Thắm + Đá tảng Rocks00..11 + Mỏm đá CliffOutcroppings + Cây cối + Rương"]
        SLOH["SortingLayer: Overhead (Lan can trên của cầu treo, tán cây che trên đầu)"]
        SLB --> SLO --> SLOH
    end

    L10 --> L11
    L15 --> SLB
```

### 2.3. Giải phẫu trực quan 4 giai đoạn ghép 20 lớp trên map gốc `forestPathRiverBend`

![Giải phẫu 4 giai đoạn xếp 20 lớp Tilemap thật của Forge of the Fae](./ForgeOfTheFae_Complete_Handoff/01_Coordinate_Atlases_And_20Layer_Grammar/EXACT_06_4Stage_LayerBreakdown_01A.png)

### 2.4. Bảng quy chuẩn chi tiết từng lớp (Áp dụng trực tiếp trong Unity 6)

| STT | Tên Lớp (`GameObject`) | `SortingLayer` | `Order` | Tileset / Sprite nguồn | Quy tắc sống còn khi dựng Map |
| :-: | :--- | :--- | :-: | :--- | :--- |
| 01 | `L01_UnderBridge` | `Default` | `-5` | `wildernessTilesCliffsWater` | Lót nước dưới chân cầu thấp để không lộ đất ở khe ván cầu. |
| 02 | `L02_Ground0` | `Default` | `0` | `wildernessTilesCliffs` `(2..3, 2..3)` | Lát lặp chu kỳ `2×2` (`x % 2`, `y % 2`) tạo nền đất sỏi `64×64` liền mạch không thấy vết ghép. |
| 03 | `L03_Water0_Anim4f` | `Default` | `1` | `wildernessTilesCliffsWater` | Ghép bờ đá chạm nước (`Rows 0..5`), thác chảy (`Cols 0..5, Rows 6..8`), đảo đá nhỏ (`Cols 15..20`). |
| 04 | **`L04_GrassLight0`** | `Default` | `2` | `wildernessTilesGrass` `(Cols 0..15)` | **BẮT BUỘC phủ xuyên suốt bên dưới cả vùng chân núi `H1`** để không bao giờ lộ hào đất cam! |
| 05 | `L05_GrassShadow0` | `Default` | `3` | `wildernessTilesGrass` `(Cols 16..31)` | Tịnh tiến `+16` cột so với cỏ sáng; luôn đổ bóng râm dày `3–5` ô phía Nam mọi vách núi cao. |
| 06 | `L06_GroundStack0` | `Default` | `4` | `wildernessTilesGrass` `(13..15, 2)` | Đặt ngọn cỏ lẻ tưa tự nhiên trên nền cỏ sáng/tối & mặt cầu ván thấp (`wildernessTilesBridge`). |
| 07 | `L07_Flowers0` | `Default` | `5` | `wildernessTilesFlowers` | Rải cụm hoa vàng bồ công anh, hoa tím dọc sườn đồi và hai đầu cầu (như `ShadyGlen`). |
| — | *(Shadow Sprites H0)* | `Default` | `6` | `wildernessObjectsRocks*Shadow` | Luôn đặt bóng bán trong suốt ở `Order 6` (dưới tảng đá chính) để bóng ôm sát cỏ/đất. |
| 08 | **`L08_Cliffs0`** | `Default` | `7` | `CliffsGrass` + `Cliffs` | Chứa mặt vách đá chính (thấp `Rows 0..6` hoặc cao `Rows 12..22`) + cầu thang đá `(0..2, 7..8)`. |
| 09 | **`L09_CliffGrassHack0`** | `Default` | `8` | `wildernessTilesCliffsGrass` | **Lớp cứu cánh góc lõm:** Mọi ô giao thoa giữa 2 stamp vách nối tiếp phải ghi vào lớp này thay vì đè lên `L08`. |
| 10 | **`L10_NorthCliffs0`** | `Default` | `10` | `CliffsGrass` `(Rows 0..4)` | **Tách riêng 100% gờ lưng núi phía Bắc** (`Cols 2..3`, `6..9`, `11..14`, vịnh Bắc `15..20, 3..4`) để không bao giờ cắt vào mặt vách Nam. |
| 11 | `L11_Water1_Anim4f` | `Default` | `11` | `wildernessTilesCliffsWater` | Hồ nước, suối nguồn nằm trên mặt cao nguyên `H1`. |
| 12 | `L12_Mountain_GrassLight1` | `Default` | `12` | `wildernessTilesGrass` `(Cols 0..15)` | Thảm cỏ sáng phủ mặt đỉnh núi `H1` (chỉ nằm gọn bên trong đa giác khép kín của núi). |
| 13 | `L13_Mountain_GrassShadow1`| `Default` | `13` | `wildernessTilesGrass` `(Cols 16..31)` | Mảng cỏ rêu tối vát `45°` tạo chiều sâu trên mặt đỉnh núi `H1`. |
| 14 | `L14_Mountain_GroundStack1`| `Default` | `14` | `Grass` + `Flowers` | Ngọn cỏ & hoa dại trên đỉnh núi `H1` (+ bóng đá `H1` ở `Order 15`). |
| 15 | `L15_Bridge1` / `Bridges` | `Bridges` | `0..16`| `03_Bridges/*` | Sàn cầu treo gỗ bắc từ đỉnh `H1` bên này sang đỉnh `H1` bên kia (nhân vật đi dưới gầm cầu ở `H0` hoặc đi trên mặt cầu ở `H1`). |
| 16–19 | `Objects` *(Y-Sorted)* | `Objects` | `0` | `Rocks00..11`, `CliffOutcroppings*`, `Plants`, `Chi Tham` | Bật `TransparencySortMode.CustomAxis (0, 1, 0)` trong URP 2D Renderer để nhân vật đứng trước/sau đá tảng, bụi cây tự động theo trục Y. |
| 20 | `Overhead` | `Overhead` | `0..10`| `*Above.png`, Tán cây | Lan can phía Bắc cầu treo, ngọn cây che trên đầu nhân vật khi đi ngang qua. |

> **File JSON mẫu trích xuất nguyên bản cả 20 lớp của `forestPathRiverBend`:** [`forestPathRiverBend_NoTrees_Blueprint.json`](./ForgeOfTheFae_Complete_Handoff/01_Coordinate_Atlases_And_20Layer_Grammar/forestPathRiverBend_NoTrees_Blueprint.json) — có thể đọc bằng C# để kiểm tra tọa độ thực của bất kỳ ô nào trong game gốc.

---

## PHẦN 3 — TỪ ĐIỂN TỌA ĐỘ TILE (`TILE COORDINATE GRAMMAR`) & BỘ ATLAS TRA CỨU

> **Quy ước hệ tọa độ Atlas:** Cột `col` tính từ **trái sang phải (`0, 1, 2...`)**, Hàng `row` tính từ **trên đỉnh ảnh xuống dưới (`0, 1, 2...`)**, mỗi ô đúng **`32 × 32 px`**.

### 3.1. Atlas 1 — Cỏ Sáng & Cỏ Bóng Râm Vát 45° (`wildernessTilesGrass.png`)

![Atlas lưới tọa độ wildernessTilesGrass.png](./ForgeOfTheFae_Complete_Handoff/01_Coordinate_Atlases_And_20Layer_Grammar/ATLAS_Grass_Grid.png)

- **Nửa trái (`Cols 0..15`)** là Cỏ Sáng (`GrassLight`), **Nửa phải (`Cols 16..31`)** là Cỏ Bóng Râm (`GrassShadow`, chỉ cần cộng **`col + 16`**!):
  - **Lõi cỏ liền bên trong:** `(1..2, 1..2)` (cỏ sáng) | `(17..18, 1..2)` + hạt rêu lốm đốm **`(27..29, 0)`** (cỏ tối).
  - **Viền thẳng 4 hướng (Dùng bộ `Flush-Bevel` `Cols 6..9, Rows 4..7` — KHÔNG dùng `Cols 0..3, Rows 0..3`):**
    - Mép Bắc (`cỏ ở dưới, đất ở trên`): `(7, 7)` hoặc `(8, 7)` *(Cỏ tối: `23,7` / `24,7`)*
    - Mép Nam (`cỏ ở trên, đất ở dưới`): `(7, 4)` hoặc `(8, 4)` *(Cỏ tối: `23,4` / `24,4`)*
    - Mép Tây (`cỏ bên phải, đất bên trái`): `(9, 5)` hoặc `(9, 6)` *(Cỏ tối: `25,5` / `25,6`)*
    - Mép Đông (`cỏ bên trái, đất bên phải`): `(6, 5)` hoặc `(6, 6)` *(Cỏ tối: `22,5` / `22,6`)*
  - **4 góc lồi `45°` (`Outer Convex Corners`):**
    - Tây Bắc `NW`: **`(9, 7)`** | Đông Bắc `NE`: **`(6, 7)`** | Tây Nam `SW`: **`(9, 4)`** | Đông Nam `SE`: **`(6, 4)`** *(cộng `+16` cho cỏ tối)*.
  - **4 góc lõm bù chéo `45°` (`Inner Diagonal Caps` — Bí quyết xóa sạch răng cưa vuông!):**
    - Lõm `NW` (khuyết góc Tây Bắc): **`(11, 8)`** *(Cỏ tối: `27, 8`)*
    - Lõm `NE` (khuyết góc Đông Bắc): **`(10, 8)`** *(Cỏ tối: `26, 8`)*
    - Lõm `SW` (khuyết góc Tây Nam): **`(11, 7)`** *(Cỏ tối: `27, 7`)*
    - Lõm `SE` (khuyết góc Đông Nam): **`(10, 7)`** *(Cỏ tối: `26, 7`)*
  - **Ngọn cỏ lẻ trang trí (`GroundStack`):** `(13..15, 2)` và `(11..14, 0..1)`.

---

### 3.2. Atlas 2 — Vách Đá Cỏ Cao 5 Hàng & Thấp 2 Hàng (`wildernessTilesCliffsGrass.png`)

![Atlas lưới tọa độ wildernessTilesCliffsGrass.png](./ForgeOfTheFae_Complete_Handoff/01_Coordinate_Atlases_And_20Layer_Grammar/ATLAS_CliffsGrass_Grid.png)

Sheet này chia làm **2 tầng rõ rệt**:
1. **Nửa trên (`Rows 0..11`) — Vách Đá Thấp `2 hàng (64px)` & Gờ Lưng Núi Phía Bắc (`NorthCliffs0`):**
   - **Vách Nam thấp thẳng (`1..N` cột):** Gờ cỏ đỉnh `(2..3, 3)`, mặt đá giữa `(2..3, 4)`, chân đá chạm cỏ `(2..3, 5)`.
   - **Mũi lồi thấp Trái / Phải (`4 cột × 7 hàng`):** Trái `Cols 6..9, Rows 0..6` | Phải `Cols 10..13, Rows 0..6`.
   - **Gờ Lưng Núi Phía Bắc (`L10_NorthCliffs0` — dùng chung cho cả núi thấp lẫn núi cao `5 hàng`!):**
     - Lưng Bắc ngang thẳng: **`(2..3, 0..1)`**
     - Vòm lưng Bắc uốn lồi sang Trái (`dy = +2`): **`Cols 6..9, Rows 0..2`**
     - Vòm lưng Bắc uốn lồi sang Phải (`dy = -2`): **`Cols 11..14, Rows 0..2`**
     - Vịnh lưng Bắc lõm xuống Trái / Phải: **`Cols 15..17, Rows 3..4`** và **`Cols 18..20, Rows 3..4`**.

2. **Nửa dưới (`Rows 12..22`) — Vách Núi Cao `5 hàng (160px > 2.5× nhân vật)`:**
   - **Tường sườn dọc 2 bên (Bắt buộc đi theo cặp 2 cột dày):**
     - Vách bên Trái (nhìn sang Đông): **`Cols 0..1, Rows 12..14`** (lặp theo chu kỳ 3 hàng).
     - Vách bên Phải (nhìn sang Tây): **`Cols 4..5, Rows 12..14`** (lặp theo chu kỳ 3 hàng).
   - **Vách mặt Nam thẳng (`5 hàng` từ đỉnh xuống chân):**
     - Hàng đỉnh gờ cỏ: `(2..3, 17)` → Thân đá trên: `(2..3, 19)` → Thân đá giữa: `(2..3, 20)` → Thân đá dưới: `(2..3, 21)` → Chân vách chạm cỏ: **`(2..3, 22)`**.
   - **Mũi Đá Lồi Tròn 3D (`Convex Rounded Nose` — rộng `4 cột × 10 hàng`):**
     - **Mũi lồi bên Trái (`SW Nose`):** **`Cols 6..9`**, các hàng `[12, 13, 14, 15, 16, 17, 19, 20, 21, 22]` (bỏ hàng 18 vì hàng 18 là rìa kết thúc cho vách 4 hàng).
     - **Mũi lồi bên Phải (`SE Nose`):** **`Cols 10..13`**, các hàng `[12, 13, 14, 15, 16, 17, 19, 20, 21, 22]`.
   - **Hõm Đá Lõm Chuyển Bậc (`Concave Cliff Step` — rộng `4 cột × 7 hàng`, ghi phần chồng sang `L09_CliffGrassHack0`):**
     - **Hõm lõm dốc từ cao Trái xuống thấp Phải (`SW → NE`):** **`Cols 18..21, Rows 12..18`**.
     - **Hõm lõm dốc từ thấp Trái lên cao Phải (`NW → SE`):** **`Cols 22..25, Rows 12..18`**.

---

### 3.3. Atlas 3 — Nền Đất, Vách Đất & Cầu Thang Đá Khắc (`wildernessTilesCliffs.png`)

![Atlas lưới tọa độ wildernessTilesCliffs.png](./ForgeOfTheFae_Complete_Handoff/01_Coordinate_Atlases_And_20Layer_Grammar/ATLAS_Cliffs_Grid.png)

- **Nền đất sỏi liền mạch `64×64` (`Valley V2 Pebble Trail`):** **`Cols 2..3, Rows 2..3`** (4 ô lát xen chẵn/lẻ `(2 + (x&1), 2 + (y&1))` trên `L02_Ground0`).
- **Cầu Thang Đá Xám Khắc Vào Vách (`3 cột` rộng):** **`Cols 0..2, Rows 7..8`** (lặp phần bậc giữa `Row 7` hoặc `Row 8` theo chiều cao vách để khớp cả vách thấp `2 ô` lẫn vách cao `5 ô`; đã bảo vệ giữ nguyên màu đá xám Granite).
- **Vách đá chân chạm đất (khi dưới chân vách là đường đất thay vì thảm cỏ):** Cùng bố cục cột như `CliffsGrass` để nối mượt từ đoạn chân cỏ sang đoạn chân đất.

---

## PHẦN 4 — BỘ TEXTURE ĐÃ DUYỆT: `VALLEY V2 PEBBLE TRAIL` + `ĐÁ XÁM GRANITE`

Dựa trên bảng tham khảo màu đất gốc của map `Valley` do bạn cung cấp, chúng ta đã giữ nguyên 100% độ ấm vàng nâu hài hòa của Valley nhưng nâng cấp chi tiết hạt đất sỏi mịn sắc nét ở độ phân giải `32×32 px`, đồng thời đưa toàn bộ hệ đá về tông **Xám Granite tự nhiên**:

![Bảng tham chiếu gốc đất nền & ô đất cuốc Khô/Ướt của Valley](./ForgeOfTheFae_Complete_Handoff/03_Textures_Approved_ValleyV2_GraniteGrey/Swatches_And_Reference/Valley_Reference_Soil_And_Dirt_Spec.jpg)

| Hạng mục Texture | Dải mã màu Hex chuẩn | Vị trí file trong `03_Textures_Approved_ValleyV2_GraniteGrey/` |
| :--- | :--- | :--- |
| **Đất nền sỏi mòn `Valley V2 Pebble Trail`** | `#E19D1D` • `#CB8724` • `#BE811D` • `#B67A29` • `#9E6313` | `01_Tiles/wildernessTilesCliffs.png` (`Cols 2..3, Rows 2..3`) |
| **Ô đất đã cuốc (Khô) — `4×4` Autotile** | `#DB913D` • `#BC7B2F` • `#A86726` • `#8F511F` • `#753F18` | `01_Tiles/FARM_Soil_01A_Dry_16tile.png` |
| **Ô đất đã tưới nước (Ướt) — `4×4` Autotile** | `#8B522F` • `#764224` • `#63351C` • `#4D2613` • `#3A1B0D` | `01_Tiles/FARM_Soil_01A_Wet_16tile.png` |
| **Đá Xám Granite (Vách núi, Thang, Tảng đá, Mỏm đá)** | Sáng `#DCE0E4 → #BFC5CE → #9AA2AE` • Tối `#6E7584 → #454956` | `01_Tiles/wildernessTilesCliffs*.png` & `04_Rocks_And_Cliffs/*.png` |
| **Cỏ 3 Sắc Độ & Nước Sapphire `01A`** | Cỏ `#88BA56 → #5E9848 → #2F5C3B` • Nước `#18416E → #338AA8` | `01_Tiles/wildernessTilesGrass.png` & `wildernessTilesCliffsWater.png` |

### So sánh trực quan 4 phiên bản nâng cấp vân đất Valley (Bản `V2 Pebble Trail` được chọn chính thức)

![So sánh 4 phiên bản vân đất Valley trên mảnh bản đồ chuẩn](./ForgeOfTheFae_Complete_Handoff/05_Approved_Renders_And_V10_Cliffs/Valley_V2_Approved/VALLEY_COMPARE_01_ExactCrop_4Versions.png)

![Soi chi tiết pixel 2x và khu luống đất cuốc Khô/Ướt chuẩn Valley](./ForgeOfTheFae_Complete_Handoff/05_Approved_Renders_And_V10_Cliffs/Valley_V2_Approved/VALLEY_COMPARE_02_StarterFarm_4Versions.png)

---

## PHẦN 5 — CÁC BẢN RENDER MẪU ĐẸP ĐÃ DUYỆT & BỘ ĐỘT PHÁ VÁCH NÚI `V10`

### 5.1. Bản Render Trực Tiếp Trong Unity 6 (`URP 2D` • `PPU 32` • Bố Cục Chuẩn Game Gốc)
*(Bản render được đánh giá ưng ý nhất về độ hòa quyện giữa bờ đá nước, thác chảy, cỏ rêu, đường sỏi và nhân vật `Chí Thắm`)*

![Render thật trong Unity 6 URP 2D — So sánh tông đất & góc chơi game thật cùng Chí Thắm](./ForgeOfTheFae_Complete_Handoff/05_Approved_Renders_And_V10_Cliffs/Unity6_Live_Approved/UNITY6_COMPARE_3DirtPalettes.png)

### 5.2. Bản Chốt `Valley V2 Pebble Trail` Trên 4 Bối Cảnh Gameplay Thực Tế
*(Gồm: Bờ hồ & thác nhỏ • Khu nông trại đất cuốc Khô/Ướt `5×5` & `1×1` • Cầu gỗ qua sông • Cầu treo & thung lũng hoa `ShadyGlen`)*

![Bản chốt VALLEY_V2_PebbleTrail_4Shots trên 4 góc chơi game Unity 6](./ForgeOfTheFae_Complete_Handoff/05_Approved_Renders_And_V10_Cliffs/Valley_V2_Approved/VALLEY_V2_PebbleTrail_4Shots.png)

> **Lưu ý khi dựng map chính thức trong Unity:** Luôn bổ sung đầy đủ các chi tiết sinh động như khung số 4 (`ShadyGlen`): thảm hoa vàng bồ công anh rải tự nhiên trước cầu, hoa chuông tím sát vách đá, bụi dương xỉ, nấm nhỏ và các cụm đảo cỏ tròn 2 tầng dưới chân thung lũng.

### 5.3. Bộ Đột Phá Vách Núi Cao Đa Góc Độ `V10` (`160px > 2.5× Nhân Vật` • Cỏ Vát `45°`)
Chi tiết từng mẫu và đối chiếu với 5 ảnh góc vách gốc xem tại: [`V10_MultiAngle_Cliff_Catalog.md`](./ForgeOfTheFae_Complete_Handoff/05_Approved_Renders_And_V10_Cliffs/V10_MultiAngle_Cliff_Catalog.md).

#### Bảng A — 4 Góc Chéo & Dốc Xiên Uốn Lượn (`SW→NE ~40°`, `NW→SE ~40° + Mũi Rương Báu`, `NE→SW ~50°`, `NW→SE ~50°`)
![Bảng A: 4 góc chéo uốn lượn 1:1](./ForgeOfTheFae_Complete_Handoff/05_Approved_Renders_And_V10_Cliffs/V10_MultiAngle_Cliffs/V10_CLIFF_SET_A_4SlantedAngles_1to1.png)

#### Bảng B — Vách 2 Bên (`Trái N→S`, `Phải N→S`), Hẻm Núi Chữ `U` `180°` & Đảo Cao Nguyên Đa Thùy
![Bảng B: Vách 2 bên, hẻm chữ U & cao nguyên đa thùy 1:1](./ForgeOfTheFae_Complete_Handoff/05_Approved_Renders_And_V10_Cliffs/V10_MultiAngle_Cliffs/V10_CLIFF_SET_B_SideWalls_And_Canyons_1to1.png)

---

### 5.4. Trích Xuất Gốc `1:1` & Trọn Bộ 24 Map Gốc Của `Forge of the Fae`

![Soi cận cảnh 1:1 4 góc địa hình chuẩn của forestPathRiverBend bảng màu 01A](./ForgeOfTheFae_Complete_Handoff/01_Coordinate_Atlases_And_20Layer_Grammar/EXACT_05_01A_4Closeups_1to1.png)

- Xem trực tiếp toàn bộ **24 bản đồ gốc 1:1** (kèm kích thước & mô tả từng map) tại: **[`All_Original_ForgeOfTheFae_Maps_Complete.md`](./ForgeOfTheFae_Complete_Handoff/04_Original_ForgeOfTheFae_Maps/All_Original_ForgeOfTheFae_Maps_Complete.md)**.
- Xem giải phẫu chi tiết map mẫu `forestPathRiverBend` tại: **[`ExactOriginal_forestPathRiverBend_01A_Extraction.md`](./ForgeOfTheFae_Complete_Handoff/01_Coordinate_Atlases_And_20Layer_Grammar/ExactOriginal_forestPathRiverBend_01A_Extraction.md)**.

---

## PHẦN 6 — HƯỚNG DẪN DÙNG NGAY KHI MỞ TRÊN PC / PHIÊN LÀM VIỆC TIẾP THEO

1. **Kéo bộ Texture đã duyệt vào Unity 6:**
   - Copy toàn bộ các thư mục con (`01_Tiles`, `03_Bridges`, `04_Rocks_And_Cliffs`, `05_Plants_Flowers_Mushrooms`, `06_SetPieces_Campsite_CaveEntrance`, `07_ExtractedOriginalProps`) từ [`03_Textures_Approved_ValleyV2_GraniteGrey/`](./ForgeOfTheFae_Complete_Handoff/03_Textures_Approved_ValleyV2_GraniteGrey/) vào `Assets/_Project/Art/Tilesets/Overworld_01A_32px/`.
2. **Dựng hệ thống 20 lớp Tilemap & Nước động 4 khung:**
   - Sử dụng [`Overworld448_20LayerBuilder.cs`](./ForgeOfTheFae_Complete_Handoff/06_Tools_Extractors_And_Unity_Builders/Unity6_20Layer_Scripts/Overworld448_20LayerBuilder.cs) và [`WaterRockAnimator2D.cs`](./ForgeOfTheFae_Complete_Handoff/06_Tools_Extractors_And_Unity_Builders/Unity6_20Layer_Scripts/WaterRockAnimator2D.cs) để tự động sinh cấu trúc `Grid (CellSize 1×1, PPU 32)` cùng đúng 20 lớp `SortingLayer` / `SortingOrder`.
3. ** Ghép địa hình đạt 100% thẩm mỹ như game gốc:**
   - Dùng các hàm stamp vách đa góc độ + cỏ vát `45°` trong [`render_v10_cliff_catalog.cs`](./ForgeOfTheFae_Complete_Handoff/06_Tools_Extractors_And_Unity_Builders/render_v10_cliff_catalog.cs), kết hợp **phối 2 tầng vách (`2 hàng = 64px` ở thềm chân đồi + `5 hàng = 160px` ở dãy núi chính)** và nối đường mòn sỏi `Valley V2` uốn lượn liên hoàn như trong bản [`VALLEY_V2_PebbleTrail_4Shots.png`](./ForgeOfTheFae_Complete_Handoff/05_Approved_Renders_And_V10_Cliffs/Valley_V2_Approved/VALLEY_V2_PebbleTrail_4Shots.png).
