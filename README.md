# Map & Hệ Thống Gameplay — Unified Project Repo (Unity URP 2D • 32×32 PPU 32)

Kho lưu trữ hợp nhất 2 trụ cột phát triển game **Action-RPG 2D** trên **Unity 2022.3 LTS / Unity 6 (URP 2D)**:
1. **Bản đồ Thế giới & Bộ Texture `32×32` (`RenderMap` — Art Staging):** Đọc trước **[`PROJECT_STATE_HANDOFF.md`](./PROJECT_STATE_HANDOFF.md)** và **[`Documentation/PROJECT_FOUNDATION_BIBLE.md`](./Documentation/PROJECT_FOUNDATION_BIBLE.md)**.
2. **Hệ thống Gameplay Cốt lõi (`UnityRPG_CoreSystems` — `Assets/RPGCore/`):** Đọc trước **[`HANDOFF_SUMMARY.md`](./HANDOFF_SUMMARY.md)** và **[`docs/UNITY_RPG_BLUEPRINT.md`](./docs/UNITY_RPG_BLUEPRINT.md)**.

> **Lưu ý quan trọng:** Repo này được thiết kế để đặt ở chế độ **Private**. Phần Art/Map hiện đang ở giai đoạn staging trong `ArtSource/` (chưa đổ Tilemap vào Unity `Assets/`).

---

## 1. Bản đồ Thế giới & Bộ Texture Staging (`RenderMap` — Chốt `2026-11-26`)

- **Bản đồ Overworld đã chốt:** **`448 × 320` ô** (`7 × 5 = 35` Chunk `64×64`, tách biển sang Map Biển riêng qua cửa Nam, có **Hồ & Đảo Cây Thế Giới 2 tầng**, Hẻm Thác 3 Bậc Tây Bắc, **`90.8%`** đất chơi & xây tự do).
  - Preview chính thức: `ArtSource/CleanSlate_V2/WorldMap_448x320/PREVIEW_25_WorldMap_448x320_NoOcean_WorldTree.png`
  - Master Data Mask (`1px = 1 ô`): `ArtSource/CleanSlate_V2/WorldMap_448x320/WorldData_448x320_MasterMask.png`
- **Bộ Texture chính thức đã đổi màu chuẩn `01A` (`Option B`) + bonus `Option C` (Boss):** **320 file `32×32 px`** (Indexed Exact-Hex 1-đổi-1, 0% blur/halo, alpha cứng `0/255`, kèm vách cao chuẩn `~72px` / núi cao `~102px` & cầu thang đá modular 5/7 bậc).
  - Thư mục chính thức: `ArtSource/CleanSlate_V2/Pack_Overworld_01A_32px/`
  - Ảnh kiểm duyệt: `PREVIEW_26` (trước/sau recolor), `PREVIEW_28` (test chiều cao vách `2x` cùng nhân vật Chí Tham `32×64`), `PREVIEW_29` (full atlas 320 file).
- **Trọn bộ 3 gói texture gốc (`813` files — giữ nguyên để dùng thêm `Cave/` & `Interiors/` sau này):** `ArtSource/ExternalPack_Raw/`
- **Sprite nhân vật tham chiếu tỷ lệ:** `Assets/_Project/Art/Characters/chitham_8dir_walk_32x64_PPU32.png`
- **Công cụ sinh map & batch recolor (.NET C#):** `Tools/`

---

## 2. Hệ thống Gameplay Cốt lõi (`UnityRPG_CoreSystems` — `Assets/RPGCore/`)

Bộ framework nền tảng **Action-RPG 2D** viết mới hoàn toàn (**100% clean-room C# & HLSL**) dành cho **Unity 2022.3 LTS / Unity 6 (URP 2D)**, kèm tài liệu phân tích kiến trúc và bản bàn giao tiến độ để bạn dễ dàng phát triển, mở rộng và tiếp nối công việc qua nhiều phiên làm việc / AI agent khác nhau.

### Cấu trúc thư mục tổng thể

```text
map-he-thong-gameplay/
├── README.md                                          # Tổng quan repo hợp nhất
├── PROJECT_STATE_HANDOFF.md                           # Bản bàn giao trạng thái Map & Texture (ĐỌC ĐẦU TIÊN cho phần Map/Art)
├── HANDOFF_SUMMARY.md                                 # Bản bàn giao tiến độ Gameplay RPGCore (ĐỌC ĐẦU TIÊN cho phần Code/Systems)
├── Documentation/                                     # Tài liệu nền móng Map/Art (PROJECT_FOUNDATION_BIBLE.md, .gpl palettes, mốc 01A/02/03)
├── ArtSource/
│   ├── CleanSlate_V2/
│   │   ├── WorldMap_448x320/                          # Bản đồ 448×320 đã chốt (PREVIEW_25 + WorldData_448x320_MasterMask.png)
│   │   ├── Pack_Overworld_01A_32px/                   # 320 texture đã đổi màu chuẩn 01A (Option B) + Option C (Boss) + PREVIEW 26..29
│   │   └── Pack_Spec02_360_01A/                       # Bộ đá dự phòng 29 mảnh Spec02
│   └── ExternalPack_Raw/                              # Toàn bộ 3 gói texture gốc (813 files)
├── Tools/                                             # Script C# (.NET) sinh map, kiểm duyệt pack & batch recolor 01A
├── docs/
│   ├── UNITY_RPG_BLUEPRINT.md                         # Kiến trúc chi tiết 4 module RPGCore & lộ trình mở rộng
│   └── reference_catalogs/                            # Tài liệu phân tích hệ thống & danh mục SO/Class tham khảo (TXT/MD)
└── Assets/
    ├── _Project/Art/Characters/                       # Sprite Chí Tham 8 hướng 32×64 (PPU 32) dùng kiểm chuẩn tỷ lệ
    └── RPGCore/                                       # Kéo thẳng thư mục này vào Assets/ của project Unity URP 2D
        ├── README_HUONG_DAN.md                        # Hướng dẫn import & test chi tiết trong Unity
        ├── SampleData/
        │   └── Sample_Spells_Balance.csv              # File CSV mẫu 21 cột (dữ liệu gốc sạch) để test CSV Importer
        ├── Shaders/                                   # Shader URP 2D đổi màu 8 kênh (_cm) + Normal Map (_n) & bản UI
        ├── Runtime/
        │   ├── Core/                                  # Enums cốt lõi + RFC-4180 CSV Parser
        │   ├── Stats/                                 # 8 chỉ số nền + bộ cộng dồn StatModifier (phẳng & %)
        │   ├── CharacterCreation/                     # Race × Class → Archetype, Persona, Color Mask 8 kênh
        │   ├── Skills/                                # Spell, StackEffect, DamageFormulas, SkillTree (khóa nhánh đối lập + Respec)
        │   ├── Equipment/                             # Rune 6 phẩm chất, Sao/Cấp, Set Bonus 3/6 món, phân rã Essence
        │   ├── Combat/                                # Combat 2D 8 hướng, Combo 3 hit, Input Buffer, Perfect Parry, Weapon Swap, Token AI
        │   └── Demo/                                  # Sandbox PlayMode tương tác ngay không cần gán asset ngoài
        └── Editor/
            └── RPGCoreSampleGenerator.cs              # Menu Tools/RPG Core: tạo dữ liệu mẫu, import CSV, tạo Demo Scene
```

### Cách dùng nhanh RPGCore trong Unity (3 bước)

1. Mở project **Unity 2022.3 LTS** hoặc **Unity 6** đang dùng **URP 2D** (Universal Render Pipeline 2D).
2. Kéo toàn bộ thư mục `Assets/RPGCore` vào trong thư mục `Assets/` của project Unity.
3. Trên thanh menu Unity chọn:
   - `Tools > RPG Core > 1. Generate Sample ScriptableObjects` *(tạo dữ liệu mẫu Race/Class/Skill/SkillTree/RuneSet)*
   - `Tools > RPG Core > 3. Create Playable Demo Scene` *(tạo sẵn scene demo có camera + nhân vật + quái thử nghiệm)*
   - Bấm **Play** để test ngay 4 tab tính năng trực quan!

*(Xem hướng dẫn chi tiết từng module tại [`Assets/RPGCore/README_HUONG_DAN.md`](./Assets/RPGCore/README_HUONG_DAN.md).)*

---

## 3. Tiếp nối công việc khi mở phiên AI mới

- **Nếu làm tiếp phần Bản đồ / Texture / Import Tilemap Unity:** bảo AI đọc **[`PROJECT_STATE_HANDOFF.md`](./PROJECT_STATE_HANDOFF.md)** và **[`Documentation/PROJECT_FOUNDATION_BIBLE.md`](./Documentation/PROJECT_FOUNDATION_BIBLE.md)** trước.
- **Nếu làm tiếp phần Gameplay / Combat / Skill / Rune / Character Creation:** bảo AI đọc **[`HANDOFF_SUMMARY.md`](./HANDOFF_SUMMARY.md)** và **[`docs/UNITY_RPG_BLUEPRINT.md`](./docs/UNITY_RPG_BLUEPRINT.md)** trước.
