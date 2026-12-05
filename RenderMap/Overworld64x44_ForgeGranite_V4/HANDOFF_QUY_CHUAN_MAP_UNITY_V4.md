# BÀN GIAO TỔNG HỢP & QUY CHUẨN DỰNG MAP UNITY 6 (`Overworld64x44` Forge Granite V4 → Mở Rộng `192×128` Co-op 4 Người)

> **Ngày cập nhật:** `2026-12-05`  
> **Trạng thái hoàn thành:** ✅ Đã hoàn thiện & kiểm chứng Live 1:1 trong **Unity `6000.6.9f1` (URP 2D)** bản **`Overworld64x44` ghép đá sông Forge Granite V4** (**0 px rò cỏ–nước**, **0 lỗi compile/shader**, giữ nguyên **100%** cỏ nắng, hoa, cỏ động, dòng chảy, cầu gỗ & ánh sáng gốc).  
> **Bản vẽ mục tiêu kế tiếp đã được chủ dự án duyệt:** Mở rộng trực tiếp từ lõi `Overworld64x44` lên map **Co-op 4 người `192 × 128` ô** (đồng bằng thoáng, **bỏ núi**, **bỏ khu Cây Thế Giới**, **gọn 1 trục sông + 1 Hồ Thung Lũng + 1 Ao Nông Trại**).

---

## 0. Prompt mẫu copy-paste để bàn giao ngay cho GPT / phiên AI mới

```text
Hãy đọc kỹ file `RenderMap/Overworld64x44_ForgeGranite_V4/HANDOFF_QUY_CHUAN_MAP_UNITY_V4.md` đầu tiên, xem các ảnh kiểm chứng trong `RenderMap/Overworld64x44_ForgeGranite_V4/Blueprints_And_Verification/` và kiểm tra bộ tool cỏ tại `RenderMap/Overworld64x44_ForgeGranite_V4/Foothill_Grass_Bake_Tools/`.
Tuyệt đối giữ nguyên `Assets/RPGCore/`, `docs/`, và `RenderMap/ForgeOfTheFae_Complete_Handoff/`.
Nhiệm vụ tiếp theo: mở rộng project Unity `RenderMap/Overworld64x44_ForgeGranite_V4/Overworld64x44` lên đúng bản vẽ đã duyệt `192×128` (Co-op 4 người, đồng bằng thoáng không núi, giữ nguyên 100% lõi 64×44 ở `ux=64..128, uy=24..68`, tuân thủ 100% các quy chuẩn shader/đá Forge Granite V4/cỏ động/nắng rải đều đã ghi trong tài liệu).
```

---

## 1. Cấu trúc thư mục vừa đẩy lên repo (`RenderMap/Overworld64x44_ForgeGranite_V4/`)

| Đường dẫn | Nội dung & Công dụng |
| :--- | :--- |
| `HANDOFF_QUY_CHUAN_MAP_UNITY_V4.md` | **Tài liệu quy chuẩn & bàn giao chính này** (đọc đầu tiên) |
| `Overworld64x44/` | **Project Unity `6000.6.9f1` URP 2D hoàn chỉnh** (`Assets/`, `Packages/`, `ProjectSettings/`, `Tools/`, không kèm `Library/Temp`). Scene chính đã build sẵn: `Assets/Overworld/Overworld64x44_FullRiver.unity`. Menu rebuild nhanh 1 click trong Unity: **`Foothill → River Bank Pack → Build Forge Granite River Scene`** |
| `Foothill_Grass_Bake_Tools/` | **Bộ công cụ bake cỏ đan liền (`BladeField`) & cỏ động + 4 màu hoa (`WindGrass`) gốc** gồm `HUONG_DAN.md`, `Unity/Editor/FoothillGrassBaker.cs`, `Python/bake_bladefield.py`, `Python/place_windgrass.py`, `Python/tiled_masks.py`, `Examples/` (`Overworld_64x44_Da_Moi.tmj`, `Patches.json`, `WindGrassPlacement_64x44.json`) |
| `Tools/export_forge_rocks_to_unity.cs` | **Source C# bản V4 chuẩn** dùng tách pixel Forge Granite, ghép 4 pass bờ sông, bo tròn mềm từng góc vịnh–mũi kiểu Ảnh 4 (`r ≈ 25 px`), vá kín **0 px rò cỏ–nước**, xuất mask `H1_CanopyMask`, `Pilot_Grass_Clear`, `H1_BladeTrim`, `FlowProfileData.bytes` và `RiverColliderData.txt` |
| `Tools/render_coop4_192x128_blueprint.cs` | Source C# sinh bản vẽ bố cục `192 × 128` đã duyệt |
| `Blueprints_And_Verification/` | • `UNITY_LIVE_V4_Sheet1_Sec1to4.png` & `UNITY_LIVE_V4_Sheet2_Sec5to7.png`: Ảnh chụp **Live Unity 6** đủ 7 khúc sông V4 đã chốt<br>• `COOP4_192x128_V2_Clean_Annotated.png` & `COOP4_192x128_V2_Clean_Painterly.png`: **Bản vẽ `192 × 128` Co-op 4 người đã được duyệt**<br>• `EXPANDED_448x320_Zoom1to1_4Zones.png`: Chứa **Ô số 4 — Mẫu 1:1 vách đá cao nguyên Forge Granite + cầu thang đá + cỏ `PainterlyGround`** (để dùng khi nào sau này thêm núi/vách trên cạn) |

---

## 2. QUY CHUẨN KỸ THUẬT & THỨ TỰ 10 LỚP TRONG UNITY 6 URP 2D (BẮT BUỘC TUÂN THỦ)

### 2.1. Thông số gốc khóa cứng
- **Engine:** Unity `6000.6.9f1` (URP 2D).
- **Tỷ lệ pixel:** **`32 × 32 px / ô` (`PPU = 32`)**, `FilterMode.Point`, `TextureImporterCompression.Uncompressed`, `MipMaps = false`, `FullRect`, `npotScale = None`.
- **Camera Pixel-Perfect:** `640 × 360 px` (`20 × 11.25` ô, `orthoSize = 5.625`), điều khiển bởi `FollowPixels.cs` (gọi `FollowPixels.Configure(player, new Vector2(mapW, mapH))` khi mở rộng map).
- **Nhân vật chuẩn tỷ lệ:** `Chí Thắm` (`32 × 64 px`, `OverworldWalker.cs`, tốc độ `3.4 u/s`).

### 2.2. Bảng 10 lớp Render (`Default` Sorting Layer, `Sorting Order 0 → 10`)

| Order | Tên lớp trong Scene | Shader / Material | Cơ chế & Dữ liệu đầu vào |
| :---: | :--- | :--- | :--- |
| **`0`** | `00 Cỏ nền` | `Foothill/PainterlyGround` | Trộn 4 góc thế giới theo ô `4.7 × 5.9` bám đúng pixel (`floor(256 * offset) / 256`) kèm `rsqrt(dot(w,w))` giữ sắc nét ngọn cỏ; đọc `_MeadowVariations` (`R` mật độ, `G` ẩm ven bờ/đường, `B` tông ấm–lạnh) và `_MapBounds = (0, 0, W, H)`. |
| **`1`** | `01 Lối mòn` | `Foothill/DaylightSprite` | Lối mòn đất ấm kiểu `Overworld64x44` (`Paths.png`) có biên mờ hòa vào cỏ nền, ăn nắng theo `Daylight.hlsl`. |
| **`2`** | `02 Nước nông và sâu` | `Foothill/RiverCurrent` | Màu nước ngọc lục bảo gốc (`#466E60` nông → `#284838` trung → `#1D3E30` sâu), nhét lấn `2 px` dưới mép đá để không hở khe sub-pixel. Chạy 2 đoàn sóng lệch pha + tia nắng lấp lánh theo texture `_RiverProfile` (`1 × (H*32)` `RGBAFloat`: `R = centerX`, `G = reach` dọc tâm sông, `B = westHalf`, `A = eastHalf`) + `MeadowRiver.cs`. |
| **`3`** | `03 · Đá chìm` | `PilotBed.mat` (`DaylightSprite`) | Chứa đá Forge Granite chìm dưới đáy sông (`depthFade * 0.35`, nhuộm ngọc lục bảo), bóng cầu/bến đổ xuống nước, AO chân bờ đá (`distToRock <= 3.5 px`, `alpha 0.25`) và bóng phản chiếu Forge giảm nhẹ (`PX_WSHAD alpha = 0.16` để không bị chấm xoáy `@` đậm). |
| **`4`** | `04 · Gợn nước H0 phủ trên đá` | `Foothill/PilotWaterVeil` | Dùng chung sprite nước, vẽ lớp gợn sáng/tối bán trong suốt đè lên trên lớp `03 · Đá chìm` tạo cảm giác đá nằm thật dưới làn nước chảy. |
| **`5`** | `02 · Mặt đá đứng` & `05 Đá rời` | `Foothill/ForgeGraniteRock` | **100% art đá xám Forge Granite Grey**, `_SunResponse = 0.28`, nhân tông `0.74/0.76/0.72` cho hợp đồng cỏ, làm ẩm sẫm mép sát nước `distToWater <= 2.4 px`. Toàn bộ đá rời màu tím cũ thay bằng `wildernessObjectsRocks00..11.png` (+ `*Shadow.png`) và `wildernessRockWater03a/04a/05a/11a.png` (đã đổi 3 màu cát đỉnh đá sang xám Granite). |
| **`6`** | `01 · Ngọn cỏ rủ trên gờ` (`z=0.15`) | `DaylightSprite` | Bóng xanh sẫm (`alpha 0.22..0.48`) đổ từ ngọn cỏ `H1` xuống mặt đá ngay phía dưới. |
| **`6`** | `00 · Thảm cỏ H1 liền mặt` (`z=0.125`) | `H1_Canopy.mat` (`PainterlyGround`, `_UseCanopyMask = 1`) | Dùng chính shader cỏ nền `PainterlyGround` cắt theo `H1_CanopyMask.png` (`R` = độ phủ cỏ rủ mép đá, `G` = `droopShade` làm tối ngọn cỏ rủ) với `_CanopyBounds = (x0, y0, cw, ch)`. Bật/tắt 2 object này để soi đá trần bất cứ lúc nào. |
| **`6`** | `04 Hai cầu gỗ` (`z=0.05`) | `DaylightSprite` | Cầu gỗ & bến thuyền gỗ (`Bridges.png`) nằm trên mặt đá & nước, dưới chân nhân vật. |
| **`7`** | `Cỏ đan liền` (`BladeField`) | `Foothill/PainterlyBladeField` | Các chunk PNG `512 × 512` (`32 PPU`) sinh từ `bake_bladefield.py` (supersample `2×` LANCZOS), cắt sạch cỏ trên nước/đá bằng `_BankClear` (`Pilot_Grass_Clear.png`) và hạ cỏ ở mép đá bằng `_BankTrim` (`H1_BladeTrim.png`). |
| **`8`** | `Cỏ động theo gió` (Lớp sau) | `Foothill/Wind Grass Overlay` (`_Foreground = 0`) | Mesh `CoDong_XX_YY.asset` theo chunk `512 px` (`16×16` ô), rung theo `_MeadowWind` và dạt ra khi chân Chí Thắm bước qua (`_MeadowWindPlayer`). |
| **`9`** | `Chí Thắm` | Sprite 8 hướng `32×64` | Nhân vật đứng giữa lớp cỏ sau (`8`) và lớp cỏ trước chân (`10`). |
| **`10`** | `Cỏ động theo gió` (Lớp trước chân) | `Foothill/Wind Grass Overlay` (`_Foreground = 1`) | Dùng **chung chính các mesh `CoDong_XX_YY.asset`** với lớp `8`; shader tự lọc chỉ vẽ các ngọn cỏ nằm ngay phía trước mũi chân nhân vật, đồng thời giữ nguyên hoa dại gần mép đá (`grassOnly = 1 - step(.5, blossom)`). |

---

## 3. QUY CHUẨN MỸ THUẬT ĐÁ FORGE GRANITE & CÁC LỖI CẤM MẮC LẠI (RẤT QUAN TRỌNG!)

### 3.1. Quy tắc tách pixel sạch từ Forge (`wildernessTilesCliffsWater.png`)
- **Nguồn duy nhất:** `RenderMap/ForgeOfTheFae_Complete_Handoff/03_Textures_Approved_ValleyV2_GraniteGrey/01_Tiles/wildernessTilesCliffsWater.png` *(và `wildernessTilesCliffs.png` khi làm vách cao nguyên trên cạn sau này)*.
- **Lọc sạch 100% nền gốc của Forge** theo đúng bảng màu chính xác trong `Tools/export_forge_rocks_to_unity.cs`:
  - `21 DirtKeys` (`#8D5411..#DCA03E`) → chuyển thành **LAND** (`alpha = 0`, để cỏ `PainterlyGround` hiện lên).
  - `6 FlatWaterKeys` (`#205F8E..#226593`) + `9 FoamKeys` (`#2B77A6..#E6F7FF`) → chuyển thành **WATER** (`alpha = 0`, để `RiverCurrent` hiện lên — **cấm giữ lại bọt cyan vụn**).
  - `25 WaterShadowKeys` → chuyển vào `Bed` với `alpha = 0.16` (làm dịu vết xoáy `@`).
  - Các pixel đục còn lại = **100% đá Granite xám gốc** (`#40454E, #595F69, #6F757F, #878D96, #A6ABB2, #BABEC4, #CFD3D8`).
  - **Cấm tuyệt đối:** Không được tự vẽ đá kiểu procedural Voronoi/Perlin thành cục "khoai tây" bẹt, không để sót màu đất cam hay cỏ gốc của Forge!

### 3.2. Quy chuẩn hình học bờ sông (V4 — ĐÃ CHỐT CỨNG THEO ẢNH MẪU CỦA CHỦ DỰ ÁN)
1. **Không xung đột tile & không cắt ô vuông 32×32:**
   - Mọi bậc chuyển hướng sông trên lưới macro (`2` ô ngang = `1` macro-col) phải giữ **tối thiểu 2 hàng dọc (`>= 2` rows)**, bước nhảy `|Δu| <= 1`.
   - Góc lồi `SW/SE` luôn dùng cặp **2 hàng khớp pixel 1:1** `(17..18, 7..8)` và `(19..20, 7..8)` (cấm dùng bộ 3 hàng `(15..16, 2..4)` đè lên vách Bắc!).
2. **Bo tròn mềm từng đầu mũi & hõm góc — CẤM KÉO XÉO THẲNG TUỘT:**
   - Chủ dự án đã bác bỏ kiểu kéo chéo thẳng tuột (`\`) mất hết dáng lượn của sông.
   - **Quy chuẩn đúng (như `SoftenIndividualStepPair` trong `Tools/export_forge_rocks_to_unity.cs`):** Giữ nguyên nhịp **vịnh–mũi (cove & headland)** tự nhiên, chỉ bo tròn riêng từng góc 90° lồi/lõm với bán kính **`r ≈ 25 px`**, đắp 2 lớp khối đá Granite dày (`10–13 px`) tách trực tiếp từ cụm đá chéo gốc `(7..8, 3..4)` & `(12..13, 3..4)` + đá gờ Nam `(2,4)/(3,4)` + đá vách `(1,2)/(4,3)`, để cỏ `H1_CanopyMask` rủ lởm chởm tự nhiên nhưng **luôn giữ lộ `>= 4.1–4.3 px` đá sạch phía trên mặt nước**.
3. **Bắt buộc `0 px` rò cỏ–nước (`CountWaterToLandLeaks == 0`):**
   - Các tile gờ Nam gốc của Forge (`(3,4)`, `(18,5)`, `(19,5)`) vốn vẽ thưa đá; sau khi bỏ đất/bọt sẽ để hở khe cỏ chạm thẳng nước.
   - Luôn chạy bước vá phẫu thuật (`SurgicallySealShorelineGaps` — **tuyệt đối không ghi đè pixel đá gốc `origRock`**) ghép các viên đá cuội gờ Nam gốc vào đúng đoạn hở ≥ 4 px và kín khe 1–2 px, kiểm toán tự động đạt đúng **`0` leak** trước khi xuất Unity.

### 3.3. Quy chuẩn Ánh Nắng (`Daylight.hlsl` & `MeadowDaylight.cs`)
- `MeadowDaylight.cs` giữ nguyên chu kỳ 24h (`4.8h → 8h (1.04) → 12h (0.61) → 17h (0.93) → 19.7h`) và phím xem nhanh `1 / 2 / 3 / 4 / 0`.
- **Quy chuẩn mới cho map mở rộng (đã chốt với chủ dự án):** Vì map **chưa đặt cây**, trong `Daylight.hlsl` → `SunPatches(world)` cần **bỏ 4 tọa độ `SunGleam(...)` hardcode cũ của `64×44`** để mảng nắng xuyên tán nghiêng (`0.68*noise + 0.24*noise + 0.08*noise`) **rải đều tự nhiên khắp toàn bộ map**!

### 3.4. Quy chuẩn Vách Đá Cao Nguyên trên cạn (dành cho giai đoạn sau khi thêm núi)
- Khi nào cần thêm vách đá trên cạn, dùng cùng bộ **`wildernessTilesCliffs.png`** (Granite Grey, lọc sạch 21 màu đất `DirtKeys`), cầu thang đá `(0..2, 7..8)`, phủ cỏ `PainterlyGround` + `H1_CanopyMask` lên đỉnh vách và bóng chân vách — xem mẫu 1:1 đã duyệt ở Ô số 4 trong `Blueprints_And_Verification/EXPANDED_448x320_Zoom1to1_4Zones.png`.

---

## 4. QUY TRÌNH BAKE CỎ & MỞ RỘNG LÊN BẢN VẼ `192 × 128` ĐÃ DUYỆT

### 4.1. Bản vẽ `192 × 128` Co-op 4 người đã được chủ dự án phê duyệt
| Bản đồ phân khu (`6` Chunk `64×64`) | Toàn cảnh sạch |
| :---: | :---: |
| ![Bản vẽ phân khu 192x128](./Blueprints_And_Verification/COOP4_192x128_V2_Clean_Annotated.png) | ![Toàn cảnh sạch 192x128](./Blueprints_And_Verification/COOP4_192x128_V2_Clean_Painterly.png) |

**Các chốt cứng của bản `192 × 128` (`6.144 × 4.096 px` ở `32 PPU`):**
1. **Không có núi/cao nguyên** (100% đồng bằng nắng thoáng >90% diện tích để dễ làm ruộng, dựng nhà 4 người, trồng cây sau).
2. **Không có khu Cây Thế Giới** (mặt Hồ Thung Lũng Bắc thoáng sạch).
3. **Giữ nguyên 100% lõi `Overworld64x44` (V4)** tại **`ux = 64..128, uy = 24..68`** (chuyển tọa độ Chí Thắm sang `(91.09375, 42.25)`), giữ nguyên 2 cầu gỗ, khúc sông V4, lối mòn & hoa bên trong lõi.
4. **Đường nước tối giản, thông thoáng:**
   - **1 trục sông chính duy nhất** chảy từ Bắc (`ux ≈ 76, uy = 128`) → mở ra **Hồ Thung Lũng Bắc** (`ux = 74..118, uy = 86..106`, có **Bến Thuyền Hồ Bắc**) → chảy khớp 0.0 px vào đầu Bắc lõi `64×44` (`ux = 92..97, uy = 68`) → thoát đầu Nam lõi (`uy = 24`) xuống **Bến Sông Nam** (`uy = 0..16`).
   - **1 Ao Nông Trại nhỏ** (`ux = 20..40, uy = 31..45`, có cầu gỗ câu cá) sát Tây Nam Nông trại 4 người.
   - Tổng cộng **4 cầu gỗ** (`2` cầu cũ trong lõi + `1` Cầu Bắc ở `(81, 114)` + `1` Cầu Nam ở `(101, 7)`) và **3 bến gỗ** (`(84, 89)`, `(36, 40)`, `(89, 14)`).
5. **Khu đất mở cho 4 người chơi:** **Nông Trại Co-op 4 Người** (`ux = 30..55, uy = 50..70`), **Khu Làng / Chế Tạo Đông** (`ux = 138..158, uy = 38..54`), cùng 2 cánh đồng cỏ lớn Tây Bắc & Đông Bắc.

### 4.2. Kiến nghị kỹ thuật tối ưu khi dựng `192 × 128` trong Unity 6
1. **Xuất Sprite theo chunk `512 × 512 px` (`12 × 8` ô chẵn — KHÔNG cắt lẻ `32 × 32`!):**
   - Cắt các lớp `Paths`, `Water`, `Bed`, `Face`, `GrassShadow`, `Emergent`, `Bridges` thành các PNG `512 × 512` (giống hệt `BladeField_*.png`) để tổng số file ảnh chỉ ~150–250 file thay vì ~5.000 tile `32 × 32`, import Unity chỉ mất vài giây!
2. **`H1_CanopyMask_192x128.png` độ phân giải 1:1:**
   - Vì toàn bộ sông, hồ và ao nằm gọn trong `ux = 14..134` (`120` ô = `3.840 × 4.096 px`), mask vừa khít chuẩn giới hạn `4096 × 4096` của Unity ở **1:1 pixel gốc** (`_CanopyBounds = (14, 0, 120, 128)`).
3. **Bake cỏ & hoa bằng đúng `Foothill_Grass_Bake_Tools/`:**
   - Chạy `Python/bake_bladefield.py` → xuất `BladeField_XX_YY.png` + `Chunks.json` + `MeadowVariations.png`.
   - Chạy `Python/place_windgrass.py` (giữ lại toàn bộ gốc cỏ & 4 cụm hoa cũ trong `Examples/WindGrassPlacement_64x44.json` dịch tọa độ `(+2048, +1920)` cho vùng lõi, cộng thêm cỏ & hoa cho vùng mở rộng!) → xuất `WindGrassPlacement_192x128.json`.
   - Mở Unity **`Tools → Foothill → Grass Baker`** (`FoothillGrassBaker.cs`): bấm **Bake WindGrass mesh assets** → ra đúng `12 × 8` mesh `CoDong_XX_YY.asset`, và **Place BladeField sprites in active scene** → đặt tự động `order 7`.
   - *(Lưu ý: Nếu chạy trên máy Windows chưa cài Python `numpy/scipy/pillow`, thuật toán 2 file Python chỉ ~230 dòng rất gọn, có thể cài Python 3 hoặc port thẳng sang C# ra đúng JSON schema của `FoothillGrassBaker.cs`.)*
4. **Cập nhật đồng bộ mọi thông số kích thước map sang `(0, 0, 192, 128)`:**
   - `_MapBounds = (0, 0, 192, 128)` trên `PainterlyGround`, `H1_Canopy`, `RiverCurrent`, `PilotWaterVeil`, `PainterlyBladeField`, `WindGrass`, `WindGrassAtFeet`, `DaylightSprite`.
   - `_RiverProfile`: `1 × 4096` `RGBAFloat` (`FlowProfile_192x128.asset`).
   - `_BankClear` & `_BankTrim`: `3072 × 2048` (`1/2` res giống bản `64×44`).
   - `FollowPixels.Configure(chiTham.transform, new Vector2(192f, 128f))` + `PolygonCollider2D` chừa lối đi qua đủ 4 cầu gỗ & 3 bến gỗ!

---

## 5. Ảnh nghiệm thu Live Unity 6 của bản `Overworld64x44` Forge Granite V4 (đã chốt đẹp 100%)

| Khúc 1 → 4 (Cửa Nam, Cầu Nam & Khúc uốn giữa) | Khúc 5 → 7 (Cầu Bắc, Khúc S trên & Đoạn thẳng Bắc) |
| :---: | :---: |
| ![V4 Live 1-4](./Blueprints_And_Verification/UNITY_LIVE_V4_Sheet1_Sec1to4.png) | ![V4 Live 5-7](./Blueprints_And_Verification/UNITY_LIVE_V4_Sheet2_Sec5to7.png) |
