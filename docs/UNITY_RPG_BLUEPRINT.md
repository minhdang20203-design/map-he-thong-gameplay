# UNITY RPG CORE SYSTEMS — Bản Thiết Kế Kiến Trúc (Blueprint)

Tài liệu này mô tả chi tiết luồng dữ liệu, mối liên kết giữa các lớp C# và quy ước Shader trong `Assets/RPGCore/` nhằm giúp lập trình viên mở rộng hệ thống mà không phá vỡ cấu trúc lõi.

---

## 1. Sơ đồ phụ thuộc giữa các Module

```text
RPGEnums / CsvParser (Core)
        │
        ▼
StatModifier ──► CharacterStats (Stats)
                    ▲       ▲       ▲
        ┌───────────┘       │       └────────────┐
        │                   │                    │
CharacterCreation     SkillTree & Status    RuneEquipmentManager
(Race/Class/Colors)   (Spells/Buffs/Tree)   (6 slots + 3/6 Set Bonus)
        │                   │                    │
        └─────────► CombatUnit2D ◄───────────────┘
                      ▲      ▲
                      │      │
       PlayerCombatController2D   EnemyCombatAI2D ◄── CombatTokenDirector
```

**Nguyên tắc thiết kế cốt lõi:**
- **`CharacterStats` là nguồn sự thật duy nhất (Single Source of Truth)** cho mọi chỉ số chiến đấu. Mọi nguồn cộng chỉ số (Thuộc tính nền, Skill Tree, Buff cộng dồn, Trang bị Rune, Set Bonus) đều gắn tag `object Source` khi thêm `StatModifier`, giúp tháo trang bị / Respec / hết buff hoàn trả chỉ số chính xác tuyệt đối không bị cộng dồn lỗi.
- **Tách dữ liệu tĩnh (`ScriptableObject`) khỏi trạng thái runtime (`MonoBehaviour` / POCO):** Mọi công thức sát thương (`DamageFormulas`), dữ liệu màu (`AppearanceColors`), dữ liệu Rune (`RuneItemData`), và phân tích CSV (`CsvParser`) đều là C# thuần không phụ thuộc Scene, dễ test tự động và dễ serialize lưu game.

---

## 2. Chi tiết kỹ thuật từng Module

### 2.1. Shader URP 2D Color Mask 8 Kênh (`Assets/RPGCore/Shaders/`)
- **Hai shader đi kèm:**
  1. `RPGCore/URP2D ColorMask 8-Channel Lit` (`URP2D_ColorMask8Channel_Lit.shader`):
     - Pass `Universal2D` dùng `LightingUtility.hlsl` + `CombinedShapeLightShared.hlsl` để nhận đầy đủ ánh sáng URP 2D (Global Light, Point Light, Freeform Light).
     - Pass `NormalsRendering` dùng `NormalsRenderingShared.hlsl` để nhận `_NormalMap` (`_n`) tạo khối ánh sáng trên pixel art.
     - Pass `UniversalForward` làm fallback an toàn khi xem trong scene không có 2D Renderer.
  2. `RPGCore/URP2D ColorMask 8-Channel Unlit UI` (`URP2D_ColorMask8Channel_UnlitUI.shader`):
     - Tương thích hoàn toàn với Unity `Canvas` / `Image` / `Mask` (tách biệt `_ColorMaskTex` cho mặt nạ màu 8 kênh và giữ `_ColorMask` kiểu `Float` cho UI Stencil Write Mask của Unity).
- **Quy ước 8 màu khóa trong ảnh mặt nạ (`_ColorMaskTex` / `_cm`):**
  1. `Red (1,0,0)` → `_ColorRed` (Khăn choàng / Điểm nhấn)
  2. `Green (0,1,0)` → `_ColorGreen` (Áo chính / Giáp ngực)
  3. `Blue (0,0,1)` → `_ColorBlue` (Quần / Giày)
  4. `Cyan (0,1,1)` → `_ColorCyan` (Màu da)
  5. `Magenta (1,0,1)` → `_ColorMagenta` (Vũ khí / Hào quang)
  6. `Yellow (1,1,0)` → `_ColorYellow` (Viền kim loại / Lông / Thắt lưng)
  7. `Black (0,0,0)` → `_ColorBlack` (Tóc / Bóng tối)
  8. `White (1,1,1)` → `_ColorWhite` (Mắt / Mảng sáng)
- **Tối ưu GPU:** `CharacterAppearance2D` dùng `MaterialPropertyBlock` để truyền 8 màu riêng cho từng nhân vật mà **dùng chung 1 Material duy nhất** (hỗ trợ SRP Batching / giảm draw call, không tạo rác bộ nhớ material instance).

### 2.2. Công thức sát thương (`DamageFormulas.cs`)
1. Xác định nhánh Vật lý (`Strike, Thrust, Blunt`) hay Phép (`Fire, Ice, Electric, Decay, Ether`):
   - `raw = BaseDamage * (1 + Power / 100) * (1 + TypedDamagePct)`
2. Cộng thưởng sát thương theo trạng thái mục tiêu (`Bleeding, Poison, Burning, Chilled, Stunned, LowHealth40, FullHealth`):
   - `raw *= (1 + ConditionalDamageBonusPct)`
3. Tính Chí mạng:
   - `critChance = BaseCritChance + ConditionalCritChance` (giới hạn `0..1`)
   - Nếu chí mạng: `raw *= CritDamageMultiplier` (mặc định `1.5x` trở lên)
4. Tính Giảm sát thương bởi Giáp/Kháng sau khi trừ Xuyên giáp/Xuyên kháng:
   - `effectiveDef = (BaseArmorOrRes + TypedArmorOrRes) * (1 - PenetrationPct) - FlatPiercing`
   - Nếu `effectiveDef >= 0`: `mitigation = effectiveDef / (effectiveDef + 100f)` (tối đa `85%`)
   - Nếu `effectiveDef < 0`: khuếch đại sát thương `multiplier = 1 + min(0.5, -effectiveDef / 100f)`
5. Tính tích lũy Choáng (`StunBuildUp`):
   - `stunAdded = BaseStun * (1 + StunPowerPct)`; khi `StunBuildUp >= MaxStunThreshold`, mục tiêu bị Choáng (`IsStunned = true`), ngắt chiêu đang niệm và reset thanh tích lũy.

### 2.3. Quy trình Parry & Perfect Parry (`PlayerCombatController2D.cs`)
- Khi bấm giữ đỡ đòn, ghi nhận mốc `_blockStartTime`.
- Khi có đòn tấn công gọi `CombatUnit2D.ApplyDamage(...)`:
  - Nếu trong cửa sổ `PerfectParryWindow` (mặc định `0.22s`):
    - Chặn 100% sát thương HP.
    - Hoàn lại lượng Stamina vừa tốn cùng frame (`RefundStamina`).
    - Gây lượng lớn `StunBuildUp` ngược lại lên kẻ tấn công (`attacker`).
    - Mở cửa sổ Phản công (`CounterWindowRemaining`) giúp đòn đánh tiếp theo được tăng sát thương & chí mạng!
  - Nếu đang đỡ thường (sau cửa sổ Perfect):
    - Giảm sát thương theo `GuardEfficiency` (mặc định `65%`), trừ Stamina tỉ lệ với sát thương chặn được.
    - Nếu Stamina tụt về `0`: kích hoạt **Guard Break** → choáng người chơi!

### 2.4. Điều phối AI bằng Token (`CombatTokenDirector.cs`)
- Mỗi phiên chiến đấu duy trì `MaxTokens` (ví dụ `4`) và hồi `TokenRegenInterval` (ví dụ `1.2s/token`).
- Mỗi `EnemyRoutine` có `TokenCost` (đòn nhẹ = 1, đòn nặng = 2, chiêu đặc biệt = 3), `Weight` (trọng số chọn ngẫu nhiên), và `Cooldown`.
- Quái phải xin token từ `CombatTokenDirector.TryAcquireTokens(...)` trước khi ra đòn, và trả lại token khi kết thúc hoặc bị Choáng — giữ nhịp chiến đấu luôn rõ ràng và công bằng khi có nhiều quái cùng lúc.

### 2.5. Cây kỹ năng & Hoàn điểm an toàn (`SkillTreeController.cs`)
- Hỗ trợ đủ 4 luật nâng cao:
  1. `Prerequisites`: Yêu cầu toàn bộ node tiền đề đã có ít nhất 1 điểm.
  2. `AdditionalBranchPointsRequired`: Yêu cầu tổng điểm đã đầu tư trong cây đạt ngưỡng tối thiểu.
  3. `MutuallyExclusiveWith`: Nếu bất kỳ node đối lập nào đã có điểm > 0, node hiện tại bị khóa (và ngược lại).
  4. **Kiểm tra đồ thị khi hoàn điểm (`CanRefund`):** Trước khi giảm một node từ `1 → 0`, kiểm tra xem có node nào đang có điểm phụ thuộc vào nó làm tiền đề, hoặc tổng điểm còn lại có vi phạm `AdditionalBranchPointsRequired` của node khác không — ngăn triệt để lỗi "node mồ côi".

### 2.6. Bộ công cụ Editor (`RPGCoreSampleGenerator.cs`)
- **`Tools > RPG Core > 1. Generate Sample ScriptableObjects`**: Sinh sẵn dữ liệu gốc gồm 3 Chủng tộc, 3 Class, 3 Archetype, 6 Hiệu ứng cộng dồn, 6 Chiêu thức, 6 Node Cây kỹ năng (có cặp nhánh đối lập), và 2 Bộ Rune (mốc 3 & 6 món).
- **`Tools > RPG Core > 2. Import MasterSpellSettings CSV...`**: Đọc chuẩn 21 cột CSV (RFC-4180 có dấu ngoặc kép, dấu phẩy và xuống dòng bên trong ô) để tự động tạo/cập nhật hàng loạt `SpellDefinitionSO`.
- **`Tools > RPG Core > 3. Create Playable Demo Scene`**: Dựng sẵn scene thử nghiệm chạy ngay bằng nút **Play**.
