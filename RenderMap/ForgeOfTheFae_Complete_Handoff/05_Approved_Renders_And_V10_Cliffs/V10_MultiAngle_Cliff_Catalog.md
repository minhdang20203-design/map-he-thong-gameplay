# Bộ Mẫu Vách Núi Đa Góc Độ `V10` (1:1 Pixel-Exact — Cao `160px` > `2.5×` Nhân Vật)

> [!NOTE]
> Toàn bộ 8 mẫu dưới đây sử dụng đúng bộ tile gốc `Forge of the Fae` đổi sang tông **Đá Xám Granite + Đất sỏi `Valley V2`**:
> - **Không còn hình khối tam giác cân `/\` hay vách thẳng tắp**: Mọi hướng (Chéo `40°`, Chéo dốc `50°`, Dọc Trái/Phải `N→S`, Vòng cung chữ `U`, Đảo núi tự do) đều uốn lượn thùy lồi – vịnh lõm (`S-curve`) liên tục.
> - **Cỏ & bóng tối vát mượt 45° (`Flush-Bevel Grass`)**: Dùng đúng bộ tile vát chéo của *Forge of the Fae* (`Cols 6..9, Rows 4..7` + `Cols 10..11, Rows 7..8`), xóa sạch viền răng cưa vuông 90° kiểu Minecraft.
> - **Chiều sâu & chi tiết địa chất**: Vách đá Granite cao `5 ô (160px)` so với nhân vật `Chí Thắm (64px)` đứng dưới chân núi, có bóng đổ chân vách (`GrassShadow`), mỏm đá nhô 3D (`CliffOutcroppings`), và bãi đất sỏi `Valley V2` ôm cụm tảng đá.
> - *(Xem thêm phân tích cách phối hợp vách thấp `2 ô (64px)` ở chân đồi với vách cao `5 ô (160px)` để phá độ đều chiều cao tại [`../../TONG_HOP_MAP_FORGE_OF_THE_FAE.md`](../../TONG_HOP_MAP_FORGE_OF_THE_FAE.md#8-đánh-giá-thẳng-thắn-về-bộ-mẫu-v10-mới-nhất-đột-phá-đã-đạt-được--hướng-tinh-chỉnh-tiếp-theo).)*

---

## Bảng A — 4 Góc Chéo & Dốc Xiên Uốn Lượn (`A1 – A4`)

![Bảng A: 4 góc chéo uốn lượn](./V10_MultiAngle_Cliffs/V10_CLIFF_SET_A_4SlantedAngles_1to1.png)

- **Mẫu A1 (`SW → NE ~40°`, đối ứng Ảnh mẫu 1):** Sống núi chéo Tây Nam → Đông Bắc uốn lượn 3 thùy đá nối tiếp, lưng núi phía Bắc lượn sóng mềm tự nhiên.
- **Mẫu A2 (`NW → SE ~40° + Mũi đá lồi & Thang hõm`, đối ứng Ảnh mẫu 5):** Mở đầu bằng mũi thang đá hõm, lượn vào vịnh nhỏ rồi **nhô hẳn mũi đá tròn ra phía Tây Nam** (đặt cụm đá + rương báu như ảnh mẫu 5) trước khi thoải xuống Đông Nam.
- **Mẫu A3 (`Chéo dốc NE → SW ~50°`, đối ứng Ảnh mẫu 3):** Dải núi xiên dốc đứng từ Đông Bắc xuống Tây Nam qua 4 tầng thùy đá 3D gối nhịp nhàng (`1-col overlap`), không có bất kỳ đoạn cắt thẳng 45° nào.
- **Mẫu A4 (`Chéo dốc NW → SE ~50°`):** Đối xứng với `A3`, đổ dốc từ Tây Bắc xuống Đông Nam qua 4 thùy đá tròn.

---

## Bảng B — Vách Núi 2 Bên (`N → S`), Hẻm Núi Chữ U & Đảo Cao Nguyên (`B1 – B4`)

![Bảng B: Vách 2 bên, hẻm núi chữ U & cao nguyên đa thùy](./V10_MultiAngle_Cliffs/V10_CLIFF_SET_B_SideWalls_And_Canyons_1to1.png)

- **Mẫu B1 (`Vách bên Trái N → S nhìn sang Phải`, đối ứng Ảnh mẫu 2 & góc trên trái `ShadyGlen`):** Chạy dọc Bắc → Nam nhưng nhấp nhô ra – vào liên tục từng thùy đá + vịnh cỏ mát, triệt tiêu hoàn toàn đường kẻ dọc cứng nhắc.
- **Mẫu B2 (`Vách bên Phải N → S nhìn sang Trái`, đối ứng Ảnh mẫu 4):** Chạy dọc Bắc → Nam bên rìa Đông, vươn các mũi đá 3D sang trái ôm lấy các hõm thung lũng.
- **Mẫu B3 (`Vách Vòng Cung Hẻm Núi Chữ U 180°`):** Ôm trọn thung lũng/hồ nước từ 3 phía với cầu thang đá nằm gọn trong hõm giữa và 2 cánh núi thùy đá đổ xuống hai bên.
- **Mẫu B4 (`Cao Nguyên / Đảo Núi Đa Thùy Tự Do`):** Lồi lõm bất đối xứng ở cả 4 phía (lưng núi 2 đỉnh yên ngựa, mặt trước uốn vịnh kèm thang đá), dùng làm đảo giữa hồ hoặc đồi điểm nhấn giữa thung lũng.

---

## Phụ Lục — 5 Góc Vách Mẫu Từ Map Gốc `Forge of the Fae` Dùng Để Đối Chiếu

| Góc mẫu 1 (`SW → NE` uốn lượn) | Góc mẫu 2 (`Vách Trái N → S` nhiều thùy) | Góc mẫu 3 (`Chéo dốc NE → SW`) |
| :---: | :---: | :---: |
| ![Góc 1](./V10_MultiAngle_Cliffs/Ref_CliffAngles/Ref_Angle_01_SW_to_NE_Curve.jpg) | ![Góc 2](./V10_MultiAngle_Cliffs/Ref_CliffAngles/Ref_Angle_02_LeftWall_N_to_S_Lobes.jpg) | ![Góc 3](./V10_MultiAngle_Cliffs/Ref_CliffAngles/Ref_Angle_03_Steep_NE_to_SW_Spine.jpg) |

| Góc mẫu 4 (`Vách Phải N → S` nhiều mũi lồi) | Góc mẫu 5 (`NW → SE` + Mũi lồi & Thang) |
| :---: | :---: |
| ![Góc 4](./V10_MultiAngle_Cliffs/Ref_CliffAngles/Ref_Angle_04_RightWall_N_to_S_Lobes.jpg) | ![Góc 5](./V10_MultiAngle_Cliffs/Ref_CliffAngles/Ref_Angle_05_NW_to_SE_Promontory_Chest.jpg) |
