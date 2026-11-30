# OVERWORLD 448×320 LAYER-1 (ĐỒNG BẰNG) — BÀN GIAO TOÀN BỘ & 2 LỖI CẦN FIX (`2026-11-30`)

> **Mục đích tài liệu này:** Giúp bất kỳ AI hoặc lập trình viên nào kéo repo `map-he-thong-gameplay` về đều nắm trọn **100% tiêu chuẩn mỹ thuật đã khóa cứng**, **cách tái dựng ngay scene Unity 6 URP 2D (`01_Overworld_448x320_Layer1.unity`)**, và **chẩn đoán chi tiết + hướng sửa 2 lỗi thực tế** do chủ dự án phát hiện khi playtest trong Unity (`2026-11-30`).
>
> **Lưu ý tuyệt đối:** Giữ nguyên vẹn `Assets/RPGCore/` và `docs/` (hệ thống gameplay/combat độc lập) cũng như gói backup gốc `RenderMap/ForgeOfTheFae_Complete_Handoff/03_Textures_Approved_ValleyV2_GraniteGrey/`.

---

## 1. TIÊU CHUẨN MỸ THUẬT ĐÃ CHỐT CỨNG (LOCKED — BẮT BUỘC TUÂN THỦ CHO CẢ LAYER-1 & LAYER-2+)

| Thành phần | Quy chuẩn khóa cứng | Chi tiết kỹ thuật & File chuẩn |
| :--- | :--- | :--- |
| **Đất nền (`V1` Sunlit Valley Earth)** | **Base `#C28E44`** · Light cluster `#CA974C` · Warm cluster `#B8843C` · Rock AO `#986728` | Vân **3 tông pixel-clustered không lặp gạch 64×64** qua shader world-space [`SH_Layer1EarthV1_URP.shader`](./Assets/_Project/Shaders/SH_Layer1EarthV1_URP.shader) + rải thưa (~16%, không nằm kề nhau) **16 ô chi tiết trong suốt kiểu Valley** ([`valleyEarthDetails_Transparent.png`](./ArtSource/Approved_V1_SunlitEarth_WB_Water/01_Tiles/valleyEarthDetails_Transparent.png): hố lõm tròn `#946121/#B17C34/#D2A055`, cụm 3 hố nhỏ, sỏi kem `#E6DAC0/#C8B692/#8E5E24`, đá dăm xám ô-liu `#949377/#696E55/#4E533E`). **Không làm đất trơn kiểu cát vàng.** |
| **Nước (`W-B` Crystal Turquoise)** | **Nông `#36BCC2` → Trung `#20A2AA` → Sâu `#188C98`** · Bọt trắng `#ECFCFF` · Viền aqua `#7EE6EC` · Sóng nắng `#9CF0F4` · Bóng cầu `#136E7A` · Phản chiếu bờ `#136D79..#2095A0` | Kết hợp **4-frame `AnimatedTile` (4.5 FPS)** cho bờ đá/đảo/ghềnh thác + shader world-space [`SH_Layer1WaterWB_URP.shader`](./Assets/_Project/Shaders/SH_Layer1WaterWB_URP.shader) đọc SDF độ sâu & bóng cầu [`TEX_Layer1_WaterData_1792x1280.png`](./Assets/_Project/Data/Overworld_448x320_Layer1/TEX_Layer1_WaterData_1792x1280.png) + 16 sprite đá nước 4-frame đồng bộ [`04_Rocks_And_Cliffs/wildernessRockWater*.png`](./ArtSource/Approved_V1_SunlitEarth_WB_Water/04_Rocks_And_Cliffs/) + [`SH_WaterMirror2D_URP.shader`](./Assets/_Project/Shaders/SH_WaterMirror2D_URP.shader). |
| **Cỏ & Thảm hoa (GIỮ PACK CỎ GỐC 100%)** | **Tuyệt đối KHÔNG thay bằng cỏ Valley** — giữ nguyên vẹn 100% pixel pack gốc của dự án | Giữ nguyên [`wildernessTilesGrass.png`](./ArtSource/Approved_V1_SunlitEarth_WB_Water/01_Tiles/wildernessTilesGrass.png), [`wildernessTilesGrass_Tufts01A.png`](./ArtSource/Approved_V1_SunlitEarth_WB_Water/01_Tiles/wildernessTilesGrass_Tufts01A.png), [`wildernessTilesFlowers.png`](./ArtSource/Approved_V1_SunlitEarth_WB_Water/01_Tiles/wildernessTilesFlowers.png). Chỉ thêm lớp bóng tiếp xúc ấm 1–2px `#8A5C20` tách riêng trong [`wildernessTilesGrass_EdgeShadow.png`](./ArtSource/Approved_V1_SunlitEarth_WB_Water/01_Tiles/wildernessTilesGrass_EdgeShadow.png) đặt dưới cỏ (`Island`, order `-2`) để cỏ hòa mềm xuống đất `V1`. |
| **Quy tắc Phủ Cỏ Mép Đá (Valley Grass-Lip)** | **Áp dụng cho TẤT CẢ bờ nước, đảo nhỏ VÀ mọi vách đá cao Layer-2+ sau này!** | Cỏ gốc phủ **>90% sát ra tận mép đá Granite**, chỉ chừa **những nhúm đất `V1` bé xíu `2–5px`** không đều dọc ~25–35% rìa đá. Đất trần `V1` chỉ xuất hiện ở đường mòn (`surf==4`), sân Starter Farm (`surf==9`), đầu cầu gỗ & đầu cầu thang đá. Đọc chi tiết tại **[`CLIFF_AND_SHORE_GRASS_RULE.md`](./ArtSource/Approved_V1_SunlitEarth_WB_Water/CLIFF_AND_SHORE_GRASS_RULE.md)**. Đã dựng sẵn cả 2 sheet: [`wildernessTilesCliffsWaterGrass.png`](./ArtSource/Approved_V1_SunlitEarth_WB_Water/01_Tiles/wildernessTilesCliffsWaterGrass.png) (Layer-1) và [`wildernessTilesCliffsGrass_ValleyLip.png`](./ArtSource/Approved_V1_SunlitEarth_WB_Water/01_Tiles/wildernessTilesCliffsGrass_ValleyLip.png) (Layer-2+). |
| **Sân Nông Trại (Starter Farm)** | **Bỏ toàn bộ ô đất cuốc demo đặt sẵn** | `TM_WorldFarmSoil` để trống khi vào game (sân đất `V1` sạch rộng quanh Chí Thắm tại `130.3, 169.0`), vẫn giữ nguyên cơ chế cuốc/tưới tương tác `E`/`Q`/`R` & chuột trái/phải qua `ChunkedFarmSoilInteractor` + `FarmSoilRuleTile`. |

---

## 2. DANH SÁCH 2 LỖI PLAYTEST CẦN FIX (CHỦ DỰ ÁN CHỤP TRONG UNITY `2026-11-30`)

> **Trạng thái hiện tại:** Đã ghi nhận, phân tích nguyên nhân gốc chính xác tới từng dòng code và lưu nguyên vẹn ảnh chụp màn hình để xử lý dần trong phiên tiếp theo (chưa sửa trong bản commit này theo yêu cầu *"cứ viết lên github rồi ta fix từ từ"*).

---

### LỖI #1 — Map Phải Đi Sát Tới Ranh Giới Chunk Mới Chịu Load (Chunk Streaming Pop-In)

![Lỗi #1 - Phải đi sát tới biên chunk mới load phần map phía trên](./ArtSource/Overworld_448x320_Layer1_Base/Known_Issues_Playtest_2026_11_30/BUG_01_ChunkStreaming_LateLoad_Boundary.jpg)

- **Mức độ:** Trung bình (UX / Camera streaming trong Play Mode).
- **Mô tả hiện tượng:** Khi Chí Thắm di chuyển lên gần rìa trên (hoặc rìa trái/phải/dưới) của một chunk `64×64`, nửa khung hình phía trước vẫn bị trống (hiện nền xanh phẳng `Camera.backgroundColor`) và **chỉ bật hiển thị chunk tiếp theo khi nhân vật bước qua đúng đường biên chunk**. Ngoài ra khi chunk phía trước chưa active thì `TM_Collision` của chunk đó cũng chưa bật.
- **Nguyên nhân gốc 100% chính xác:**
  - Nằm tại [`Assets/_Project/Scripts/Presentation/ChunkStreamingController.cs`](./Assets/_Project/Scripts/Presentation/ChunkStreamingController.cs) dòng **93–98** và **121–125**:
    ```csharp
    int fcx = Mathf.Clamp(Mathf.FloorToInt(pos.x / chunkSize), 0, chunksX - 1);
    int fcy = Mathf.Clamp(Mathf.FloorToInt(pos.y / chunkSize), 0, chunksY - 1);

    if (!force && fcx == _lastFocusCx && fcy == _lastFocusCy) return; // <--- NGUYÊN NHÂN GỐC!
    ```
  - Khi người chơi đi bên trong cùng một chunk `(fcx, fcy)` (ví dụ từ `y = 140` đi dần lên `y = 191.9`, sát biên `y = 192`), chỉ số `fcy` **không thay đổi**, nên `RefreshActiveChunks()` **return sớm ngay lập tức** và **không bao giờ tính lại điều kiện `nearCamera`**! Do đó chunk `(fcx, fcy + 1)` phía trước mặt vẫn bị `SetActive(false)` cho đến đúng khoảnh khắc nhân vật bước sang `y >= 192.0`.
- **Hướng fix chuẩn (để xử lý ở phiên tới):**
  1. Trong `ChunkStreamingController.cs`, **KHÔNG chặn `nearCamera` bằng điều kiện `fcx == _lastFocusCx && fcy == _lastFocusCy`**.
  2. Cách 1 *(Đơn giản & chắc chắn nhất, 0% pop-in)*: Trong Play Mode luôn bật sẵn vùng **`3×3` chunk quanh nhân vật (`withinRadius`, `activeRadius = 1`)** thay vì chỉ `nearCamera` — tức là tối đa 9/35 chunk luôn active sẵn trước mặt ít nhất `64` ô (~3 màn hình), vẫn chạy mượt 60+ FPS và đảm bảo collider chunk kế bên luôn sẵn sàng trước khi người chơi chạm tới.
  3. Cách 2 *(Nếu muốn giữ camera-AABB culling chặt hơn)*: Lưu `Vector2 _lastEvalPos` và chạy lại `RefreshActiveChunks` mỗi khi `(pos - _lastEvalPos).sqrMagnitude >= 4f` (mỗi 2 ô di chuyển) đồng thời nâng đệm `nearCamera` từ `+ 8f` lên `+ 16f` (hoặc `withinRadius || nearCamera`).

---

### LỖI #2 — Các Phần Góc Nhô Của Vách Đá Bờ Nước Bị Cắt Thẳng, Không Được Bo Góc

![Lỗi #2 - Các góc vách đá bờ sông bị cắt thẳng dọc/ngang thay vì bo cong vào](./ArtSource/Overworld_448x320_Layer1_Base/Known_Issues_Playtest_2026_11_30/BUG_02_ShoreCliff_Uncurved_CutCorners.jpg)

- **Mức độ:** Cao (Mỹ thuật địa hình bờ nước & cần lưu ý tương tự khi dựng vách đá Layer-2+ sau này).
- **Mô tả hiện tượng:** Tại các đoạn sông/hồ có bờ đất giật cấp (nhô ra hoặc thụt vào 1 bước `2` ô — xem rõ 3 góc trên-phải, dưới-phải và dưới-trái trong ảnh trên), **phần góc nhô của vách đá bị cắt phẳng theo cạnh ô tile vuông** thay vì được bo tròn/bo chéo mượt vào thân bờ đá kế bên.
- **Nguyên nhân gốc 100% chính xác:**
  - Nằm tại trình biên dịch bờ nước `compileWaterLayer()` trong [`Tools/build_overworld448_layer1_base.swift`](./Tools/build_overworld448_layer1_base.swift):
    - **Pass 3 (dòng 808–890):** Khi bờ sông dọc (ví dụ bờ Đông `u = k`) giật ngang sang 1 macro-cột (`2` ô, `u = k + 1`), ô nước góc lõm `(u = k + 1, y)` thỏa `lN && lE && straightS` nên đóng khối góc vuông 90° `(3,0)(4,0)(5,0)` / `(3,1)(4,1)(5,1)` tại `x, x+1, x+2`.
    - **Pass 4 (dòng 893–957 — Góc lồi Convex Land Headland Corners `c=15..20, r=0..4`):** Đáng lẽ phải đóng góc lồi bo tròn (SW/SE/NW/NE) ngay tại ô đất nhô ra kề bên `(u = k + 1, y + 1)`, **NHƯNG dòng 904, 915, 926, 942 đang đặt điều kiện quá chặt:**
      ```swift
      // SW Convex Land Corner (dòng 926):
      if isW(u - 1, y + 1) && isW(u + 1, y - 1) { ... }
      // SE Convex Land Corner (dòng 942):
      if isW(u + 1, y + 1) && isW(u - 1, y - 1) { ... }
      ```
    - Khi khúc sông chỉ giật cấp **1 macro-cột (`2` ô)** thì ô đối diện `isW(u + 1, y - 1)` (hoặc `isW(u - 1, y - 1)`) là **ĐẤT (`false`)**, làm **Pass 4 bỏ qua hoàn toàn không đóng góc bo**! Kết quả là cạnh trái của ô `(3,0)/(3,1)` (hay cạnh phải của ô `(2,0)/(2,1)`) đứng trơ ngay cạnh nước mở và bị **cắt thẳng đứng thành đường dao**!
    - Ngoài ra, khối góc bo lồi của đảo lớn (`c=15..17` rộng 3 ô & `c=18..20` rộng 3 ô) cần khớp căn trục chính xác với bờ dọc (`c=0..1` / `c=4..5`) hoặc chuyển sang dùng bộ **đường chéo 2:1 (`c=6..14, r=0..5`) / góc đảo nhỏ (`c=17..20, r=5..8`)** khi khoảng giật chỉ rộng 1–2 macro-cột.
- **Hướng fix chuẩn (để xử lý ở phiên tới):**
  1. Trong `build_overworld448_layer1_base.swift`:
     - **Cách A (Kiến trúc địa hình + Pass 4):**
       - Tại `sanitizeWaterMacro()`: đảm bảo mọi bậc giật ngang/dọc trên bờ sông tối thiểu rộng **≥ 2 macro-cột (≥ 4 ô)** HOẶC uốn thành **cầu thang chéo 2:1 liên tục** (`c=6..14`) để không bao giờ sinh bậc vuông lỡ cỡ 1 macro-cột.
       - Đồng thời nới điều kiện & căn lại tọa độ trong **Pass 4 (`SW/SE/NW/NE Convex Land Corner`)** và kiểm tra thêm bộ góc lồi từ đảo lớn (`c=15..20, r=0..4`) / đảo nhỏ (`c=17..20, r=5..8`) + đối chiếu trực tiếp với ngữ pháp 20 lớp trong [`01_Coordinate_Atlases_And_20Layer_Grammar/ExactOriginal_forestPathRiverBend_01A_Extraction.md`](./ForgeOfTheFae_Complete_Handoff/01_Coordinate_Atlases_And_20Layer_Grammar/ExactOriginal_forestPathRiverBend_01A_Extraction.md) để mọi góc lồi **luôn bo tròn liền mạch vào bờ đứng & bờ ngang, không còn bất kỳ góc nào bị cắt thẳng**!
     - **Cách B (Đồng bộ tự động vào Unity):** Chạy lại `build_overworld448_layer1_base.swift --unity-only` để xuất `Layer1_448x320_UnityBundle.bytes` + `TEX_Layer1_WaterData_1792x1280.png` mới, rồi chạy `RenderMap > 1B. Build 448x320 Layer-1 Plains Map + Export 9 Unity 1:1 Shots` và soi cận cảnh đúng các khúc sông giật cấp để nghiệm thu 100%.

---

## 3. ẢNH NGHIỆM THU HIỆN TẠI (CHỤP THẬT 1:1 TỪ CAMERA UNITY 6 URP 2D)

Toàn bộ 9 ảnh chụp trực tiếp từ Camera Unity URP 2D (`1152×768` đúng tỷ lệ 1:1 32px/tile + toàn cảnh `1792×1280`) nằm trong [`ArtSource/Overworld_448x320_Layer1_Base/Unity_Layer1_Shots/`](./ArtSource/Overworld_448x320_Layer1_Base/Unity_Layer1_Shots/):

| Khu vực | Ảnh chụp thật từ Unity 6 URP 2D |
| :--- | :--- |
| **Starter Farm & Chí Thắm** | ![C1 Unity](./ArtSource/Overworld_448x320_Layer1_Base/Unity_Layer1_Shots/UNITY_C01_StarterFarm_ChiTham.png) |
| **Đảo Trung Tâm & Cầu Vòm** | ![C2 Unity](./ArtSource/Overworld_448x320_Layer1_Base/Unity_Layer1_Shots/UNITY_C02_CentralIsland_Arch.png) |
| **Hồ Tây, Đảo Nhỏ & Đá Nước 4f** | ![C6 Unity](./ArtSource/Overworld_448x320_Layer1_Base/Unity_Layer1_Shots/UNITY_C06_WestLake_Islets.png) |
| **Eo Biển Đông & Cầu Dọc** | ![C7 Unity](./ArtSource/Overworld_448x320_Layer1_Base/Unity_Layer1_Shots/UNITY_C07_EastStrait_VertBridge.png) |
| **Toàn Cảnh 448×320** | ![Overview Unity](./ArtSource/Overworld_448x320_Layer1_Base/Unity_Layer1_Shots/UNITY_00_FullMap_448x320_Overview.png) |

---

## 4. CẤU TRÚC FILE ĐÃ ĐỒNG BỘ LÊN GITHUB & CÁCH REBUILD TRONG UNITY 6

> *(Lưu ý: File scene `01_Overworld_448x320_Layer1.unity` nặng `123 MB` vượt giới hạn 100 MB của GitHub nên **không commit file `.unity` nhị phân**; thay vào đó toàn bộ dữ liệu biên dịch `Layer1_448x320_UnityBundle.bytes` chỉ `5.4 MB` + bộ Builder C# + Shader đã có đủ trên GitHub để tái dựng lại scene y hệt 100% trong ~30 giây!)*

### Danh sách file mới đã đẩy lên `RenderMap/`
1. **Bộ Tileset & Quy tắc đã duyệt (`V1 Earth + W-B Water + Original Grass + Valley Grass-Lip`):**
   - `RenderMap/ArtSource/Approved_V1_SunlitEarth_WB_Water/CLIFF_AND_SHORE_GRASS_RULE.md`
   - `RenderMap/ArtSource/Approved_V1_SunlitEarth_WB_Water/01_Tiles/*.png` *(12 file — gồm cả `wildernessTilesCliffsWaterGrass.png`, `wildernessTilesCliffsWater_NoDirt.png`, `wildernessTilesCliffsGrass_ValleyLip.png`, `wildernessTilesGrass_EdgeShadow.png`, `valleyEarthDetails_Transparent.png`)*
   - `RenderMap/ArtSource/Approved_V1_SunlitEarth_WB_Water/04_Rocks_And_Cliffs/wildernessRockWater*.png` *(16 sprite đá nước 4-frame đồng bộ W-B)*
2. **Dữ liệu Unity & Shader & Script C#:**
   - `RenderMap/Assets/_Project/Data/Overworld_448x320_Layer1/Layer1_448x320_UnityBundle.bytes` *(5.4 MB — trọn bộ 8 lớp tile, 10 cầu gỗ, 7,444 prop, cờ walk/zone)*
   - `RenderMap/Assets/_Project/Data/Overworld_448x320_Layer1/TEX_Layer1_WaterData_1792x1280.png` *(SDF khoảng cách bờ/đảo/đá nước + bóng cầu đổ xuống nước)*
   - `RenderMap/Assets/_Project/Data/Overworld_448x320_Layer1/WorldData_448x320_Layer1_MasterMask.png` *(Mask cuốc đất cho `ChunkedFarmSoilInteractor`)*
   - `RenderMap/Assets/_Project/Shaders/SH_Layer1EarthV1_URP.shader` *(World-space 3-tone V1 earth, 0 lặp gạch)*
   - `RenderMap/Assets/_Project/Shaders/SH_Layer1WaterWB_URP.shader` *(World-space animated W-B water + bóng cầu)*
   - `RenderMap/Assets/_Project/Shaders/SH_WaterMirror2D_URP.shader` *(Đã cập nhật bảng màu W-B)*
   - `RenderMap/Assets/_Project/Scripts/Editor/Overworld448Layer1SceneBuilder.cs`
   - `RenderMap/Assets/_Project/Scripts/Presentation/SpriteFrameAnimator2D.cs`
3. **Script Swift sinh pack & sinh bản đồ gốc (macOS):**
   - `RenderMap/Tools/build_v1_earth_wb_water_pack.swift`
   - `RenderMap/Tools/build_overworld448_layer1_base.swift`
4. **Ảnh nghiệm thu & ảnh 2 lỗi Playtest:**
   - `RenderMap/ArtSource/Overworld_448x320_Layer1_Base/LAYER1_*.png`
   - `RenderMap/ArtSource/Overworld_448x320_Layer1_Base/Unity_Layer1_Shots/UNITY_*.png`
   - `RenderMap/ArtSource/Overworld_448x320_Layer1_Base/Known_Issues_Playtest_2026_11_30/BUG_01_*.jpg` & `BUG_02_*.jpg`

### Cách tái dựng Scene trên bất kỳ máy Unity 6 (`6000.6.9f1` URP 2D) nào:
1. Copy `RenderMap/Assets/_Project/` vào `Assets/_Project/`.
2. Copy `RenderMap/ArtSource/Approved_V1_SunlitEarth_WB_Water/01_Tiles/*.png` → `Assets/_Project/Art/Tilesets/Overworld_01A_32px/01_Tiles/`.
3. Copy các thư mục prop (`03_Bridges/`, `04_Rocks_And_Cliffs/`, `05_Plants_Flowers_Mushrooms/`, `06_SetPieces_Campsite_CaveEntrance/`) từ `ForgeOfTheFae_Complete_Handoff/03_Textures_Approved_ValleyV2_GraniteGrey/` (+ bóng đá `*Shadow.png` từ `02_Textures_ForgeOfTheFae_01A_32px/04_Rocks_And_Cliffs/` + 16 đá nước W-B từ `Approved_V1_SunlitEarth_WB_Water/04_Rocks_And_Cliffs/`) vào `Assets/_Project/Art/Tilesets/Overworld_01A_32px/`.
4. Đảm bảo `TagManager.asset` có thứ tự Sorting Layers: `Ground < Water < Island < Cliffs < Bridges < Objects < Overhead` và `Renderer2D.asset` đặt `TransparencySortMode = CustomAxis (0, 1, 0)`.
5. Trên menu Unity chọn: **`RenderMap > 1B. Build 448x320 Layer-1 Plains Map + Export 9 Unity 1:1 Shots`** → tự tạo scene `Assets/_Project/Scenes/01_Overworld_448x320_Layer1.unity` + Tile Palette chuẩn + 9 ảnh chụp kiểm chứng!

---

## 5. LỘ TRÌNH TIẾP THEO (NEXT STEPS)

1. **Fix Lỗi #1 (`ChunkStreamingController.cs`):** Bật sẵn 3×3 chunk quanh người chơi (`withinRadius`) hoặc cập nhật `nearCamera` theo delta vị trí mỗi 2 ô để không bao giờ bị trống nền khi đi gần biên chunk.
2. **Fix Lỗi #2 (`build_overworld448_layer1_base.swift` → `compileWaterLayer()`):** Hoàn thiện logic bo góc lồi (convex corners) và loại bỏ mọi đoạn cắt thẳng trên góc vách đá bờ sông/hồ, sau đó re-export `Layer1_448x320_UnityBundle.bytes` & rebuild scene Unity kiểm chứng lại.
3. **Dựng Layer-2+ (Vách đá cao H2/H3/H4, cao nguyên, cầu thang đá, thác nước):** Sử dụng sẵn sheet [`wildernessTilesCliffsGrass_ValleyLip.png`](./ArtSource/Approved_V1_SunlitEarth_WB_Water/01_Tiles/wildernessTilesCliffsGrass_ValleyLip.png) và tuân thủ nghiêm [`CLIFF_AND_SHORE_GRASS_RULE.md`](./ArtSource/Approved_V1_SunlitEarth_WB_Water/CLIFF_AND_SHORE_GRASS_RULE.md) + bo góc mượt không bị cắt cạnh.
4. **Trồng cây, nhà cửa & ghép hệ thống gameplay/combat (`Assets/RPGCore/`).**
