# Tương tác cửa sổ — 31/12/2026

Đã cập nhật mã nguồn cho 5 đợt. Không đóng gói theo yêu cầu người dùng. Pet luôn tương tác với cửa sổ. Đã bỏ công tắc ở khay hệ thống và trường cấu hình tương ứng.

## Kiểm chứng

- WIN-01 đến WIN-04 — Kiểm tra ID, kéo 30/60/120 FPS, thu hẹp, cửa sổ bị che, đóng khi đang nhảy và chuyển động bay sau khi mất bệ.
- WIN-05 đến WIN-08 — Kiểm tra né con trỏ, cử chỉ, leo hai cạnh, gián đoạn bởi chăm sóc và đọc bản lưu từng tắt tương tác.
- WIN-09 và WIN-10 — Kiểm tra đủ loài, giữ trang phục, ngồi cạnh nhau, chỗ đáp riêng khi đảo thứ tự hai bé, từ chối hoặc tháo tầng thiếu chỗ.
- DesktopPet.Tests đạt 194/194, gồm 18 ca mới trong WindowPlayTests.cs. Kiểm tra WPF ngoài màn hình với 90 khung, 15 loài trưởng thành. [Bảng kiểm tra ảnh](qa.png) có các cột ngồi, leo, nhìn xuống, giữ thăng bằng, nghỉ khi mặc đồ và trượt. Bảng thử ép dáng để kiểm tra hiển thị nên có cả dáng không dùng tự động ở từng loài.

Chưa xác nhận trực tiếp việc nhận click của ứng dụng bên dưới, hiệu năng p95, Snap, Alt+Tab, DPI khác nhau và nhiều màn hình. Chưa phát hành.
