# Tủ đồ từng pet

Bản đề xuất để duyệt thiết kế. Mục tiêu là mỗi bé có nhiều trang phục và người chơi có thể cho hai bé cùng loài mặc khác nhau.

## Trải nghiệm đề xuất

1. Nhấp chuột phải vào pet đang sống, chọn **Tủ đồ**. Hiện tên, tuổi và bộ đang mặc. Trứng và bia mộ không có thao tác này.
2. Chọn hình thu nhỏ để thử. Khung xem trước cho phép chuyển giữa đứng, đi, ngủ và bay nếu bé biết bay. Pet ngoài desktop tiếp tục hoạt động như cũ.
3. **Mặc ngay** lưu riêng cho bé đang chọn. **Hủy** hoặc đóng cửa sổ bỏ lựa chọn thử. **Mặc định** cho phép thử lại tạo hình gốc.
4. Khi lớn lên, bé giữ chủ đề, trang phục thay đổi theo tuổi. Chuyển mùa không tự thay đồ. Đổi đồ không tác động đến sức khỏe, vị trí hoặc hành vi.

## Phạm vi hình ảnh

Đề xuất ba bộ mới cho mỗi loài, mặc nguyên bộ trong phiên bản đầu. Chưa tách mũ và áo để phối tự do.

![Mèo, Rồng và Slime](collections.png)

| Từ trái sang phải | Dấu hiệu nhận biết | Điều chỉnh theo loài |
|---|---|---|
| Mưa vịt vàng | Áo vàng, khóa xanh, túi vịt | Chừa tai mèo và sừng rồng |
| Tiệm bánh dâu | Mũ bếp, tạp dề caro hồng | Để mầm Slime xuyên qua mũ |
| Nhà thiên văn | Xanh đêm, trăng vàng, sao ngọc | Áo choàng ngắn để cánh cử động |

![Nhà thiên văn theo tuổi và tư thế](astronomer.png)

Sơ sinh dùng chăn thêu sao. Thiếu niên mang cặp. Mèo già giữ kính và áo len, bỏ gậy khi ngủ. Đây là tranh định hướng, cần tách nền và hoàn thiện từng tư thế trước khi dùng trong ứng dụng.

## Nghiệm thu

- AC1. Hai mèo mặc hai bộ khác nhau, giữ đúng lựa chọn khi mở lại ứng dụng. Thử rồi hủy không đổi bộ đã lưu.
- AC2. Từng bộ phát hành hỗ trợ đủ bảy tuổi sống và mọi động tác hợp lệ. Không lộ đồ gốc khi đi, ăn, vui, ngủ, bị kéo, đau, ốm, chơi hoặc bay.
- AC3. Chuyển tuổi giữ chủ đề. Đổi đồ giữa động tác không đặt lại bước chân, ngắt nhịp cánh hay thay đổi vị trí.
- AC4. Dữ liệu cũ mở bằng đồ gốc. Thiếu bộ hoặc ảnh lỗi vẫn hiển thị pet đúng tuổi, không nhấp nháy giữa hai bộ.
- AC5. Đích phát hành đủ 15 loài, mỗi loài có đồ mặc định và ba lựa chọn mới. Bản thử giới hạn theo [kế hoạch](plan.md).
