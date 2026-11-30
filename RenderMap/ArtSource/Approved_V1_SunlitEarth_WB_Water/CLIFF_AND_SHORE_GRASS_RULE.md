# Quy Tắc Phủ Cỏ Mép Bờ Nước & Vách Đá (Valley Grass-Lip Standard)

> **Quy tắc bắt buộc áp dụng cho Layer-1 (Bờ nước, Bờ hồ, Đảo nhỏ) và TẤT CẢ các vách đá cao Layer-2+ sau này.**

## 1. Nguyên tắc hình ảnh cốt lõi
- **KHÔNG để lộ vành đai đất trần rộng (2–4 ô tile) dọc theo bờ nước hoặc trên đỉnh vách đá / đảo nhỏ.**
- **Cỏ xanh (dùng đúng pack cỏ gốc `wildernessTilesGrass.png` của dự án) phải phủ sát ra tận mép rìa đá Granite**, chỉ chừa lại **những nhúm đất bé xíu không đều (`2–5 px`)** ló ra tự nhiên dọc ~25–35% rìa đá (tạo cảm giác tự nhiên kiểu Stardew Valley), 65–75% rìa còn lại lá cỏ chồm sát tới tận đá kèm ngọn cỏ rũ xanh đậm (`#4B7D42` / `#3C6B3F` / `#315A3E`) và 1px bóng ấm (`#986728`) đổ xuống nhúm đất nhỏ.
- **Đất trần `V1` (`#C28E44`) chỉ xuất hiện có chủ đích tại:**
  1. Đường mòn giao thông (`surf == 4`),
  2. Sân nông trại / quảng trường (`surf == 9`),
  3. Đầu cầu gỗ (`bridgeZone == true`) & đầu cầu thang đá nối lên/xuống vách.

## 2. Bộ Tileset chính thức trong Pack `Approved_V1_SunlitEarth_WB_Water/01_Tiles/`
| Thành phần | Khi giáp đồng cỏ / Đảo / Đỉnh vách đá *(Mặc định ~85–90%)* | Khi giáp đường mòn / Đầu cầu / Cầu thang |
| :--- | :--- | :--- |
| **Bờ nước & Đảo nhỏ (4 frame, nước `W-B`)** | `wildernessTilesCliffsWaterGrass.png` (`SH_WATER_GRASS`) | `wildernessTilesCliffsWater.png` (`SH_WATER`) |
| **Vách đá cao Layer-2+ (H2 / H3 / H4 / Miệng hang)** | `wildernessTilesCliffsGrass_ValleyLip.png` *(cỏ phủ sát + nhúm đất 2–5px)* hoặc `wildernessTilesCliffsGrass.png` *(100% cỏ)* | `wildernessTilesCliffs.png` (`SH_CLIFFS`) |
| **Cỏ nền & Thảm hoa** | `wildernessTilesGrass.png`, `wildernessTilesGrass_Tufts01A.png`, `wildernessTilesFlowers.png` *(nguyên bản pack gốc)* | — |
| **Chi tiết nền đất (Hố lõm tròn, Sỏi kem, Đá dăm)** | — | `valleyEarthDetails_Transparent.png` *(rải thưa ~15% trên ô đất trống)* |

## 3. Lưu ý khi lập trình Builder Vách Đá Layer-2+ sau này
1. Trong bước tính vertex mask cỏ (`vLight`), **KHÔNG cấm cỏ trên vùng bờ nước hay đỉnh vách đá** — chỉ đặt `okLight = false` tại đường mòn, sân Farm, đầu cầu và lối vào cầu thang.
2. Mọi đỉnh cao nguyên, đảo nổi, và mép vách đá không có đường mòn đi ngang đều mặc định dùng **`wildernessTilesCliffsGrass_ValleyLip.png`** (hoặc `wildernessTilesCliffsGrass.png`), tuyệt đối không dùng `wildernessTilesCliffs.png` đất trần làm viền rộng quanh vách.
3. Tại đúng 1 ô chuyển tiếp nơi đường mòn hoặc cầu thang chạm vách đá/bờ nước, mask lớp cỏ bevel sao cho chỉ vẽ lên pixel đất (không đè lên pixel đá Granite hoặc mặt nước).
