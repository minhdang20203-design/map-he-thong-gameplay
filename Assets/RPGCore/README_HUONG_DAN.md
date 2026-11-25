# Hướng Dẫn Tích Hợp & Test `RPGCore` Trong Unity URP 2D

Bộ thư mục `Assets/RPGCore/` là framework sạch (100% viết mới, **không phụ thuộc** TextMeshPro hay New Input System), tương thích cả **Unity 2022.3 LTS** và **Unity 6 (URP 2D)**.

---

## 1. Cài đặt nhanh trong 1 phút

1. Tạo hoặc mở project Unity có template **2D (URP)**.
2. Copy thư mục `Assets/RPGCore` vào trong thư mục `Assets/` của project Unity.
3. Chờ Unity biên dịch xong (0 lỗi, 0 cảnh báo).
4. Trên thanh menu Unity:
   - Chọn **`Tools > RPG Core > 1. Generate Sample ScriptableObjects`** (sinh sẵn dữ liệu mẫu Race/Class/Archetype/Spell/SkillTree/RuneSet).
   - Chọn **`Tools > RPG Core > 3. Create Playable Demo Scene`** (tạo sẵn `RPGCore_DemoScene.unity`).
5. Bấm **Play** để trải nghiệm ngay cả 4 module!

---

## 2. Cách test từng module trong Demo Scene

- **Tab 1 — Tạo NV & Color Mask 8 kênh:**
  - Chọn Race, Class → tự động tính `Archetype` và cộng điểm vào 8 thuộc tính gốc.
  - Chọn từng kênh trong 8 kênh màu (`Red, Green, Blue, Cyan, Magenta, Yellow, Black, White`) rồi bấm bảng màu → nhân vật 2D trong Scene đổi màu thời gian thực ngay lập tức nhờ `URP2D_ColorMask8Channel_Lit.shader` + `MaterialPropertyBlock`!
- **Tab 2 — Combat 2D & Perfect Parry:**
  - Di chuyển 8 hướng bằng **W / A / S / D**.
  - Bấm **J** liên tục để ra **Combo 3 đòn** (`Attack1` Strike → `Attack2` Thrust → `Attack3` Blunt + tích Choáng mạnh).
  - Bấm nút **"Quái tung đòn báo hiệu"** trên giao diện (quái nhấp nháy vàng trong `0.65s`), ngay trước khi đòn chạm thì bấm **K** để kích hoạt **PERFECT PARRY** (không mất máu, hoàn Stamina, phản tích Choáng ngược lên quái và mở khóa đòn **Counter-Attack** chí mạng cao!).
  - Bấm **Q** để **Đổi Vũ Khí** (Cận chiến ↔ Tầm xa) và nhận stack buff `VersatileWarrior`.
- **Tab 3 — Kỹ Năng & Cây Kỹ Năng:**
  - Bấm các chiêu `Crimson Flurry` (gây Bleeding), `Cinder Burst` (tiêu thụ Bleeding để nhân sát thương + gây Burning), `Frost Shackle` (2 Charge + tích Choáng + Chill)...
  - Thử cộng vào `Path of Ash` → `Path of Frost` sẽ tự động chuyển sang trạng thái `ExclusiveLocked` (cơ chế `MutuallyExclusiveWith`).
  - Thử hoàn điểm (`-1`) node gốc khi nhánh con đã cộng → hệ thống tự chặn để tránh đứt nhánh mồ côi!
  - Thử gõ từ khóa vào ô tìm kiếm (`Tìm node:`) hoặc bấm **Respec** (bằng Gold / miễn phí).
- **Tab 4 — Chỉ Số & Bộ Rune:**
  - Mặc thử 3 món thuộc bộ `Pyreweaver` → kích hoạt ngay mốc **3-Piece: Ember Surge** (`+20% Fire Damage & +10% Crit Chance`).
  - Mặc đủ 6 món `Pyreweaver` → kích hoạt thêm mốc **6-Piece: Solar Nova**.
  - Bấm **Up** để nâng cấp Rune bằng Essence, hoặc **Phân rã** để đổi Rune thừa lấy Essence.

---

## 3. Cách gắn Artwork của game bạn vào Shader Color Mask 8 kênh

1. Chuẩn bị 3 texture cho spritesheet nhân vật của bạn:
   - `Hero_Attack.png` (Diffuse vẽ tông xám trung tính có đổ bóng sáng tối để giữ độ nổi khối khi đổi màu).
   - `Hero_Attack_cm.png` (Ảnh mặt nạ tô bằng 8 màu thuần: Đỏ, Lục, Lam, Xanh ngọc, Hồng tím, Vàng, Đen, Trắng; vùng không đổi màu để trong suốt Alpha = 0).
   - `Hero_Attack_n.png` (Normal Map 2D — tùy chọn nếu dùng đèn URP 2D).
2. Mở **Sprite Editor** của `Hero_Attack.png` → chọn mục **Secondary Textures** ở góc trên bên trái:
   - Thêm dòng 1: Name = **`_ColorMaskTex`**, Texture = `Hero_Attack_cm`
   - Thêm dòng 2: Name = **`_NormalMap`**, Texture = `Hero_Attack_n` *(tùy chọn)*
   - Bấm **Apply**.
3. Tạo 1 Material dùng shader **`RPGCore/URP2D ColorMask 8-Channel Lit`** và gán cho `SpriteRenderer` của nhân vật.
4. Gắn component **`CharacterAppearance2D`** vào nhân vật là có thể đổi màu từng nhân vật độc lập mà vẫn dùng chung 1 Material duy nhất!

---

## 4. Nhập bảng cân bằng kỹ năng từ CSV (21 cột)

- Chọn **`Tools > RPG Core > 2. Import MasterSpellSettings CSV...`**
- Trỏ đến file `Assets/RPGCore/SampleData/Sample_Spells_Balance.csv` (hoặc file bảng tính cân bằng 21 cột riêng của bạn).
- Công cụ sẽ tự động sinh/cập nhật toàn bộ `SpellDefinitionSO` trong `Assets/RPGCore/ImportedSpells/`.
