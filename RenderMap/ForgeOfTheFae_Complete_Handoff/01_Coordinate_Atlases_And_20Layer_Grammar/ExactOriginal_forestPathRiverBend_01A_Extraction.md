# Trích Xuất Chính Xác 100% Map Gốc `forestPathRiverBend` (`60 × 48` Ô • 20 Lớp Tilemap • Màu `01A` • Không Cây)

Trích xuất trực tiếp từ `Forge of the Fae_Data/resources.assets` (`PathID = 52994`, kích thước thật **`60 × 48` ô** = `1,920 × 1,536 px` ở `32×32 px/ô`, gồm **20 lớp Tilemap** + **106 SpriteRenderer**), loại bỏ toàn bộ cây và chuyển đổi **100% từng ô 1-1** sang bảng màu **`01A`** (hiệu chỉnh chuẩn ma trận `Matrix4x4f` row-major của Unity — sai lệch **0.00 px**).

---

## 1. So Sánh 3 Bản Song Song (Gốc Có Cây • Gốc Bỏ Cây • Bản `01A` Bỏ Cây)

![EXACT_04 — So sánh 3 bản song song](./EXACT_04_ThreeWay_Comparison_forestPathRiverBend.png)

---

## 2. Soi Cận Cảnh `1:1` Pixel Thật — 4 Khu Vực Trọng Điểm (Màu `01A`)

![EXACT_05 — Soi cận cảnh 1:1 4 khu vực trọng điểm](./EXACT_05_01A_4Closeups_1to1.png)

---

## 3. Giải Phẫu Kiến Trúc 20 Lớp Tilemap Thật Của `Forge of the Fae`

![EXACT_06 — Giải phẫu 4 giai đoạn xếp 20 lớp Tilemap](./EXACT_06_4Stage_LayerBreakdown_01A.png)

| Thứ tự (`Layer, Order`) | Tên lớp Tilemap | Số ô | Tileset / Vai trò |
| :--- | :--- | :---: | :--- |
| `(0, -1)` | `UnderBridge` | — | Lớp nước chảy ngầm dưới chân cầu |
| `(0, 0)` | `Height0/Ground0` | `1,651` | Nền đất tầng thấp (`wildernessTilesCliffs`) |
| `(0, 1)` | `Height0/Water0` | `900` | Mặt sông, thác 4 bậc, ghềnh nước, bờ đá nước (`wildernessTilesCliffsWater` + `Cliffs`) |
| `(0, 2)` | `Height0/GrassLight0` | `807` | Thảm cỏ sáng vát mép 45° tầng thấp (`wildernessTilesGrass`) |
| `(0, 3)` | `Height0/GrassShadow0` | `631` | Mảng cỏ rêu tối tạo chiều sâu tầng thấp (`wildernessTilesGrass`) |
| `(0, 4)` | `Height0/GroundStack0` & `Bridge` | `119` + `18` | Lớp chồng mép đất/cỏ phụ & cầu ván dọc (`wildernessTilesBridge`) |
| `(0, 5)` | `Height0/RockShadows0` | `33` | Bóng đá bán trong suốt đổ lên cỏ/đất (`wildernessShadowsRocks`) |
| `(0, 7)` | `Height0/Cliffs0` | `897` | **Mặt vách đá Nam/Đông/Tây & cầu thang** — pha trực tiếp `Cliffs` + `CliffsGrass` trên cùng lớp |
| `(0, 8)` | `Height0/CliffGrassHack0` | `14` | Các ô đè mép tinh chỉnh mối nối vách đá góc lõm |
| `(0, 10)` | **`Height0/NorthCliffs0`** | `379` | **Lớp riêng cho gờ vách hướng Bắc** — giúp mép uốn lượn phía Bắc không bao giờ đụng vách Nam |
| `(0, 10)` | `BridgePosts` & `Height0/Decor0` | `4` + `189` | Trụ cầu, đá tảng, hoa cỏ, chân cầu vòm tầng thấp |
| `(0, 11..15)` | `Height1/` (`Water1`, `Grass1`, `GrassShadow1`, `RockShadow1`, `GroundStack1`) | `1,658` | Toàn bộ bề mặt **tầng cao (H1)** nằm trên đỉnh vách đá |
| `(0, 20)` | `Height1/Decor1` | `246` | Đá tảng, bụi cỏ, hoa dại tầng cao |
| `(3, 1)` | `AboveAll/AboveAll` | `6` | Tán cây che trên đầu nhân vật (đã lọc bỏ ở bản không cây) |

---

## 4. Toàn Cảnh `1:1` Full Resolution (`1,920 × 1,536 px` • Màu `01A` • Không Cây)

![EXACT_03 — Toàn cảnh 1:1 forestPathRiverBend bỏ cây, màu 01A](../04_Original_ForgeOfTheFae_Maps/24_Maps_Perfect_1to1/EXACT_03_01A_forestPathRiverBend_NoTrees.png)

- **File JSON đầy đủ cả 20 lớp:** [`./forestPathRiverBend_NoTrees_Blueprint.json`](./forestPathRiverBend_NoTrees_Blueprint.json)
- **Bản gốc có cây:** [`../04_Original_ForgeOfTheFae_Maps/24_Maps_Perfect_1to1/EXACT_01_Original_forestPathRiverBend_Full.png`](../04_Original_ForgeOfTheFae_Maps/24_Maps_Perfect_1to1/EXACT_01_Original_forestPathRiverBend_Full.png)
- **Bản gốc bỏ cây:** [`../04_Original_ForgeOfTheFae_Maps/24_Maps_Perfect_1to1/EXACT_02_Original_forestPathRiverBend_NoTrees.png`](../04_Original_ForgeOfTheFae_Maps/24_Maps_Perfect_1to1/EXACT_02_Original_forestPathRiverBend_NoTrees.png)
