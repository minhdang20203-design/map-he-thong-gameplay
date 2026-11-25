# Dimraeth (v0.107.7839) — Tài Liệu Phân Tích Kiến Trúc & Hệ Thống Game

> Tài liệu này được tổng hợp trực tiếp từ cấu trúc dữ liệu gốc của **Dimraeth** (Unity `6000.0.61f1`, URP 2D + IL2CPP metadata `global-metadata.dat`, 5.196 ScriptableObject và các bảng CSV cân bằng gốc) nhằm phục vụ nghiên cứu thiết kế & kiến trúc lập trình cho dự án game của bạn.

---

## 1. Hệ Thống Tạo Nhân Vật (Character Creation & 8-Channel Color Mask)

### 1.1. Ma trận Chủng tộc × Class → 54 Archetype
- **9 Chủng tộc (`RaceDefinition`):** `Centaur`, `Dwarf`, `Elf`, `Fairy`, `Golem`, `Griffon`, `Human`, `Minotaur`, `Troll`
- **6 Class (`ClassDefinition`):** `Brawler`, `Builder`, `Bulwark`, `Magician`, `Shadow`, `Shaman`
- **54 Archetype (`ArchetypeType` / `ArchetypeEntry`):** Mỗi tổ hợp `Race × Class` sinh ra một Archetype riêng có tên, mô tả, bộ chỉ số khởi điểm (`AttributeMap` — biểu đồ 8 cạnh `97×97`) và nội tại khởi đầu (`StartingPassive`), ví dụ:
  - *Human:* `ElementalRanger`, `SpiritGuardian`, `DefenderOfTheRealm`, `Wildstrider`, `GloomStalker`, `MasterArchitect`
  - *Elf:* `EchoWeaver`, `ForestWhisperer`, `SylvanProtector`, `PhaseDuellist`, `NightsWhisper`, `NaturesArtisan`
  - *Minotaur:* `Earthshaker`, `BeastlandMystic`, `LabyrinthGuardian`, `HornedVanguard`, `XwinDreadhorn`, `MonumentalMason`
  - *Golem:* `ElementalBinder`, `StoneSpiritist`, `GraniteSentinel`, `ColossalBrawler`, `PebbleSneak`, `EternalSculptor`
  - *Dwarf:* `RuneforgeMage`, `AncestralMystic`, `IronholdWarden`, `HammerfallBerserker`, `DeepveinStalker`, `Forgewright`
  - *(cùng các bộ tương ứng cho Centaur, Troll, Fairy, Griffon)*
- **4 Tính cách (`Persona`):** `Heroic`, `Stoic`, `Joker`, `Scholar` — gắn liền với hệ thống đối thoại thích ứng (`IsAdaptive`), tự đổi văn phong câu trả lời của người chơi theo tính cách đã chọn lúc tạo nhân vật.

### 1.2. Cơ chế Đổi màu Nhân vật 2D bằng Color Mask 8 kênh (`_cm`)
Đây là kỹ thuật tối ưu tài nguyên 2D cực hay của Dimraeth:
- Lớp **`AppearanceColors`** lưu 8 kênh màu: `Red, Green, Blue, Cyan, Magenta, Yellow, Black, White` (kèm phương thức `ToCompactString` / `NetworkSerialize` để đồng bộ co-op).
- Mỗi spritesheet hoạt ảnh của nhân vật có một ảnh mặt nạ đi kèm hậu tố **`_cm`** (Color Mask) được gắn qua `Sprite Secondary Textures` của Unity 2D.
- Lớp **`CharacterAppearance`** dùng `MaterialPropertyBlock` (`_block`) truyền 8 màu mà người chơi chọn từ `CharacterCustomizationPanel` xuống shader (`CharacterMaterialOutdoor`, `CharacterMaterialIndoor`, `CharacterMaterialUI`).
- **Lợi ích thiết kế:** Artist chỉ cần vẽ **1 bộ spritesheet duy nhất** cho mỗi giới tính/chủng tộc, sau đó tô màu đại diện 8 kênh vào ảnh `_cm` (da, tóc, mắt, áo chính, áo phụ, quần, giày, phụ kiện) để tạo hàng triệu tổ hợp ngoại hình mà không phải vẽ lại animation!

### 1.3. Cấu trúc dữ liệu cốt lõi (`RaceDefinition` & `ClassDefinition`)
- **`RaceDefinition`:**
  - *Trình bày & Tạo NV:* `Race`, `EnglishName`, `CreationButtonHead`, `PreviewRelativeScale`, `RaceIcon`, `PartyHUDIcon`, `AttributeMap`, `Male`, `Female`, `Archetypes`
  - *Vật lý & Đánh thường:* `SpriteHeight`, `RaceHeight`, `ColliderRadius`, `IsFourLegged`, `IsRanged`, `MoveSpeed`, `AttackRange`, `AttackSpeed`, `AutoMovePenalty`, `ComboCooldown`, `SpellOffset`, `ProjectileSpeed`, `StaminaAttackCost`, `AttackCombos`, `AttackVFX`, `DustKickupOffsets`
  - *Sinh tồn & Khởi đầu:* `MaxHunger`, `MaxThirst`, `AttributeBonus`, `AttributeBaseCosts`, `StartingSpells`, `MenuPreviewSpells`, `SpaceBarSpell`, `ShiftSpell`, `StartingEmojis`
- **`ClassDefinition`:** `Class`, `Banner`, `ClassIcon`, `AttributeMap`, `AttributeBonus`, `AttributeBaseCosts`, `StartingSpells`, `MenuPreviewSpells`, `StartingEmojis`.

---

## 2. Hệ Thống Animation Chiến Đấu 2D & Lighting

### 2.1. Quy ước Spritesheet 4 lớp (có đủ trong `02_Combat_Animations/`)
Mỗi động tác nhân vật thường gồm 4 biến thể texture:
1. **Ảnh gốc (Diffuse):** Màu pixel art chuẩn (ví dụ `Attack1Body.png`, `Cast3.png`, `Idle.png`).
2. **`*_cm` (Color Mask):** Mặt nạ 8 kênh để đổi màu da/tóc/trang phục thời gian thực.
3. **`*_n` (Normal Map):** Bản đồ pháp tuyến 2D để ánh sáng đèn đuốc/chiêu thức trong Unity URP 2D đổ bóng nổi khối lên pixel art.
4. **`*_Flipped`:** Bản vẽ lật hướng riêng (giúp giữ đúng hướng nguồn sáng của Normal Map và chi tiết bất đối xứng như vũ khí tay phải / khiên tay trái).

### 2.2. Các trạng thái Animation (`PlayerAnimationState` — 18 trạng thái)
- **Chiến đấu & Di chuyển:** `Idle`, `Move` (tách thành 3 pha `RunStart` / `RunLoop` / `RunStop` qua `RunTransition`), `Attack` (combo `Attack1`, `Attack2`, `Attack3`), `QuickStrike`, `Cast` (`Cast1`..`Cast7`), `Lunge` (`Lunge`, `Lunge2`), `Ranged`, `Stun`, `Die`.
- **Hoạt động thế giới:** `Gather`, `Mining`, `Woodcutting`, `Fishing`, `Farming`, `Crafting`, `Cooking`, `Alchemy`, `CustomAnimation`.
- **Hướng hiển thị (`MonsterDirectionType`):** Hỗ trợ linh hoạt `TwoDirectional`, `ThreeDirectional`, `DiagDirectional`, `FourDirectional`, `EightDirectional` (`North, NorthEast, East, SouthEast, South, SouthWest, West, NorthWest`). Các clip trong `AnimatorController` đặt tiền tố theo hành động + hướng (`A` = Attack, `I` = Idle, `W` = Walk, `C` = Cast, `D` = Death, `G` = Gather, `M` = Mining, `S` = Stun...).

### 2.3. Cơ chế Chiến đấu (Action-RPG Core)
- **Input Buffering (`BufferedActionType`):** Gồm `Attack` và `Spell`, ghi nhớ lệnh người chơi bấm trước khi kết thúc frame animation để ra đòn mượt.
- **Đỡ đòn & Phản công (`ParryPrefab`):**
  - Đỡ thường tiêu hao Stamina (nếu vỡ Stamina sẽ bị choáng — `StaminaStunCheck`).
  - **Perfect Parry (`_perfectParryAchieved`):** Nếu chặn đúng thời điểm đòn đánh tới, hoàn lại Stamina đã trừ cùng frame (`RefundSameFrameBlockDrain`), mở khóa phản đòn (`CounterAttackCheck`) và kích hoạt các nâng cấp cây kỹ năng (`_atkSpeedUp`, `_applyVulnerable`, `_gainCritChance`, `_counterAttackBleed`, `_versatileParry`, `_enragingParry`).
- **Đổi vũ khí linh hoạt (`WeaponSwapPrefab`):** Chuyển đổi giữa Cận chiến (`swordSwapPrefab`) và Tầm xa (`crossbowSwapPrefab`), kích hoạt buff `VersatileWarrior` (tăng sát thương Vật lý/Phép và chia sẻ cho đồng đội trong phạm vi).
- **Hiển thị số sát thương (`DamagePopUp`):** Có cửa sổ gộp sát thương liên tiếp (`MERGE_WINDOW`), rung lắc riêng cho chí mạng (`CRIT_SHAKE_AMPLITUDE`), hỗ trợ 2 preset hoạt ảnh (`Base` và `WizardOfLegend`).

### 2.4. Hệ thống AI Quái vật & Boss (`CombatManager` & `MonsterBehaviour`)
- **Điều phối chiến đấu bằng Token (`CombatManager` + `CombatSession` + `CombatRoutineLibrary`):** Thay vì mọi con quái lao vào đánh cùng lúc gây hỗn loạn, mỗi phiên chiến đấu cấp một lượng `SessionTokensMax` theo nhịp `TurnInterval`. Mỗi chiêu thức (`MonsterRoutine`) tốn `TokenCost`, có `Weight` và `Cooldown`.
- **Phân vai & Hành vi (`MonsterRole`, `MonsterInCombatBehaviour`):**
  - *Vai trò:* `Swarm`, `StandardMelee`, `StandardRanged`, `EliteMelee`, `EliteRanged`, `GiantMelee`, `GiantRanged`, `MiniBoss`, `Boss`.
  - *Hành vi:* `Chase`, `Retreat`, `Kite`, `Turret`, `Escort` cùng vòng lặp 3 pha `SetDestination → Moving → Assessing`.
- **11 Biến thể Tinh anh (`EmpowermentModifier`):** Quái tinh anh có hào quang (`VfxAura`), hệ số sát thương/tốc độ/kháng choáng và chiêu đặc biệt (`ArcaneShielded`, `Blighted`, `Brutal`, `Flamecaller`, `Frostbound`, `Mortar`, `Spitter`, v.v.).
- **Boss nhiều giai đoạn (`BossInvulnerability` + `BossStage`):** Ngưỡng máu khóa bất tử (`VulnerableAtOrBelowPercent`), gọi đợt quái (`WaveEvent`) và yêu cầu số đòn phá khiên (`HitsToBreak`).

---

## 3. Hệ Thống Kĩ Năng, Cây Kĩ Năng & Công Thức Sát Thương

### 3.1. Cây Kĩ Năng khổng lồ (`SkillTreeNode` — 2.496 node)
Mỗi node (`SkillTreeNode`) chứa:
- `NodeId`, `Name`, `Description`, `Icon`
- `Class`, `Race`, `StartingNode`, `StartUnlocked`, `ArchetypeNode`, `MaximumPoints`
- `Prerequisites` (node điều kiện), `AdditionalPoints` (tổng điểm yêu cầu trong nhánh), **`MutuallyExclusiveWith`** (node đối lập — chọn nhánh A sẽ khóa nhánh B!)
- `UnlockSpell` (mở chiêu mới), `AssociatedSpell` + `SpellUpgradeName` (biến thể nâng cấp chiêu), `StatImprovements` (cộng chỉ số phẳng/phần trăm), `Passive`.
- **UX nâng cao rất đáng học hỏi:**
  - `SkillTreeManager` tự động vẽ đường nối thẳng/cong (`SkillTreeGeneratedLink`) và phân biệt trạng thái `Active / Available / NotActive`.
  - `SkillTreeSearch`: Ô tìm kiếm từ khóa trực tiếp trên cây kỹ năng (làm mờ các node không khớp và nhảy nhanh qua từng kết quả).
  - `SkillTreeNodeTooltip`: Nhúng **Video xem trước chiêu thức** ngay trong Tooltip (`_videoPanel`, `SpellVideoChoreography`) và hỗ trợ hoàn điểm (`HoldRespecButton` — giữ nút để Respec bằng Gold hoặc điểm miễn phí).

### 3.2. Chiêu thức (`SpellDefinition` — 254 chiêu) & Bảng cân bằng gốc
- Xem chi tiết toàn bộ thông số gốc trong file **`03_Skills_And_Spells\Data_CSV\MasterSpellSettings_DamageCalculation_Balance.csv`** với đầy đủ 21 cột:
  `Spell`, `Display Name`, `Element`, `Description`, `Modifiers`, `Effects`, `Stamina Cost`, `Concentration Cost`, `Health Cost %`, `Cooldown`, `Cast Radius`, `Cast Time`, `Cast Restriction`, `Friendly Fire`, `Spell Tags`, `Base Damage`, `Damage Type`, `Spell Radius`, `Charges`, `Charge Recharge`, `Charge Time`.
- Kiến trúc chạy chiêu (`BaseSpell` + `BaseSpellLibrary`): Hỗ trợ chiêu giữ nút để tụ lực/dẫn hướng (`HoldRelease`, `ReaimDuringHold`), ngắt chiêu khi bị choáng (`_destroyOnStun`, `_interruptible`), tự hủy theo khoảng cách/thời gian, và tạo hiệu ứng lưu ảnh/hạt sau khi kết thúc (`DestroyLingerSeconds`).

### 3.3. Hệ thống Sát thương, Kháng & 17 Hiệu ứng cộng dồn (`DamageFormulas`, `StackEffectDefinition`)
- **Hệ sát thương 2 nhánh lớn — 8 nguyên tố/kiểu (`DamageType`):**
  - *Vật lý (`PhysicalDamage` — chống bằng `Armor` theo từng loại):* **`Strike`** (Chém), **`Thrust`** (Đâm), **`Blunt`** (Đập).
  - *Phép thuật (`MagicDamage` — chống bằng `Resistance` theo từng hệ):* **`Fire`**, **`Ice`**, **`Electric`**, **`Decay`** (Độc/Phân rã), **`Ether`** (Hư không/Aether).
  - *Đặc biệt:* `Heal`, `Stun` (thanh tích lũy choáng `StunBuildUp / MaxStunBuildUp`).
- **Xuyên giáp & Chí mạng theo điều kiện (`DamageFormulas` + `Stat` — 121 chỉ số):**
  - Có xuyên giáp riêng cho từng hệ (`StrikePiercing`, `FirePiercing`, `ArmorPenetration`, `ResistancePenetration`...).
  - Hệ thống cộng sát thương & tỉ lệ/sát thương chí mạng **theo trạng thái mục tiêu**: vs `Bleeding`, `Poison`, `Stunned`, `Burning`, `Chilled`, `Echoed`, `FullHealth`, `LowHealth40` (dưới 40% máu), `WeakPointSense`!
- **17 Hiệu ứng cộng dồn (`StackEffectDefinition`):** `Alacrity`, `Bleeding`, `Burning`, `Chill`, `CrossbowSwap`, `DoubleStrike`, `Frostbound`, `Inoculation`, `Kindled`, `Poison`, `Rage`, `Shock`, `SwordSwap`, `TemporalEcho`, `TemporalSurge`, `TreantBurning`, `VersatileWarrior` — mỗi hiệu ứng định nghĩa `StackLimit`, giá trị chính (`PrimaryEffectValues`), hiệu ứng lan tỏa phụ (`SecondaryEffectRadius`, `SecondaryEffectValues`) và tương tác với Rune (`RuneContributions`).

---

## 4. Các Hệ Thống RPG Khác (Chỉ số, Trang bị/Rune, Chế tạo, Hội thoại, Codex)

1. **8 Chỉ số cốt lõi & 3 Tài nguyên (`PlayerStats`):**
   - *8 Chỉ số nền:* `Memory`, `Charisma`, `Adventure`, `Physique`, `Intelligence`, `Agility`, `Strength`, `Energy`.
   - *3 Tài nguyên:* `Health`, `Stamina` (đánh thường, đỡ đòn, kỹ năng vật lý), `Concentration` (phép thuật).
   - *Phụ trợ:* `Encumbrance` (tải trọng), `SpellHaste`, `AttackSpeed`, `MovementSpeed`, `HealingPower`, `GuardEfficiency`, `MinionHealth/Damage/Crit`.
2. **Hệ thống Trang bị & 43 Bộ Rune (`Rune`, `RuneSetDefinition`, `RuneManager`):**
   - Mỗi món trang bị/Rune có: `Set` (thuộc 1 trong 43 bộ như `Aethershade`, `Blightseed`, `Brutalclaw`, `Ferocity`, `Lifebloom`, `Pyreweaver`...), `SlotType`, `Rarity` (6 cấp: `Normal`, `Uncommon`, `Rare`, `Heroic`, `Mythical`, `Ancient`), `Stars`, `Level`, `PrimaryStat` + mảng `SecondaryStats` có thể cường hóa (`StatUpgrades`).
   - Có cơ chế phân rã lấy Essence (`BreakDownRune`) và kích hoạt kỹ năng bộ theo mốc số món (`BonusTiers`, ví dụ mốc 3 món & 6 món).
3. **Hệ thống Hành trang & Chế tạo (`Inventory`, `Item` — 393 vật phẩm, `Recipe` — 231 công thức):**
   - Phân loại `InventoryKind` (`Item`, `Rune`, `Pet`), hỗ trợ độ bền (`Durability`), đồ ăn bị hỏng theo thời gian (`DecayTime`, `DecayIntoItem`), ô tự động ăn/uống (`EquippedFood`, `EquippedDrink`), so sánh đồ 2 bên (`_compareTooltip`) và hàng đợi chế tạo tự rút nguyên liệu từ rương xung quanh (`SupplyChests`).
4. **Hệ thống Hội thoại & Quan hệ 4 trục (`RelationshipData`, `DialogueChoice`):**
   - 4 chỉ số quan hệ độc lập: `Opinion`, `Friendship`, `Romance`, `ValueAlignment`.
   - Hệ thống Tag điều kiện (`InstanceTags`, `PlayerTags`, `WorldTags`) để rẽ nhánh cốt truyện & mở khóa danh hiệu quan hệ (từ `Stranger` đến `Kindred Soul`, `Steadfast Ally`, `Destinated Paramour`...).
5. **Hệ thống Bách khoa (`CodexDatabase` — 14 danh mục, 731 mục), Nhiệm vụ (`150 Quest`, `32 Deed` nhiều Tier) & Thú cưng (`9 PetBehaviourConfig`):**
   - Xem toàn bộ mô tả chi tiết cơ chế game trong `04_Game_Systems_UI_And_Docs\Data_CSV\Codex_EN.csv`.

---

## 5. Danh mục file tham khảo đi kèm trong thư mục này
- `IL2CPP_AssemblyCSharp_ClassSchemas.txt`: Danh sách **3.411 class C#** của game kèm toàn bộ tên `Fields`, `Properties`, `Methods` (rất tiện để tra cứu cách đặt tên kiến trúc hệ thống).
- `ScriptableObjects_Catalog/`: 44 file danh sách toàn bộ **5.196 ScriptableObject** phân theo từng hệ thống (`SkillTreeNode_2496.txt`, `SpellDefinition_254.txt`, `Item_393.txt`, `Recipe_231.txt`, `RuneSetDefinition_43.txt`, `StackEffectDefinition_17.txt`, `RaceDefinition_9.txt`, `ClassDefinition_6.txt`, v.v.).
