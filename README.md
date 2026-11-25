# RenderMap — Asset Staging, World Blueprint & Handoff Repo (Unity 6.6 • 32×32 PPU 32)

> **Dành cho phiên làm việc tiếp theo:** Đọc trước [PROJECT_STATE_HANDOFF.md](./PROJECT_STATE_HANDOFF.md) và [Documentation/PROJECT_FOUNDATION_BIBLE.md](./Documentation/PROJECT_FOUNDATION_BIBLE.md).

## Tổng quan trạng thái đã chốt (`2026-11-26`)
- **Bản đồ Overworld đã chốt:** **`448 × 320` ô** (`7 × 5 = 35` Chunk `64×64`, bỏ biển sang Map Biển riêng, có Hồ & Đảo Cây Thế Giới 2 tầng, Hẻm Thác 3 Bậc, `90.8%` đất chơi & xây tự do).
  - Preview: `ArtSource/CleanSlate_V2/WorldMap_448x320/PREVIEW_25_WorldMap_448x320_NoOcean_WorldTree.png`
  - Master Data Mask (`1px = 1 ô`): `ArtSource/CleanSlate_V2/WorldMap_448x320/WorldData_448x320_MasterMask.png`
- **Bộ Texture chính thức đã đổi màu chuẩn `01A` (`Option B`) + bonus `Option C`:** **320 file `32×32 px`** (Indexed Exact-Hex 1-đổi-1, 0% blur/halo, alpha cứng `0/255`, kèm vách cao chuẩn `~72px` / núi cao `~102px` & cầu thang đá modular 5/7 bậc).
  - Thư mục chính thức: `ArtSource/CleanSlate_V2/Pack_Overworld_01A_32px/`
  - Ảnh kiểm duyệt: `PREVIEW_26`, `PREVIEW_28` (test chiều cao vách `2x` cùng Chí Tham), `PREVIEW_29` (full atlas 320 file).
- **Trọn bộ gói texture gốc (813 file — giữ nguyên để dùng thêm `Cave/` & `Interiors/` sau này):** `ArtSource/ExternalPack_Raw/`
- **Trạng thái Unity `Assets/`:** Chưa nhập vào Unity (chỉ có sprite Chí Tham `32×64` tham chiếu).

## Cấu trúc thư mục chính
- `PROJECT_STATE_HANDOFF.md` — Tài liệu bàn giao trạng thái mới nhất (đọc đầu tiên!)
- `Documentation/` — Tài liệu nền móng `PROJECT_FOUNDATION_BIBLE.md`, bảng màu `.gpl` (`Option B` & `Option C`), ảnh mốc `01A / 02 / 03`
- `ArtSource/CleanSlate_V2/Pack_Overworld_01A_32px/` — **320 texture đã đổi màu chuẩn `01A` + `Option C`**
- `ArtSource/CleanSlate_V2/WorldMap_448x320/` — **Bản đồ `448 × 320` đã chốt (`PREVIEW_25` + `MasterMask`)**
- `ArtSource/ExternalPack_Raw/` — **Toàn bộ 3 gói texture gốc (813 files)**
- `ArtSource/CleanSlate_V2/Pack_Spec02_360_01A/` — Bộ đá dự phòng 29 mảnh `Spec02`
- `Tools/` — Toàn bộ script C# (.NET) sinh map, kiểm duyệt & batch recolor `01A`
- `Assets/_Project/Art/Characters/chitham_8dir_walk_32x64_PPU32.png` — Sprite nhân vật chuẩn `32×64` (`PPU 32`)
