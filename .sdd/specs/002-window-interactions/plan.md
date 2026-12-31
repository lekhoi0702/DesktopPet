# Kế hoạch mở rộng tương tác cửa sổ

## Điểm xuất phát

DesktopWorldEngine đã hỗ trợ thả lên mép trên, đi lại 10–22 giây, tự tìm bệ, nhảy từ sàn và chuyển giữa các bệ gần nhau. FindTrackedPerchWindow chọn theo tâm ngang của pet và sai lệch mép trên tối đa 18 DIP. WindowPlatformRect chỉ chứa hình học. Hai cửa sổ cùng cao có thể bị nhầm, còn kéo dọc giữa hai lần quét dễ làm mất bệ.

## Phương án

| Cách làm | Ưu điểm | Hạn chế |
|---|---|---|
| Nới ngưỡng 18 DIP | Ít sửa mã | Khó phân biệt hai cửa sổ sát nhau, dễ bám nhầm |
| Theo dõi định danh qua các lần quét | Tận dụng Win32 và vòng lặp WPF hiện có, kiểm thử được bằng dữ liệu giả | Phải xử lý độ trễ khi kéo nhanh |
| Nhận sự kiện di chuyển Win32 kết hợp quét đối chiếu | Có thể giảm độ trễ | Thêm vòng đời đăng ký, lọc và đồng bộ sự kiện |

Chọn phương án thứ hai. Chỉ thử sự kiện nếu đo thực tế thấy pet tụt lại khi kéo. Không thêm thư viện hay cơ sở dữ liệu.

## Đợt 1 — Bám đúng cửa sổ và phản ứng khi kéo

Phạm vi WIN-01 đến WIN-05 và WIN-08. Bản thử đầu tiên dùng một pet và hai cửa sổ ngang nhau.

1. Win32WindowInterop thu thập khung theo thứ tự trước sau. Ánh xạ HWND và PID thành mã phiên, bỏ mã khi cửa sổ biến mất. Loại cửa sổ của DesktopPet. Tách điều kiện che khuất khỏi điều kiện làm bệ để cửa sổ sát trần vẫn che bệ bên dưới. Dùng cùng hệ DIP với overlay.
2. DesktopAppController chuyển một ảnh chụp hình học có thời điểm lấy mẫu cho tất cả pet. Giữ chu kỳ quét 60/320 ms hiện có để đo trước. Khi đang bám, thử đọc riêng vị trí cửa sổ đích giữa các lần quét nếu cần. Không gọi EnumWindows cho từng pet.
3. Trong RuntimeModels, bổ sung mã bệ tùy chọn, điểm chân tương đối theo cạnh trái, mẫu vị trí trước và trạng thái giữ thăng bằng. Chỉ lưu trong RAM. Dữ liệu không có mã vẫn chạy nhánh hình học cũ. Khi đã có mã, mất mã thì nhả bám.
4. Trong Core, tính các đoạn mép còn trống bằng cách trừ hình chiếu cửa sổ phía trước cắt vùng thân pet, chỗ các pet đã giữ và vùng sát nút hệ thống. Kiểm tra chiều cao theo kích thước từng bé. Ưu tiên pet đang đứng, sau đó xét pet sắp đáp theo thứ tự ổn định. Chỉ giữ đích tới khi đáp hoặc hủy.
5. DesktopWorldEngine phân biệt tịnh tiến với đổi kích thước bằng biến thiên hai cạnh. Khi tịnh tiến, cộng độ dời cửa sổ vào điểm chân đúng một lần mỗi mẫu. Khi đổi chiều rộng, ưu tiên giữ vị trí màn hình còn hợp lệ. Nội suy ngắn giữa mẫu, giới hạn theo khoảng trống. Dùng vận tốc theo thời gian lấy mẫu và độ hụt chân để phân biệt kéo thường với kéo giật. Hiệu chỉnh bằng bản ghi kéo tay ở nhiều DPI. Sau khoảng dừng ngắn mới tiếp tục đi.
6. PetVisualControl nghiêng nhẹ rồi trở về dáng cũ, không thay đổi tọa độ vật lý. DesktopOverlayWindow cho chuột đi xuyên phần chồng lên thanh tiêu đề ngay cả khi pet chưa né kịp. Dùng vùng dự phòng khi không xác định được nút trên thanh tiêu đề tùy biến. Kiểm tra riêng trình duyệt có tab.
7. Kéo pet thủ công hủy bám ngay. Mất bệ hoặc đổi trạng thái sống phải dọn cả đích nhảy và vùng giữ chỗ. Không ghi đè luồng tháp Mochi, đồ chơi, chăm sóc và ngủ đang hoạt động.

## Đợt 2 — Cử chỉ trên mép

WIN-06 và phần né chủ động của WIN-05. Khi cửa sổ đứng yên, chọn một cử chỉ ngắn mỗi lượt đậu, có thời gian nghỉ. Ví dụ Mèo ngồi nhìn xuống, Rái cá nằm nghỉ, Chim nghiêng đầu. Tận dụng seated, idle, landing. Tách cử chỉ khỏi hành vi ngủ thật. Chỉ né khi con trỏ tới từ ngoài thân pet, có ngưỡng vào và ra khác nhau để tránh chạy qua lại. Với bộ chỉ có ảnh shared, dùng dáng đứng nếu chưa có hình phù hợp.

## Đợt 3 — Leo cạnh và chọn đường

WIN-07. Thử kéo thả vào cạnh bên còn trống để leo tới góc bằng climb_a và climb_b. Chỉ nhận nếu đủ chỗ dọc đường và trên đỉnh. Mở rộng FindReachableWindowFrom để chấm điểm theo khoảng nhảy, chênh cao và khoảng đáp trống. Giữ một đích mỗi lần, kiểm tra lại khi cất bước và tiếp đất. Loài bay dùng fly_up và fly_down. Nếu đích biến mất giữa đường, chuyển sang rơi hoặc bay theo khả năng. Chưa cần tìm đường qua cả desktop.

## Cách kiểm chứng trước phát hành

- Core với đồng hồ giả và chuỗi mẫu cố định. Kéo chậm hai trục, đổi kích thước từng cạnh, hai bệ trùng tọa độ, che một phần/toàn phần, mất đích giữa cú nhảy, hai pet tranh chỗ, đóng cửa sổ khi đang leo. Lặp cùng quỹ đạo ở 30/60/120 FPS. Không cộng lặp độ dời khi tái sử dụng mẫu.
- Giữ các test hiện tại về kéo hụt chân gây đau, đóng cửa sổ, nhảy vòng cung, không dịch chuyển tức thời và lưu cài đặt. Chạy toàn bộ DesktopPet.Tests và build WPF Release sau mỗi đợt.
- Thử tay với Explorer, trình duyệt và Notepad ở 100%, 125%, 150% DPI. Kéo, Snap, Alt+Tab, thu nhỏ, khôi phục, toàn màn hình. Xác nhận nút đóng và tab nhận click đầu tiên, không giật focus. Kiểm tra cả pet bay, pet đi bộ, đồ shared, đồ đủ dáng và tháp Mochi.
- Đo cùng máy trước và sau với 1/5/15 pet và 10 cửa sổ trong 60 giây. Mục tiêu đề xuất ở 60 FPS là thời gian xử lý khung p95 tăng tối đa 1 ms, chân lệch tối đa 4 DIP sau khi cửa sổ dừng 100 ms. Nếu trượt, đo riêng chi phí quét và nội suy trước khi đổi cơ chế.
- Chỉ mở rộng sau khi đợt 1 vượt kiểm tra bám đúng cửa sổ, nhả đúng lúc và thao tác chuột.

## Đợt 4 — Chuyển động theo loài (WIN-09)

Dùng WindowGesture và các dáng Studio có sẵn. Mèo leo nhanh, Cún chạy nhanh, Thỏ và Ếch bật cao, Rồng bay theo vòng cung, Chim cánh cụt trượt, Slime co giãn. Khi nghỉ, Cú mèo và Chim nghiêng đầu, Rái cá nằm đung đưa, Gấu trúc và Capybara nghỉ lâu hơn. Các loài có thể dùng chung dáng với góc nghiêng khác nhau. Không bổ sung PNG vào ứng dụng trong đợt này.

## Đợt 5 — Chơi theo nhóm (WIN-10)

FreeLedges trừ vị trí dự kiến của bạn cùng bệ và các chỗ đáp đã giữ. Khi bạn đứng chắn đường, kiểm tra lại tầm nhảy tại điểm cất chân. Dùng trạng thái theo từng bé, không lưu quan hệ đuổi theo vào tệp dữ liệu. Kiểm tra khoảng trống phía trên trước khi xếp tháp và trong lúc cửa sổ di chuyển.

## Điều chỉnh sau triển khai

Khi pet tương tác, lấy mẫu sau ít nhất 32 ms, lúc nghỉ sau 320 ms. Cập nhật điểm chân theo chênh lệch giữa hai mẫu và giảm dần góc nghiêng trong 0,28 giây. Chưa nội suy tọa độ giữa các mẫu. Khi bệ đích đổi hình học trong lúc nhảy hoặc leo, hủy đích. Cắt vùng hình ảnh lấn qua thanh tiêu đề hoặc cạnh đang leo. Tương tác cửa sổ luôn hoạt động, kể cả khi tệp lưu cũ có windowPerchingEnabled bằng false.
