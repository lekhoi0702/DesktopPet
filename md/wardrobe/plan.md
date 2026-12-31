# Kế hoạch phát triển Tủ đồ

Bản dự thảo theo [đặc tả](spec.md). Dùng .NET và WPF hiện có.

## 1. Kiểm chứng hình ảnh trước khi nhân rộng

Trang phục gốc đã nằm trong ảnh nhân vật. Vẽ trọn từng dáng để tránh lộ mũ, cổ áo và tay áo cũ. Thử Mèo với Nhà thiên văn và Mưa vịt vàng, thêm Rồng bay và Slime đứng để kiểm tra cánh và thân trong suốt. So sánh ở kích thước desktop trên nền sáng và tối. Căn theo bàn chân, tâm thân khi bay và vị trí mắt khi chuyển khung.

## 2. Lưu lựa chọn từng bé và dựng tủ đồ (AC1, AC4)

- Thêm OutfitId vào PetEntity, mặc định default. Dùng cơ chế lưu AppState hiện tại. Kiểm tra đường lưu và đọc, kể cả bản lưu cũ thiếu trường này.
- Tạo OutfitCatalog trong Core với mã ổn định, tên, loài và tuổi hỗ trợ. Mã đề xuất là rain-duck, berry-baker và astronomer.
- Mở WardrobeDialog từ DesktopOverlayWindow, giữ Id bé và lựa chọn thử riêng. Khi xác nhận, kiểm tra lại bé còn sống, tuổi hiện tại và bộ còn khả dụng. Nếu bé lên tuổi lúc đang thử, cập nhật bản xem trước trước khi lưu.

## 3. Hiển thị (AC2–AC4)

- Dùng LifecycleSpritePathResolver cho đồ mặc định. Với bộ mới, xác định động tác trước khi ánh xạ sang ảnh để phân biệt các trạng thái đang dùng chung ảnh ở tuổi Nhỏ và Trưởng thành. Quy ước outfits/{outfit}/{stage}/{species}/{pose}.png.
- Kiểm tra cả PetVisualControl, phần Stride, AgeIllustration và StudioSpriteLoader vì tuổi Trưởng thành còn dùng thân và chân rời. Với bộ mới dùng ảnh nguyên dáng theo nhịp bước hiện có. Giữ nguyên logic chuyển động, nhịp đập cánh và thứ tự vẽ ô che mưa.
- Khóa bộ nhớ đệm gồm bộ đồ, tuổi, loài và dáng. Chỉ nạp trước bộ đang dùng và ảnh xem thử cần thiết. Chuyển cả bộ sau khi nạp thành công. Nếu thiếu ảnh, vô hiệu hóa bộ lỗi cho loài và tuổi đó, ghi đường dẫn lỗi một lần và dùng bộ gốc đồng nhất.

## 4. Kiểm thử và phát hành (AC1–AC5)

1. Viết kiểm thử lưu hai pet cùng loài, hủy thử, trở về mặc định, lên tuổi, thiếu ảnh và đọc dữ liệu cũ. Kiểm kê từng tổ hợp và thử giải mã PNG.
2. Chạy thử WPF với Mèo đủ bảy tuổi và hai bộ, kiểm tra cả leo, trượt và tiếp đất. Kiểm tra Rồng bay liên tục, Slime không mất mầm. Đo dung lượng đóng gói, bộ nhớ và độ trễ đổi đồ trước khi mở rộng.
3. Nếu chuẩn hóa 13 dáng cho cả bảy tuổi và thêm hai khung bay cho ba loài ở sáu tuổi thì mỗi bộ cần 15 × 7 × 13 + 3 × 6 × 2 = 1.401 khung. Ba bộ cần 4.203 khung trước khi tính tái sử dụng. Đây là dự toán theo thiết kế mới.
4. Hoàn thiện lần lượt Mèo, Rồng, Slime rồi 12 loài còn lại. Chỉ mở bộ đã đủ dáng cho từng loài. Chạy toàn bộ kiểm thử và kiểm tra bản Release trên Windows. Nếu gặp lỗi, ẩn bộ khỏi danh mục và trả về đồ gốc, giữ mã đã lưu để khôi phục.
