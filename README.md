# UnityRPG_CoreSystems (URP 2D Starter & Architecture Repo)

Bộ framework nền tảng **Action-RPG 2D** viết mới hoàn toàn (**100% clean-room C# & HLSL**) dành cho **Unity 2022.3 LTS / Unity 6 (URP 2D)**, kèm tài liệu phân tích kiến trúc và bản bàn giao tiến độ để bạn dễ dàng phát triển, mở rộng và tiếp nối công việc qua nhiều phiên làm việc / AI agent khác nhau.

> **Lưu ý quan trọng:** Repo này được thiết kế để đặt ở chế độ **Private**. Các gói ảnh PNG trích xuất tham khảo dung lượng lớn vẫn được giữ cục bộ trên máy cá nhân (đường dẫn đầy đủ được ghi trong [`HANDOFF_SUMMARY.md`](./HANDOFF_SUMMARY.md)).

---

## Cấu trúc thư mục

```text
UnityRPG_CoreSystems/
├── README.md                              # Tổng quan repo & cách sử dụng nhanh
├── HANDOFF_SUMMARY.md                     # Bản tổng kết tiến độ toàn diện cho chat/AI mới
├── docs/
│   ├── UNITY_RPG_BLUEPRINT.md             # Kiến trúc chi tiết 4 module & lộ trình mở rộng
│   └── reference_catalogs/                # Tài liệu phân tích hệ thống & danh mục SO/Class tham khảo (TXT/MD)
└── Assets/
    └── RPGCore/                           # Kéo thẳng thư mục này vào Assets/ của project Unity URP 2D
        ├── README_HUONG_DAN.md            # Hướng dẫn import & test chi tiết trong Unity
        ├── SampleData/
        │   └── Sample_Spells_Balance.csv  # File CSV mẫu 21 cột (dữ liệu gốc sạch) để test CSV Importer
        ├── Shaders/                       # Shader URP 2D đổi màu 8 kênh (_cm) + Normal Map (_n) & bản UI
        ├── Runtime/
        │   ├── Core/                      # Enums cốt lõi + RFC-4180 CSV Parser
        │   ├── Stats/                     # 8 chỉ số nền + bộ cộng dồn StatModifier (phẳng & %)
        │   ├── CharacterCreation/         # Race × Class → Archetype, Persona, Color Mask 8 kênh
        │   ├── Skills/                    # Spell, StackEffect, DamageFormulas, SkillTree (khóa nhánh đối lập + Respec)
        │   ├── Equipment/                 # Rune 6 phẩm chất, Sao/Cấp, Set Bonus 3/6 món, phân rã Essence
        │   ├── Combat/                    # Combat 2D 8 hướng, Combo 3 hit, Input Buffer, Perfect Parry, Weapon Swap, Token AI
        │   └── Demo/                      # Sandbox PlayMode tương tác ngay không cần gán asset ngoài
        └── Editor/
            └── RPGCoreSampleGenerator.cs  # Menu Tools/RPG Core: tạo dữ liệu mẫu, import CSV, tạo Demo Scene
```

---

## Cách dùng nhanh trong Unity (3 bước)

1. Mở project **Unity 2022.3 LTS** hoặc **Unity 6** đang dùng **URP 2D** (Universal Render Pipeline 2D).
2. Kéo toàn bộ thư mục `Assets/RPGCore` vào trong thư mục `Assets/` của project Unity.
3. Trên thanh menu Unity chọn:
   - `Tools > RPG Core > 1. Generate Sample ScriptableObjects` *(tạo dữ liệu mẫu Race/Class/Skill/SkillTree/RuneSet)*
   - `Tools > RPG Core > 3. Create Playable Demo Scene` *(tạo sẵn scene demo có camera + nhân vật + quái thử nghiệm)*
   - Bấm **Play** để test ngay 4 tab tính năng trực quan!

*(Xem hướng dẫn chi tiết từng module tại [`Assets/RPGCore/README_HUONG_DAN.md`](./Assets/RPGCore/README_HUONG_DAN.md).)*

---

## Tiếp nối công việc khi mở phiên AI mới

Nếu sau này bạn mở cuộc trò chuyện mới (hoặc chuyển sang AI khác), chỉ cần bảo AI đọc file **[`HANDOFF_SUMMARY.md`](./HANDOFF_SUMMARY.md)** và **[`docs/UNITY_RPG_BLUEPRINT.md`](./docs/UNITY_RPG_BLUEPRINT.md)** đầu tiên — toàn bộ ngữ cảnh, đường dẫn máy cục bộ, kiến trúc đã chốt và danh sách việc tiếp theo đều nằm gọn trong đó.
