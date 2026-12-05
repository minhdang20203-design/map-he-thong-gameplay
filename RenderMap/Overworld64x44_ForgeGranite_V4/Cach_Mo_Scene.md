# Overworld 64×44 · Lớp Đá Xám Granite (Forge) + Cỏ & Nước Gốc Map

## Cách mở và kiểm tra trong Unity
1. Mở thư mục `Overworld64x44` bằng **Unity `6000.6.9f1`**.
2. Mở scene `Assets/Overworld/Overworld64x44_FullRiver.unity` và bấm **Play**.
3. Điều khiển:
   - `WASD` hoặc phím mũi tên: di chuyển Chí Thắm (đi qua cả 2 cầu gỗ bình thường).
   - Phím `1`–`4`: xem ánh sáng các mốc **8h sáng / 12h trưa / 17h45 hoàng hôn / 21h đêm**; phím `0` chạy lại đồng hồ.
   - Phím `G`: bật/tắt cỏ động theo gió (`WindGrass`).
4. **Muốn soi riêng lớp đá Forge trần (ẩn cỏ rủ H1):** trong Hierarchy mở `Grid 64 x 44 > H1/H0 · Cụm gờ đá toàn sông` rồi tắt 2 object:
   - `00 · Thảm cỏ H1 liền mặt`
   - `01 · Ngọn cỏ rủ trên gờ` (bóng cỏ rủ 1–2 px trên đá)

## Các thay đổi đã tích hợp trong scene `Overworld64x44_FullRiver.unity`
- **Giữ nguyên 100% phần gốc map:** Cỏ nền (`PainterlyGround`), Cỏ đan liền (`BladeField`), Cỏ động theo gió (`WindGrass`), Lối mòn, 2 Cầu gỗ, Nước động (`RiverCurrent` + `PilotWaterVeil`), Ánh nắng theo giờ (`MeadowDaylight`) và nhân vật Chí Thắm.
- **Lớp đá mới (`Assets/Overworld/RiverBankPack/ForgeGranite/`):**
  - `Face/` (245 tile) & `ForgeGraniteRock.shader` / `ForgeGraniteRock.mat`: trích 100% lớp đá xám Granite từ Forge (bỏ hoàn toàn mặt cỏ, đất và nước phẳng của Forge; đã bo góc 4 hướng `NW/NE/SW/SE` và lọc sạch sỏi rác trôi nổi), nhận ánh nắng loang `MeadowDaylight` theo giờ mà không cháy sáng.
  - `Water/` (290 tile) & `PilotFlowProfile.asset`: căn mép nước ngọc gốc map khít 1:1 vào chân đá Granite mới và cập nhật profile dòng chảy cho `RiverCurrent.shader`.
  - `Bed/` (166 tile): bỏ lớp đá chìm lặp cũ, thay bằng đá Granite chìm tự nhiên + bóng phản chiếu bờ đá + bóng đổ gầm 2 cầu gỗ.
  - `Emergent/` (70 tile trên `05 Đá rời`): thay toàn bộ 20 tảng đá màu tím lạc tông bằng đá tảng Granite trên cỏ (+ bóng) và đá nổi Granite giữa sông.
  - `H1_CanopyMask.png`, `GrassShadow/` (160 tile), `Pilot_Grass_Clear.png`, `H1_BladeTrim.png`: dùng chính cỏ painterly gốc của `Overworld64x44` rủ hữu cơ lên vai đá Granite (chừa sạch đường đất & 2 đầu cầu).
  - `Va chạm · bờ sông và chân vách`: cập nhật lại 3 `PolygonCollider2D` `Lòng sông` khớp bờ đá mới, giữ 2 cầu gỗ đi qua thông thoáng.
- **Tái dựng lại trong Unity Editor:** menu `Foothill > River Bank Pack > Build Forge Granite River Scene` (`Assets/Overworld/Editor/ForgeGraniteRiverBuilder.cs`).
