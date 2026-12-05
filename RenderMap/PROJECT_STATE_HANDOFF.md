# PROJECT STATE HANDOFF — RenderMap (Unity 6.6 Action-Farming RPG Co-op)

> [!IMPORTANT]
> **CẬP NHẬT MỚI NHẤT (`2026-12-05` — `Overworld64x44` FORGE GRANITE V4 + BỘ BAKE CỎ FOOTHILL + BẢN VẼ `192×128` CO-OP 4 NGƯỜI):**
> - **ĐỌC FILE NÀY ĐẦU TIÊN KHI TIẾP QUẢN PHẦN MAP:** **[`./Overworld64x44_ForgeGranite_V4/HANDOFF_QUY_CHUAN_MAP_UNITY_V4.md`](./Overworld64x44_ForgeGranite_V4/HANDOFF_QUY_CHUAN_MAP_UNITY_V4.md)**
> - Chứa trọn bộ project Unity 6 `Overworld64x44` (đá sông Forge Granite V4 đạt **0 px rò cỏ–nước**, bo tròn mềm từng góc vịnh–mũi theo Ảnh 4, giữ 100% cỏ nắng `PainterlyGround`, `BladeField`, `WindGrass`, `RiverCurrent`, `MeadowDaylight`), bộ `Foothill_Grass_Bake_Tools`, quy chuẩn kỹ thuật 10 lớp Unity đầy đủ và bản vẽ `192×128` Co-op 4 người đã duyệt để mở rộng tiếp.

> [!CAUTION]
> **CẬP NHẬT MỚI NHẤT (`2026-12-01` — MAP ĐỒNG BẰNG `448×320 LAYER-1` UNITY 6 URP 2D ĐÃ FIX XONG CẢ 2 LỖI PLAYTEST!):**
> - **ĐỌC FILE NÀY ĐẦU TIÊN TRƯỚC KHI LÀM BẤT KỲ VIỆC GÌ VỀ MAP:** **[`./LAYER1_OVERWORLD_HANDOFF_AND_KNOWN_ISSUES.md`](./LAYER1_OVERWORLD_HANDOFF_AND_KNOWN_ISSUES.md)**
> - **QUY TẮC PHỦ CỎ MÉP ĐÁ BẮT BUỘC (CHO CẢ LAYER-1 & MỌI VÁCH ĐÁ LAYER-2+ SAU NÀY):** **[`./ArtSource/Approved_V1_SunlitEarth_WB_Water/CLIFF_AND_SHORE_GRASS_RULE.md`](./ArtSource/Approved_V1_SunlitEarth_WB_Water/CLIFF_AND_SHORE_GRASS_RULE.md)**
> - **Tiêu chuẩn màu mới đã khóa cứng (thay thế đất cát & nước Sapphire cũ):**
>   - Đất **`V1` Sunlit Valley Earth (`#C28E44`)** + 16 ô chi tiết hố lõm/sỏi kem/đá dăm + shader world-space không lặp gạch (`SH_Layer1EarthV1_URP.shader`)
>   - Nước **`W-B` Ngọc Lam (`#36BCC2 → #20A2AA → #188C98`)** + sóng nắng ngang động + bóng cầu (`SH_Layer1WaterWB_URP.shader`)
>   - Giữ **100% Pack Cỏ Gốc** (không đổi sang cỏ Valley), bỏ ô đất cuốc demo đặt sẵn ở Starter Farm, cỏ phủ >90% sát mép đá Granite chỉ chừa nhúm đất `2–5px`.
> - **Trạng thái 2 lỗi playtest:**
>   1. ✅ `BUG_01` (`ChunkStreamingController.cs`): **ĐÃ FIX & PASS test tự động** (giữ sẵn 3×3 chunk quanh nhân vật + re-eval mỗi 2 ô di chuyển → 0% pop-in ở biên chunk).
>   2. ✅ `BUG_02` (`build_overworld448_layer1_base.swift` → `compileWaterLayer()`): **ĐÃ FIX & kiểm chứng 1:1 trong Unity** (`UNITY_C09`, `UNITY_C10`, `UNITY_C02`, `UNITY_C05`, `UNITY_C07` — toàn bộ ~600 góc nhô & khúc sông giật cấp đều bo tròn mượt chuẩn Forge of the Fae).

> [!IMPORTANT]
> **TƯ LIỆU THAM KHẢO GỐC `FORGE OF THE FAE` (`2026-11-27` — 20 LỚP NGỮ PHÁP, 24 MAP GỐC, TEXTURE BACKUP & CATALOG VÁCH `V10`):**
> - Tài liệu tổng hợp: **[`./TONG_HOP_MAP_FORGE_OF_THE_FAE.md`](./TONG_HOP_MAP_FORGE_OF_THE_FAE.md)**
> - Kho tài nguyên gốc (giữ nguyên làm backup): **[`./ForgeOfTheFae_Complete_Handoff/`](./ForgeOfTheFae_Complete_Handoff/)**

> **Vị trí trên GitHub:** Repo `https://github.com/minhdang20203-design/map-he-thong-gameplay` → thư mục riêng **`RenderMap/`** *(tách biệt hoàn toàn với `Assets/RPGCore/` và `docs/` của hệ thống chiến đấu/gameplay; mọi đường dẫn tương đối bên dưới tính từ thư mục gốc `RenderMap/`)*.  
> **Câu mở đầu copy-paste khi mở phiên AI mới:**  
> *"Pull repo `map-he-thong-gameplay`, đọc kỹ `RenderMap/LAYER1_OVERWORLD_HANDOFF_AND_KNOWN_ISSUES.md` và `RenderMap/ArtSource/Approved_V1_SunlitEarth_WB_Water/CLIFF_AND_SHORE_GRASS_RULE.md` đầu tiên, rồi xem 2 ảnh lỗi trong `RenderMap/ArtSource/Overworld_448x320_Layer1_Base/Known_Issues_Playtest_2026_11_30/`. Giữ nguyên tuyệt đối `Assets/RPGCore/` và `docs/`. Hôm nay ta fix dần Lỗi #1 (ChunkStreamingController load trễ), Lỗi #2 (bo góc các vách đá bờ nước không bị cắt thẳng), rồi chuẩn bị lên Layer-2 nhé!"*  
> **Cập nhật lần cuối:** `2026-11-30` | **Trạng thái Unity:** Đã dựng & kiểm chứng **Map Đồng Bằng `448×320 Layer-1` (`01_Overworld_448x320_Layer1.unity`, 35 Chunk, 0 lỗi compile/shader)** trong Unity `6000.6.9f1`, có đủ bộ Builder C# (`Overworld448Layer1SceneBuilder.cs`), Shader HLSL & Bundle nhị phân `5.4 MB` trong `RenderMap/Assets/_Project/`.

---

## 1. CÁC QUYẾT ĐỊNH CỐT LÕI ĐÃ KHÓA CỨNG (LOCKED — KHÔNG ĐƯỢC PHÁ VỠ)

| Hạng mục | Quy chuẩn khóa cứng |
|---|---|
| **Engine & Chuẩn Pixel** | Unity `6000.6.9f1` — URP 2D (`17.6.0`), **`32 × 32 px / tile (PPU = 32)`** toàn dự án. Nhân vật Chí Tham: `Assets/_Project/Art/Characters/chitham_8dir_walk_32x64_PPU32.png` (`1×2` ô, `32×64 px`). `FilterMode.Point`, `MipMaps = false`, `Compression = None`, Alpha cứng `0/255`. |
| **Camera Pixel-Perfect** | Nông trại/Overworld: **`640 × 360 px`** (`20 × 11.25` ô, `orthoSize = 5.625`, `GridSnapping.PixelSnapping`). Map Đánh Boss (giai đoạn sau): **`800×450` / `960×540`**. |
| **Hệ Màu Kép Khóa Cứng** | **Overworld / Farm — `Option B` (`01A`):** Đá vôi sáng nắng (`#DFD6C5 → #C9BFAE → #AFA594 → #948B81 → #726A6A`) → bóng chàm lạnh (`#524D58 → #37374A → #23263C`) & khe navy **`#131932`** *(cấm `#000000`, cấm đá tím mận/cam nâu)*; Nước Sapphire (`#18416E → #216291 → #338AA8`, bọt `#E6F7FF`); Cỏ 3 sắc độ Sáng (`#88BA56`) → Trung (`#5E9848`) → Đậm (`#3C6B3F → #264A3B`); Gỗ sồi ấm (`#2B1714 → #78452A → #A6683C → #D19258`); Cây Lá Thu / Cây Thế Giới (`#3D1118 → #751D20 → #B03622 → #DE6228 → #F5AA3B`).<br>**Boss Arena — `Option C`:** Swap 1-đổi-1 sang bazan tím khói, rêu ngọc bích & hồ chàm (`09_BossArena_OptionC_Tiles/`). |
| **Chiều Cao Vách Đá Chuẩn** | • **Vách Chuẩn `H2 ↔ H3`:** **3 hàng tile (`R17 + R21 + R22`) = `~72 px` (`1,15×` Chí Tham)** + Cầu thang 5 bậc (`96×88 px`).<br>• **Vách Núi Cao `H3 ↔ H4`:** **4 hàng tile (`R17 + R20 + R21 + R22`) = `~102 px` (`1,6×` Chí Tham)** + Cầu thang 7 bậc (`96×112 px`).<br>• **Vách Thấp ven đảo `H0 ↔ H1` & `H1 ↔ H2`:** **2 hàng tile (`R4 + R5`) = `~38 px`** + Cầu thang 3 bậc (`96×64 px`). |
| **Kiến trúc Co-op 8 Người** | Client-hosted Listen Server + Join by Code (`com.unity.netcode` `GhostObject` Host Mode + Relay), tách khu bằng **Spatial Zone Offsets (`ZoneId`)** — xem `Documentation/PROJECT_FOUNDATION_BIBLE.md`. |

---

## 2. TOÀN BỘ SẢN PHẨM ĐÃ CHỐT & VỪA BỔ SUNG TRONG PHIÊN `2026-11-26`

### A. ✅ Bộ Texture `Pack_Overworld_01A_32px` (320 file gốc `01A` + **21 file Modular mới**)
- **Thư mục chính thức:** `ArtSource/CleanSlate_V2/Pack_Overworld_01A_32px/`
- **Các bổ sung mới vừa hoàn thiện & đã kiểm duyệt:**
  1. **Cỏ 3 sắc độ Dual-Grid + Bãi đất cong mềm + Chi tiết cỏ li ti *(user xác nhận "cỏ ổn ổn rồi")*** — xem `PREVIEW_31_DualGrid_3ShadeGrass_01A.png` & `UnityV2_Shots/UNITY_SHOT_04_Organic3ShadeGrass_Clearing.png`:
     - `01_Tiles/wildernessTilesGrass_MidTone01A.png` (lớp cỏ trung gian chuẩn `01A`)
     - `01_Tiles/DUALGRID_GrassMid_01A_16tile.png`, `DUALGRID_GrassDark_01A_16tile.png`, `DUALGRID_DirtClearing_01A_16tile.png` *(Dual-Grid Marching Squares 16-tile đặt lệch `(-0.5, -0.5)` → 0 góc vuông cứng!)*
     - `01_Tiles/wildernessTilesGrass_Tufts01A.png` (cụm ngọn cỏ nhỏ, hoa trắng/vàng li ti, sỏi `01A`)
  2. **Đất Cuốc Farm nối khít kiểu Stardew Valley (`16-tile` NSEW autotile, không hở khe giữa các ô)** — xem `PREVIEW_30_NewModularPacks_01A_2x.png` & `UnityV2_Shots/UNITY_SHOT_01_StarterFarm_SeamlessSoil.png`:
     - `01_Tiles/FARM_Soil_01A_Dry_16tile.png` & `01_Tiles/FARM_Soil_01A_Wet_16tile.png`
     - Kèm custom `FarmSoilRuleTile.cs` nên **đất khô và đất ướt tự nối khít liền mạch với nhau 100%** khi cuốc/tưới bất kỳ ô cỏ/đất nào.
  3. **Cầu Thang Đá `01A` Đa Hướng (Đông / Tây — `3T` 5 bậc & `4T` 7 bậc):**
     - `01_Tiles/MODULAR_Stairs_01A_East_3T_128x96.png`, `West_3T_128x96.png`, `East_4T_160x96.png`, `West_4T_160x96.png`
  4. **Cầu Vòm Gỗ Modular nối dài mọi độ rộng lòng sông (`W` + `Mid`/`MidPillar` × N + `E`, tách sẵn `*Above` Y-Sort):**
     - `03_Bridges/MODULAR_ArchBridge_01A_Hor_{W,Mid,MidPillar,E}_{Base,Above}.png` & `Vert_{Top,Mid,Bot}_Base.png`
- **Script sinh pack (Swift trên macOS):** `Tools/build_missing_modular_01A_packs.swift`, `Tools/build_grass_midtone_and_tufts_01A.swift`, `Tools/build_dualgrid_terrain_01A.swift`.

### B. ✅ Bộ Code Unity 6 Dựng Map Thô `448 × 320` (`35` Chunk `64 × 64`)
- **Nằm trọn trong:** `RenderMap/Assets/_Project/Scripts/` (gồm đầy đủ `.asmdef` để chép vào bất kỳ project Unity 6 URP 2D nào trên PC là biên dịch 0 lỗi ngay):
  - `Editor/Overworld448SceneBuilder.cs`: Menu **`RenderMap > 2B. Build 448x320 Raw Map + Export 6 Preview PNGs`** — tự import & slice `32×32`, tạo `AnimatedTile` nước Sapphire `4f` (`SyncAnimation`), tạo `FarmSoilRuleTile` Dry/Wet + kiểm tra tự động `3×3`, tạo `Overworld_01A_32px_Palette.prefab` (`GridPalette`), sinh đủ `7×5 = 35` Chunk `64×64` + `CompositeCollider2D`, đặt Chí Tham + Camera `640×360`!
  - `Presentation/ChunkStreamingController.cs`: Culling 35 Chunk theo camera (chỉ bật `2–4` Chunk quanh camera khi Play Mode, 60fps).
  - `Gameplay/FarmSoilRuleTile.cs` & `Gameplay/ChunkedFarmSoilInteractor.cs`: Cuốc đất (`E` / Chuột trái), tưới nước (`Q` / Chuột phải), xóa về cỏ (`R`) trên mọi ô cỏ/đất hợp lệ toàn map.
  - `Gameplay/PlayerController2D.cs` & `Presentation/PixelCameraFollow2D.cs`.
- **Ảnh chụp thực tế từ Unity `6000.6.9f1` (V2):** `ArtSource/CleanSlate_V2/UnityV2_Shots/UNITY_SHOT_01..06.png`.

### C. ✅ Bản Đồ `448 × 320` & Gói Tài Nguyên Gốc
- Master Blueprint & Data Mask: `ArtSource/CleanSlate_V2/WorldMap_448x320/` (`PREVIEW_25`, `WorldData_448x320_MasterMask.png`).
- Gói texture gốc đầy đủ 813 files: `ArtSource/ExternalPack_Raw/` (giữ nguyên để làm `Cave/` & `Interiors/` ở giai đoạn sau).

---

## 3. CÁCH ĐỒNG BỘ LÊN PC WINDOWS (3 BƯỚC NHANH)
1. Trên PC, `git pull` repo `map-he-thong-gameplay`.
2. Trong project Unity 6 URP 2D trên PC (đã có `com.unity.2d.tilemap`, `com.unity.2d.tilemap.extras`, `com.unity.2d.sprite`, `com.unity.render-pipelines.universal`, `com.unity.inputsystem`):
   - Copy `RenderMap/Assets/_Project/` vào `Assets/_Project/`.
   - Copy `RenderMap/ArtSource/CleanSlate_V2/Pack_Overworld_01A_32px/01_Tiles/*.png` → `Assets/_Project/Art/Tilesets/Overworld_01A_32px/01_Tiles/`.
   - Copy `RenderMap/ArtSource/CleanSlate_V2/Pack_Overworld_01A_32px/03_Bridges/*.png` → `Assets/_Project/Art/Tilesets/Overworld_01A_32px/03_Bridges/`.
   - Copy `RenderMap/ArtSource/CleanSlate_V2/WorldMap_448x320/WorldData_448x320_MasterMask.png` → `Assets/_Project/Data/Overworld_448x320/`.
   - Đảm bảo `TagManager.asset` có đúng thứ tự Sorting Layers: `Water < Island < Cliffs < Bridges < Objects < Overhead`.
3. Vào menu Unity: **`RenderMap > 2B. Build 448x320 Raw Map + Export 6 Preview PNGs`** → sinh ra ngay scene `Assets/_Project/Scenes/01_Overworld_448x320.unity`!

---

## 4. VIỆC CẦN XỬ LÝ TIẾP KHI LÊN PC
1. **Tinh chỉnh Vách Đá Núi (`H3` `72px` & `H4` `102px`) cho mượt tự nhiên hơn:**
   - Phần **Cỏ 3 sắc độ Dual-Grid**, **Đất cuốc Stardew Valley**, và **Đảo Cây Thế Giới bát giác 45° (`UNITY_SHOT_02`, `UNITY_SHOT_04`)** đã ổn.
   - Phần cần làm đẹp thêm trên PC (xem rõ tại `UNITY_SHOT_03` & `UNITY_SHOT_06`):
     - Dọn khe dải dọc 2 ô bị kẹt bên phải Hẻm Thác Tây Bắc (`UNITY_SHOT_03`).
     - Thay các bậc vuông `8×4` trên viền núi `H3`/`H4` bằng **bộ góc chéo `45°` (`c=6..13, r=12..22`) + góc lõm (`c=18..25, r=12..21`)** (hoặc tạo bộ RuleTile/Stamp chuẩn trên Tile Palette Unity để vẽ/tinh chỉnh tay các đường vách chính cho đẹp như `PREVIEW_28` & `01A`).
     - Thêm bóng phản chiếu nước mảnh dưới chân vách & cầu (tùy chọn `SH_WaterMirror2D_URP`).
2. **Hoàn thiện 3 Asset Top-Down `32px` còn thiếu & Trồng Cây / Dựng Công Trình:**
   - **Nhà Khởi Đầu (`8×7` ô = `256×224 px`)** & **Shipping Bin (`2×2` ô = `64×64 px`)** + Hàng rào gỗ & Đèn đá `01A` (tách Emission Mask cho URP 2D Point Light).
   - **Cây Thế Giới (`14×16` ô = `448×512 px`)** đặt lên sân đá cuội bát giác Đảo Cây TG (`(178, 118)`).
   - Trồng hệ cây Sồi / Thông / Lá Thu từ `02_Trees/` (nhớ làm sạch ~600px bóng tím mận còn sót ở `wildernessObjectsTreesAutumnalElderB` trước khi đặt; dùng cặp `*Above.png` cho Y-Sort!), đá nổi nước `4f`, Cửa Hang Thác `8f` & Khu Cắm Trại.
3. **Giai đoạn sau:** Tích hợp hệ thống gameplay/combat trong `Assets/RPGCore/`, hệ thống chặt cây/trồng trọt/xây nhà (Chunk Delta State), Map Biển, Map Làng, Hang Mỏ, Boss Arena (`Option C`) và Co-op 8 người.
