# Map & Hệ Thống Gameplay — Unified Project Repo (Unity URP 2D • 32×32 PPU 32)

Kho lưu trữ hợp nhất 2 mục độc lập, tách thư mục rõ ràng để phát triển game **Action-RPG 2D** trên **Unity 2022.3 LTS / Unity 6 (URP 2D)**:

| Mục | Thư mục riêng | File Handoff đọc đầu tiên | Trạng thái |
|---|---|---|---|
| **1. Hệ thống Chiến đấu & Gameplay (`RPGCore`)** | `Assets/RPGCore/` + `docs/` | **[`HANDOFF_SUMMARY.md`](./HANDOFF_SUMMARY.md)** | Giữ nguyên 100% (4 module C# & HLSL sạch) |
| **2. Bản đồ Thế giới & Bộ Texture `32×32` (`RenderMap`)** | **[`RenderMap/`](./RenderMap/)** *(mục mới riêng biệt)* | **[`RenderMap/Overworld64x44_ForgeGranite_V4/HANDOFF_QUY_CHUAN_MAP_UNITY_V4.md`](./RenderMap/Overworld64x44_ForgeGranite_V4/HANDOFF_QUY_CHUAN_MAP_UNITY_V4.md)** *(MỚI NHẤT `2026-12-05` — ĐỌC ĐẦU TIÊN!)* · [`RenderMap/LAYER1_OVERWORLD_HANDOFF_AND_KNOWN_ISSUES.md`](./RenderMap/LAYER1_OVERWORLD_HANDOFF_AND_KNOWN_ISSUES.md) | ✅ Hoàn thiện **`Overworld64x44` Forge Granite V4** trong Unity 6 (`0 px` rò cỏ–nước, bo góc mềm vịnh–mũi chuẩn Ảnh 4) + bộ **`Foothill_Grass_Bake_Tools`** + bản vẽ **`192×128` Co-op 4 người** đã duyệt |

> **Lưu ý quan trọng:** Repo này được thiết kế để đặt ở chế độ **Private**. Toàn bộ phần Map & Texture nằm gọn trong thư mục riêng **`RenderMap/`**, tách biệt hoàn toàn với **`Assets/RPGCore/`** và **`docs/`** của hệ thống chiến đấu/gameplay.

---

## Cấu trúc thư mục tổng thể

```text
map-he-thong-gameplay/
├── README.md                                          # Tổng quan 2 mục độc lập trong repo
├── HANDOFF_SUMMARY.md                                 # [GAMEPLAY] Bản bàn giao tiến độ hệ thống chiến đấu & RPGCore
├── docs/                                              # [GAMEPLAY] Kiến trúc 4 module & danh mục SO/Class tham khảo
│   ├── UNITY_RPG_BLUEPRINT.md
│   └── reference_catalogs/
├── Assets/
│   └── RPGCore/                                       # [GAMEPLAY] Kéo thẳng thư mục này vào Assets/ của project Unity URP 2D
│       ├── README_HUONG_DAN.md                        # Hướng dẫn import & test chi tiết trong Unity
│       ├── SampleData/
│       │   └── Sample_Spells_Balance.csv              # File CSV mẫu 21 cột (dữ liệu gốc sạch) để test CSV Importer
│       ├── Shaders/                                   # Shader URP 2D đổi màu 8 kênh (_cm) + Normal Map (_n) & bản UI
│       ├── Runtime/
│       │   ├── Core/                                  # Enums cốt lõi + RFC-4180 CSV Parser
│       │   ├── Stats/                                 # 8 chỉ số nền + bộ cộng dồn StatModifier (phẳng & %)
│       │   ├── CharacterCreation/                     # Race × Class → Archetype, Persona, Color Mask 8 kênh
│       │   ├── Skills/                                # Spell, StackEffect, DamageFormulas, SkillTree (khóa nhánh đối lập + Respec)
│       │   ├── Equipment/                             # Rune 6 phẩm chất, Sao/Cấp, Set Bonus 3/6 món, phân rã Essence
│       │   ├── Combat/                                # Combat 2D 8 hướng, Combo 3 hit, Input Buffer, Perfect Parry, Weapon Swap, Token AI
│       │   └── Demo/                                  # Sandbox PlayMode tương tác ngay không cần gán asset ngoài
│       └── Editor/
│           └── RPGCoreSampleGenerator.cs              # Menu Tools/RPG Core: tạo dữ liệu mẫu, import CSV, tạo Demo Scene
└── RenderMap/                                         # [MAP & TEXTURE] MỤC RIÊNG BIỆT CHO BẢN ĐỒ & GÓI TEXTURE 32x32
    ├── PROJECT_STATE_HANDOFF.md                       # Bản bàn giao trạng thái Map & Texture (ĐỌC ĐẦU TIÊN cho phần Map!)
    ├── Documentation/                                 # PROJECT_FOUNDATION_BIBLE.md, bảng màu .gpl (Option B & C), ảnh mốc 01A/02/03
    ├── ArtSource/
    │   ├── CleanSlate_V2/
    │   │   ├── WorldMap_448x320/                      # Bản đồ 448×320 đã chốt (PREVIEW_25 + WorldData_448x320_MasterMask.png)
    │   │   ├── Pack_Overworld_01A_32px/               # 320 texture đã đổi màu chuẩn 01A (Option B) + Option C (Boss) + PREVIEW 26..29
    │   │   └── Pack_Spec02_360_01A/                   # Bộ đá dự phòng 29 mảnh Spec02
    │   └── ExternalPack_Raw/                          # Toàn bộ 3 gói texture gốc (813 files — giữ nguyên để dùng Cave/ & Interiors/ sau)
    ├── Assets/_Project/Art/Characters/                # Sprite Chí Tham 8 hướng 32×64 (PPU 32) dùng kiểm chuẩn tỷ lệ map/vách
    └── Tools/                                         # Script C# (.NET) sinh map, kiểm duyệt pack & batch recolor 01A
```

---

## 1. Phần Bản đồ & Texture (`RenderMap/` — Cập nhật mới nhất `2026-11-30`)

- **Tài liệu bàn giao mới nhất (ĐỌC ĐẦU TIÊN):** [`RenderMap/LAYER1_OVERWORLD_HANDOFF_AND_KNOWN_ISSUES.md`](./RenderMap/LAYER1_OVERWORLD_HANDOFF_AND_KNOWN_ISSUES.md) *(gồm đầy đủ bảng màu đã chốt, kiến trúc Unity 6 URP 2D, ảnh chụp 1:1 thật từ Camera Unity và chẩn đoán chi tiết **2 lỗi playtest cần fix**: Chunk Streaming load trễ & góc vách đá bờ nước bị cắt thẳng)*.
- **Quy tắc phủ cỏ mép đá bắt buộc (Layer-1 & mọi vách đá Layer-2+ sau này):** [`RenderMap/ArtSource/Approved_V1_SunlitEarth_WB_Water/CLIFF_AND_SHORE_GRASS_RULE.md`](./RenderMap/ArtSource/Approved_V1_SunlitEarth_WB_Water/CLIFF_AND_SHORE_GRASS_RULE.md).
- **Bộ Pack đã duyệt (`V1` Earth `#C28E44` + Nước `W-B` Ngọc Lam + Pack Cỏ Gốc + Valley Grass-Lip):** `RenderMap/ArtSource/Approved_V1_SunlitEarth_WB_Water/` + Script/Shader/Data Unity 6 trong `RenderMap/Assets/_Project/` (`Overworld448Layer1SceneBuilder.cs`, `SH_Layer1EarthV1_URP.shader`, `SH_Layer1WaterWB_URP.shader`, `Layer1_448x320_UnityBundle.bytes`).
- **Kho tư liệu gốc & lịch sử trước đó:** `RenderMap/ForgeOfTheFae_Complete_Handoff/`, `RenderMap/ArtSource/CleanSlate_V2/`, `RenderMap/ArtSource/ExternalPack_Raw/`.

---

## 2. Phần Hệ thống Chiến đấu & Gameplay (`Assets/RPGCore/`)

Bộ framework nền tảng **Action-RPG 2D** viết mới hoàn toàn (**100% clean-room C# & HLSL**) dành cho **Unity 2022.3 LTS / Unity 6 (URP 2D)**.

### Cách dùng nhanh trong Unity (3 bước)

1. Mở project **Unity 2022.3 LTS** hoặc **Unity 6** đang dùng **URP 2D** (Universal Render Pipeline 2D).
2. Kéo toàn bộ thư mục `Assets/RPGCore` vào trong thư mục `Assets/` của project Unity.
3. Trên thanh menu Unity chọn:
   - `Tools > RPG Core > 1. Generate Sample ScriptableObjects` *(tạo dữ liệu mẫu Race/Class/Skill/SkillTree/RuneSet)*
   - `Tools > RPG Core > 3. Create Playable Demo Scene` *(tạo sẵn scene demo có camera + nhân vật + quái thử nghiệm)*
   - Bấm **Play** để test ngay 4 tab tính năng trực quan!

*(Xem hướng dẫn chi tiết từng module tại [`Assets/RPGCore/README_HUONG_DAN.md`](./Assets/RPGCore/README_HUONG_DAN.md).)*

---

## 3. Tiếp nối công việc khi mở phiên AI mới

- **Nếu làm tiếp phần Bản đồ / Texture / Unity Tilemap:** bảo AI đọc **[`RenderMap/LAYER1_OVERWORLD_HANDOFF_AND_KNOWN_ISSUES.md`](./RenderMap/LAYER1_OVERWORLD_HANDOFF_AND_KNOWN_ISSUES.md)**, **[`RenderMap/ArtSource/Approved_V1_SunlitEarth_WB_Water/CLIFF_AND_SHORE_GRASS_RULE.md`](./RenderMap/ArtSource/Approved_V1_SunlitEarth_WB_Water/CLIFF_AND_SHORE_GRASS_RULE.md)** và **[`RenderMap/PROJECT_STATE_HANDOFF.md`](./RenderMap/PROJECT_STATE_HANDOFF.md)** đầu tiên.
- **Nếu làm tiếp phần Hệ thống Chiến đấu / Gameplay (`RPGCore`):** bảo AI đọc **[`HANDOFF_SUMMARY.md`](./HANDOFF_SUMMARY.md)** và **[`docs/UNITY_RPG_BLUEPRINT.md`](./docs/UNITY_RPG_BLUEPRINT.md)** đầu tiên.
