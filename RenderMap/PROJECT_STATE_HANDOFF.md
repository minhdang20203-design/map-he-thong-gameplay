# PROJECT STATE HANDOFF — RenderMap (Unity 6.6 Action-Farming RPG Co-op 8 Người)

> **Vị trí trên GitHub:** Repo `https://github.com/minhdang20203-design/map-he-thong-gameplay` → thư mục riêng **`RenderMap/`** *(tách biệt hoàn toàn với `Assets/RPGCore/` và `docs/` của hệ thống chiến đấu/gameplay; mọi đường dẫn tương đối bên dưới tính từ thư mục gốc `RenderMap/`)*.  
> **Câu mở đầu copy-paste cho phiên chat mới (ngày mai ở trường):**  
> *"Đọc kỹ `RenderMap/PROJECT_STATE_HANDOFF.md` trong repo `map-he-thong-gameplay` trước, xem `PREVIEW_25`, `PREVIEW_28` và `PREVIEW_29` để nắm đúng bản đồ `448×320` đã chốt và trọn bộ 320 texture `Pack_Overworld_01A_32px` (đã đổi màu chuẩn `01A` + chiều cao vách `72px/102px`), rồi ta làm tiếp bước tiếp theo."*  
> **Cập nhật lần cuối:** `2026-11-26 01:08` | **Unity `Assets/`:** **CHƯA đụng vào Unity** (toàn bộ art & map hiện ở thư mục riêng `RenderMap/` để chuẩn bị sạch trước khi đóng gói vào Unity 6).

---

## 1. CÁC QUYẾT ĐỊNH CỐT LÕI ĐÃ KHÓA CỨNG (LOCKED — KHÔNG ĐƯỢC PHÁ VỠ)

| Hạng mục | Quy chuẩn khóa cứng |
|---|---|
| **Engine & Chuẩn Pixel** | Unity `6000.6.9f1` — URP 2D (`17.6.0`), **`32 × 32 px / tile (PPU = 32)`** toàn dự án. Nhân vật Chí Tham: `Assets/_Project/Art/Characters/chitham_8dir_walk_32x64_PPU32.png` (`1×2` ô, `32×64 px`, giữ nguyên). `FilterMode.Point`, `MipMaps = false`, `Compression = None`, Alpha cứng `0/255`. |
| **Camera Pixel-Perfect** | Nông trại/Overworld: **`640 × 360 px`** (`20 × 11.25` ô, `orthoSize = 5.625`). Map Đánh Boss (giai đoạn sau): **`800×450` / `960×540`**. |
| **Hệ Màu Kép Khóa Cứng** | **Overworld / Farm — `Option B` (Chuẩn `01A`, `Documentation/Redesign_CleanSlate/palette_overworld_farm_aseprite.gpl`):** Đá vôi sáng nắng (`#DFD6C5 → #C9BFAE → #AFA594 → #948B81 → #726A6A`) chuyển bóng chàm lạnh (`#524D58 → #37374A → #23263C`) & khe navy **`#131932`** *(cấm `#000000`, cấm đá tím mận/cam nâu)*; Nước Sapphire (`#18416E → #216291 → #338AA8`, bọt `#E6F7FF`); Cỏ xuân trung tính–sáng (`#3C6A3E → #5E9448 → #88BA56 → #A4CE64`, không tô sẵn nắng hoàng hôn để chạy tốt URP 2D Sáng/Trưa/Chiều/Tối); Gỗ sồi ấm (`#2B1714 → #78452A → #A6683C → #D19258`); Cây Lá Thu / Cây Thế Giới (`#3D1118 → #751D20 → #B03622 → #DE6228 → #F5AA3B`).<br>**Boss Arena — `Option C` (`palette_boss_arena_aseprite.gpl`):** Swap 1-đổi-1 sang bazan tím khói, rêu ngọc bích & hồ chàm. |
| **Chiều Cao Vách Đá Chuẩn** | **Khóa 3 cấp chiều cao vách trên lưới `32×32` (đã duyệt ở `PREVIEW_28`):**<br>• **Vách Chuẩn `H2 ↔ H3` *(chính)*:** **3 hàng tile (`R17 + R21 + R22`) = `~72 px` (`1,15×` Chí Tham `64px`)** + **Cầu thang 5 bậc** (`96×88 px`).<br>• **Vách Núi Cao `H3 ↔ H4`:** **4 hàng tile (`R17 + R20 + R21 + R22`) = `~102 px` (`1,6×` Chí Tham)** + **Cầu thang 7 bậc** (`96×112 px`).<br>• **Vách Thấp ven hồ `H0 ↔ H1`:** **2 hàng tile (`R4 + R5`) = `~38 px`** + Cầu thang 3 bậc (`96×64 px`). |
| **Kiến trúc Co-op 8 Người** | Client-hosted Listen Server + Join by Code (`com.unity.netcode` `GhostObject` Host Mode + Relay), tách khu bằng **Spatial Zone Offsets (`ZoneId`)** — chi tiết xem `Documentation/PROJECT_FOUNDATION_BIBLE.md`. |

---

## 2. TOÀN BỘ SẢN PHẨM ĐÃ CHỐT TRONG PHIÊN NÀY (NGOÀI UNITY `Assets/`)

### A. ✅ BỘ TEXTURE OVERWORLD CHÍNH THỨC — **320 File `32×32 px` Đã Đổi Màu Chuẩn `01A`** (`Pack_Overworld_01A_32px`)
- **Thư mục chính thức:** `ArtSource/CleanSlate_V2/Pack_Overworld_01A_32px/`
- **Script batch biên dịch (C#/.NET trên Windows, chạy 4 giây):** `Tools/batch_recolor_overworld_01A.cs` *(thuật toán **1-đổi-1 Indexed Exact-Hex Palette Remap** — 0% nhòe, 0% halo, alpha cứng 0/255)*.
- **Các ảnh kiểm duyệt đã chốt 100%:**
  - `PREVIEW_23_ExternalPack_MapRenderKit_Audit.png` — Kiểm duyệt lọc 813 file gốc (tách sạch hệ `32×32` khỏi `16×16` cũ).
  - `PREVIEW_26_Pilot_01A_BeforeAfter_Comparison.png` — So sánh trực tiếp Before (gốc tím-nâu) vs After (`01A` Option B) + đối chiếu khớp 100% với mảnh đá `Spec02 01A`.
  - `PREVIEW_28_Pilot_01A_CliffHeight_Comparison_2x.png` — Ghép thử góc map thực chiến `2x` Pixel Zoom với **Chí Tham (`64px`)**, kiểm chứng chiều sâu vách `~72px` (`1,15×` NV), vách núi cao `~102px` (`1,6×` NV) + bonus swap `Option C` Boss Arena!
  - `PREVIEW_29_Pack_Overworld_01A_32px_CompleteAtlas.png` — Atlas xác nhận toàn bộ **320 file** sau batch recolor.
- **Cấu trúc 9 thư mục sạch trong `ArtSource/CleanSlate_V2/Pack_Overworld_01A_32px/`:**
  1. `01_Tiles/` (**9 files**): `wildernessTilesGrass.png` (`1024×1024` — cỏ sáng `H2` + cỏ rừng `H3` + lỗ cắt cỏ rủ), `wildernessTilesCliffsGrass.png` (`1024×1024` — vách đá vôi `01A` phủ cỏ 2 cỡ thấp/cao, 90°/45°), `wildernessTilesCliffs.png` (`1024×1024` — đường đất taupe `01A` + vách đá), `wildernessTilesCliffsWater.png` (`1344×576` — 4 frame nước Sapphire + bờ 90°/45° + thác cao & thác bậc thấp), `wildernessTilesCliffsWaterMask.png`, `wildernessTilesFlowers.png`, `wildernessTilesBridge.png`, **`MODULAR_Stairs_01A_Standard3T_96x88.png` (5 bậc)**, **`MODULAR_Stairs_01A_Grand4T_96x112.png` (7 bậc)**.
  2. `02_Trees/` (**22 files**): Đủ Sồi (`Oak*`), Thông (`Pine*`), Cây Lá Thu đỏ-cam-vàng (`Autumnal*`) — **kèm đầy đủ lớp tán `*Above.png` tách sẵn cho Y-Sort!**
  3. `03_Bridges/` (**40 files**): Cầu vòm gỗ sồi (`Horizontal`, `Vertical`, `SE`, `SW` + `*Above`), Cầu ván phẳng modular + lan can, Cầu rêu dọc.
  4. `04_Rocks_And_Cliffs/` (**87 files**): 12 đá mặt đất `01A` + 12 bóng riêng, 16 frame đá nổi nước động (`4f`), 23 mỏm đá nhô vách (`CliffOutcroppings`), 24 `JumpPoints`.
  5. `05_Plants_Flowers_Mushrooms/` (**27 files**): 9 mẫu hoa, 5 cỡ bụi rậm, dương xỉ, 9 mẫu nấm.
  6. `06_SetPieces_Campsite_CaveEntrance/` (**70 files**): **Cửa Hang Thác Nước 8 frame động (`CaveEntrance/`)**, Khu cắm trại (`Campsite/` — lều, bếp lửa, khúc gỗ, gốc cây), Rừng thiêng (`SecludedGrove*`), Thùng gỗ/Rương gỗ/Biển chỉ đường (`SignPost`).
  7. `07_Bog_LakeDecor/` (**32 files**): Tiểu đảo cỏ mặt nước, lá sen đơn/nhóm, hoa sen nước, bèo tây, rêu, cây đầm lầy.
  8. `08_Interactive_And_VFX/` (**27 files**): Bụi quả mọng & hoa huệ thu hoạch được (animation đầy đủ), Rương báu 3 hướng (đóng/mở/transition), VFX tia nắng `SunBeam`, đốm nắng, sương mù, mây phủ.
  9. `09_BossArena_OptionC_Tiles/` (**6 files bonus**): Trọn bộ tile cốt lõi + cầu thang 5/7 bậc đã swap sẵn sang **`Option C` (Map Boss)**.

### B. ✅ BẢN ĐỒ OVERWORLD ĐÃ CHỐT CỨNG — **`448 × 320` Ô (`7 × 5 = 35` Chunk `64×64`)**
- **Thư mục chính thức:** `ArtSource/CleanSlate_V2/WorldMap_448x320/`
- **Ảnh phác thảo đã chốt:** `ArtSource/CleanSlate_V2/WorldMap_448x320/PREVIEW_25_WorldMap_448x320_NoOcean_WorldTree.png`
- **File dữ liệu map gốc (`1px = 1 ô` để Unity đọc thẳng sinh 35 Chunk):** `ArtSource/CleanSlate_V2/WorldMap_448x320/WorldData_448x320_MasterMask.png`
  - Mã hóa kênh màu: `R = Elevation (0..4) * 50`, `G = SurfaceCode * 16`, `B = ChunkIndex * 7`, `A = 255` (chi tiết xem `Tools/render_new_worldmap_448x320_v6.cs`).
- **Quy cách bản đồ `448 × 320` đã khóa:**
  - **Kích thước:** **`448 × 320` ô** (`143.360` ô = `14.336 × 10.240 px` ở `PPU 32` = `22,4 × 28,4` màn hình `640×360`, gọn hơn `-27%` so với bản `512×384` cũ, chia chẵn **`7 × 5 = 35` Chunk `64×64`**).
  - **Tách riêng Map Biển, Map Làng, Map Cổng Boss & Map Rừng Sâu** qua **4 lối ra biên bản đồ**:
    - Bắc: `-> Map Cổng Boss` | Đông: `-> Map Làng` | Tây: `< Map Rừng Sâu` | Nam: `v -> Map Biển`.
  - **Bố cục cảm hứng trực tiếp từ Ảnh Mẫu 1 + Tỷ lệ thoáng cho Co-op 8 người:**
    - **Dải Núi Bậc Thang Tây Bắc & Đông Bắc (`H3` vách `72px` + Đỉnh `H4` vách `102px` — `21,9%` map):** Có **Hẻm Thác Nước 3 Bậc Tây Bắc** đổ qua **Cầu Vòm Gỗ**, **Cửa Hang Thác Nước 8f**, **Thung Lũng & Khu Cắm Trại**; phía Đông Bắc giữ **Hồ Rừng Đông** độc lập (đã bỏ suối & 2 thác Đông Bắc theo yêu cầu).
    - **Hồ & Đảo Cây Thế Giới (`(178, 204)`):** Đảo 2 tầng (`H1` vòng cỏ + `H2` sân đá cuội cho **Cây Thế Giới `14×16` ô**) đón nước từ bậc ghềnh sông chính, nối **2 cầu gỗ Tây/Đông** sang khu Nhà Khởi Đầu và Đại Đồng Bằng!
    - **Đại Đồng Bằng Nông Trại (`H2` — `98.107` ô = `68,4%` toàn map!):** Mở rộng bát ngát cả phía Tây (Nhà Khởi Đầu `8×7` + Shipping Bin `2×2` + Ruộng mẫu) lẫn trung tâm Đông–Nam (đã xóa sạch ụ đồi chắn giữa đồng bằng) để **8 người chơi khai hoang, cuốc đất & xây nhà tự do**!
    - **Mặt nước (Sông + Thác 3 bậc + Hồ Cây TG + Hồ Rừng Đông):** `13.161` ô (`9,2%`). **Tổng đất chơi & xây tự do: `130.199` ô (`90,8%`)**.

### C. 📦 NGUỒN GỐC & TÀI NGUYÊN LƯU KÈM TRONG REPO GITHUB
- **Gói texture gốc đầy đủ (813 files):** `ArtSource/ExternalPack_Raw/` (`01_Tilesets/`, `02_MapProps_Interactive/`, `04_Extra_TiledAtlases/`) — giữ nguyên 100% file gốc để có thể lấy thêm `Cave/` (cho Hang Mỏ & Boss Arena) hoặc `Interiors/` (cho Nội thất nhà) ở các giai đoạn sau!
- **Bộ đá dự phòng 29 mảnh `Spec02`:** `ArtSource/CleanSlate_V2/Pack_Spec02_360_01A/` (giữ lưu trữ).

---

## 3. QUY TẮC KỸ THUẬT & NHỮNG THỨ CẤM LẶP LẠI (CHO PHIÊN MỚI!)

1. **⛔ CẤM TRỘN HỆ `16×16` CŨ VÀO OVERWORLD `32×32`:** Tuyệt đối **KHÔNG** dùng `ArtSource/ExternalPack_Raw/01_Tilesets/01_Tilesets/Final/*.png`, `allCities.png`, `worldmap*.png`, `train scene/` hay `04_Extra_TiledAtlases/` (nền hồng `#FF0080` trùng lặp) để ghép vào Overworld `32px`. Chỉ dùng **`ArtSource/CleanSlate_V2/Pack_Overworld_01A_32px/`**!
2. **⛔ KHÔNG DÙNG `BuildingFiorasworkshop_*` CHO FARM TOP-DOWN:** Vì phối cảnh nghiêng 3/4 isometric (lệch góc nhìn top-down của nông trại). Nhà Khởi Đầu (`8×7`), Shipping Bin (`2×2`), Đất Cuốc Farm (Khô/Ướt) và Cây Thế Giới (`14×16`) sẽ được vẽ/bổ sung đúng phối cảnh top-down chuẩn `01A` ở bước tiếp theo!
3. **⛔ CHƯA ĐỤNG UNITY CHO ĐẾN KHI ĐỦ ASSET CÒN THIẾU & TEST SLICE LỚN:** Khi vào Unity 6, map `448×320` **BẮT BUỘC chia `7 × 5 = 35` Chunk `64×64` ô** với camera-radius Chunk Culling (`2–4` Chunk hoạt động quanh camera, 60fps).
4. **⚙️ Môi trường Windows / macOS:** Toàn bộ script mới nằm ở `Tools/*.cs` (chạy siêu nhanh bằng PowerShell `Add-Type -ReferencedAssemblies System.Drawing` trên Windows, không cần cài thêm Python/PIL). Trên macOS vẫn có thể viết script Swift hoặc .NET tương đương. Khi gọi `image-generator`, tuyệt đối **KHÔNG nhắc tên game có bản quyền**.

---

## 4. LỘ TRÌNH BƯỚC TIẾP THEO (NGÀY MAI TIẾP TỤC KHÔNG GIÁN ĐOẠN!)

1. **Bước 1 — Hoàn thiện 4 Asset Top-Down `32px` Còn Thiếu Đồng Bộ 100% Với `Pack_Overworld_01A_32px`:**
   - **Đất Cuốc Farm (`32×32` — Khô / Ướt, đủ 16-tile autotile bo góc)** + 1–2 mẫu cây trồng thử nghiệm.
   - **Nhà Khởi Đầu (`8×7` ô = `256×224 px`)** & **Shipping Bin (`2×2` ô = `64×64 px`)** + Hàng rào gỗ & Đèn đá `01A` (tách Emission Mask cho URP 2D Point Light).
   - **Cây Thế Giới (`14×16` ô = `448×512 px`)** chuẩn `03_world_tree_island_concept.png` khớp 100% dải màu `Autumnal` vừa khóa!
   - Ghép 1 bản **Preview Slice Thực Chiến (`48×36` ô, `2x` zoom)** trích trực tiếp từ khu **Nhà Khởi Đầu + Hồ & Đảo Cây Thế Giới + Hẻm Thác 3 Bậc** trong `WorldData_448x320_MasterMask.png` để duyệt lần cuối trước khi mở Unity.
2. **Bước 2 — Đóng Gói Vào Unity 6 (`6000.6.9f1`) & Dựng Hệ Thống 35 Chunk (`448×320`):**
   - Nhập toàn bộ `Pack_Overworld_01A_32px` + 4 asset mới vào `Assets/_Project/Art/Tilesets/Overworld_01A_32px/` (`PPU = 32`, `Point`, `Compression = None`, `MipMaps = false`).
   - Dựng RuleTile (cỏ `H2/H3`, vách đá `72px` & `102px`, nước & thác 4 frame animated tile, hoa) + Editor World Generator đọc `WorldData_448x320_MasterMask.png` sinh **35 Chunk `64×64`** + `ChunkStreamingController` + `CompositeCollider2D` + Y-Sort (`*Above` layer của cây & cầu!) + Chí Tham chạy test 60fps & test đèn URP 2D Sáng/Trưa/Chiều/Tối!
3. **Bước 3 — Hệ Thống Chặt Cây, Cuốc Đất, Trồng Trọt & Xây Nhà Tự Do (Grid Placement + Chunk Delta State).**
4. **Bước 4 (Giai đoạn sau) — Map Biển (dùng `Wilderness` recolor cát vàng), Map Làng, Hang Mỏ (`ExternalPack_Raw/Cave/`), Boss Arena (`09_BossArena_OptionC_Tiles/`) & Co-op 8 Người (`com.unity.netcode` `GhostObject`).**
