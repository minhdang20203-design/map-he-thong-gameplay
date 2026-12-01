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

## 2. TRẠNG THÁI 2 LỖI PLAYTEST (`2026-11-30`) — ✅ CẢ HAI ĐÃ ĐƯỢC FIX & KIỂM CHỨNG (`2026-12-01`)

> **Trạng thái hiện tại (`2026-12-01`):** Cả **Lỗi #1** và **Lỗi #2** đều đã được sửa triệt để, chạy pass test hồi quy tự động trong Unity `6000.6.9f1` (`ChunkStreaming BUG_01 regression check PASS`, `FarmSoilRuleTile 3x3 check PASS`, 0 lỗi compile/shader) và xác nhận trực quan 1:1 qua 11 ảnh chụp thật từ Camera Unity URP 2D (`UNITY_C01`..`UNITY_C10` + `UNITY_00`).

---

### ✅ LỖI #1 (ĐÃ FIX) — Map Phải Đi Sát Tới Ranh Giới Chunk Mới Chịu Load (Chunk Streaming Pop-In)

![Lỗi #1 trước khi fix](./ArtSource/Overworld_448x320_Layer1_Base/Known_Issues_Playtest_2026_11_30/BUG_01_ChunkStreaming_LateLoad_Boundary.jpg)

- **Nguyên nhân gốc đã xử lý:** Trong [`ChunkStreamingController.cs`](./Assets/_Project/Scripts/Presentation/ChunkStreamingController.cs), câu lệnh `if (!force && fcx == _lastFocusCx && fcy == _lastFocusCy) return;` thoát sớm khi nhân vật vẫn ở trong cùng chunk `64×64`, đồng thời Play Mode chỉ kiểm tra `nearCamera` mà không giữ `withinRadius`.
- **Đã sửa hoàn chỉnh (`2026-12-01`):**
  1. Theo dõi thêm `_lastEvalPos` & `_lastCamOrtho`: tự đánh giá lại mỗi khi camera/nhân vật di chuyển `>= 2` ô hoặc đổi mức zoom (không bị khóa cứng theo chỉ số chunk).
  2. Luôn giữ sẵn toàn bộ vùng **`3×3` chunk quanh nhân vật (`withinRadius`, `activeRadius = 1`)** kết hợp `nearCamera` có đệm nhìn trước `cameraLookaheadTiles = 16f` → chunk kế tiếp luôn active trước ít nhất `64` ô (~3 màn hình) ở mọi hướng, 0% pop-in và collider biên luôn bật sẵn.
  3. Đã bổ sung bài test tự động `VerifyChunkStreamingNoPopIn` trong `Overworld448Layer1SceneBuilder.cs` và xác nhận **PASS** (`activeChunks=9`, cả 4 chunk lân cận N/S/E/W đều active trước khi bước tới biên `y=191.5`).

---

### ✅ LỖI #2 (ĐÃ FIX) — Các Phần Góc Nhô Của Vách Đá Bờ Nước Bị Cắt Thẳng, Không Được Bo Góc

![Lỗi #2 trước khi fix](./ArtSource/Overworld_448x320_Layer1_Base/Known_Issues_Playtest_2026_11_30/BUG_02_ShoreCliff_Uncurved_CutCorners.jpg)

- **Nguyên nhân gốc đã xử lý:** Trong `compileWaterLayer()` của [`Tools/build_overworld448_layer1_base.swift`](./Tools/build_overworld448_layer1_base.swift), Pass 4 (bo góc lồi) vừa đặt điều kiện quá chặt (`isW(u-1, y+1) && isW(u+1, y-1)` nên bỏ sót 579/606 góc giật cấp 1 macro-cột = 2 ô), vừa bị lệch `±1` ô ngang và `-1` ô dọc trên góc `SW`/`SE` so với chuẩn căn trục thật của *Forge of the Fae* (`forestPathRiverBend`).
- **Đã sửa hoàn chỉnh (`2026-12-01`):**
  1. Chỉnh Pass 4 khớp **100% căn trục thật của *Forge of the Fae*** cho đủ cả 4 hướng `NW / NE / SW / SE`:
     - **Mũi đất rộng (≥ 2 macro-cột):** Dùng bộ bo 3 cột Đảo Lớn `(15..17, 0..1 / 2..4)` và `(18..20, 0..1 / 2..4)` căn chính xác cùng hàng với bờ ngang `(2..3, 0..1 / 4..5)` và cùng cột với bờ đứng `(0..1 / 4..5, 2..3)`.
     - **Khúc sông giật cấp 1 macro-cột (2 ô — đúng trường hợp `BUG_02`):** Dùng bo 2 cột Đảo Lớn `(15..16, 2..4)` & `(19..20, 2..4)` cho `SW/SE` nối liền vào góc lõm `(4..5, 0..1)` / `(0..1, 0..1)`, và bo 2 cột Đảo Nhỏ `(17..18, 5..6)` & `(19..20, 5..6)` cho `NW/NE` nối liền vào `(4..5, 4..5)` / `(0..1, 4..5)`.
     - **Mũi đất hẹp cao 2 ô:** Tự dùng bo 2 hàng Đảo Nhỏ `(17..18, 7..8)` / `(19..20, 7..8)` để không đè lên bờ Bắc phía trên.
  2. Mở rộng điều kiện nhận diện bờ chứa đất trong `Overworld448Layer1SceneBuilder.cs` thành `!(tc <= 5 && tr >= 6)` để các tile góc bo Đảo Nhỏ (`c=15..20, r=5..8`) gần cầu vẫn được mask đá sạch 100%.
  3. Đã xuất lại `Layer1_448x320_UnityBundle.bytes` + `TEX_Layer1_WaterData_1792x1280.png`, rebuild `01_Overworld_448x320_Layer1.unity` và kiểm chứng 1:1 trực tiếp trên 2 góc sông uốn dọc mới `UNITY_C09_WestRiver_RoundedCorners.png` & `UNITY_C10_SouthRiver_RoundedCorners.png`!

| Khúc sông uốn dọc Tây (`UNITY_C09`) | Khúc sông uốn dọc Nam (`UNITY_C10`) |
| :---: | :---: |
| ![C9 Fixed](./ArtSource/Overworld_448x320_Layer1_Base/Unity_Layer1_Shots/UNITY_C09_WestRiver_RoundedCorners.png) | ![C10 Fixed](./ArtSource/Overworld_448x320_Layer1_Base/Unity_Layer1_Shots/UNITY_C10_SouthRiver_RoundedCorners.png) |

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
