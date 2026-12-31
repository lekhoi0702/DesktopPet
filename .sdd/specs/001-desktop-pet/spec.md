# SPEC — 001-desktop-pet: Ứng dụng Nuôi Thú Ảo Trên Desktop Windows

- **Feature ID:** 001-desktop-pet
- **Giai đoạn:** Step 02 — CLARIFY (Bản đặc tả đã làm rõ, chờ User xác nhận)
- **Phiên bản:** 1.1 (Cập nhật `CR-001`: Chuyển phong cách đồ họa sang 2D Vector / Cartoon dễ thương)
- **Ngày cập nhật:** 29/12/2026
- **Trạng thái:** APPROVED (CR-001)

---

## 1. Mục tiêu (Objective)

Xây dựng một ứng dụng desktop chạy trên nền màn hình (desktop) Windows cho phép người dùng nuôi **nhiều thú ảo 2D Vector / Cartoon dễ thương cùng lúc**, cho pet ăn, chữa bệnh khi ốm, theo dõi pet lớn lên qua 4 giai đoạn theo EXP và tương tác giải trí trực tiếp trên desktop (vuốt ve, kéo thả, tương tác giữa các pet, bong bóng thoại và mini-game ném bóng).

---

## 2. Vấn đề cần giải quyết (Problem Statement)

Người dùng máy tính Windows làm việc hoặc học tập lâu trước màn hình có nhu cầu giải trí nhẹ nhàng, có cảm giác đồng hành và chăm sóc thú ảo phong cách cổ điển (Tamagotchi / Shimeji) ngay trên desktop mà không phải mở game nặng hay gián đoạn công việc.

---

## 3. Đối tượng sử dụng (Target Users)

- Người dùng cá nhân sử dụng máy tính chạy hệ điều hành Windows (Windows 10/11 64-bit).
- Yêu thích phong cách 2D Pixel Art và mô hình nuôi thú ảo có tính thực tế (chăm sóc đều đặn, pet phát triển và có rủi ro ốm/chết nếu bỏ quên).

---

## 4. Phạm vi chức năng (Scope)

### 4.1. In Scope (Trong phạm vi)

1. **Hiển thị 2D Vector / Cartoon dễ thương trên desktop Windows:**
   - Cửa sổ nền trong suốt, click xuyên qua vùng trống (click-through), không cướp focus bàn phím.
   - Chuyển đổi linh hoạt chế độ **Always-on-top** (mặc định bật) và **Nền dưới** (dưới các cửa sổ ứng dụng khác).
   - Biểu tượng **System Tray** và tùy chọn **Khởi động cùng Windows**.
2. **Nuôi nhiều pet cùng lúc:**
   - Nhận nuôi không giới hạn cứng số lượng pet (cảnh báo hiệu năng khi số pet đang hiển thị trên desktop `> 5`).
   - Đặt tên cho từng pet (1–24 ký tự) và chọn từ **10 loài Cartoon Vector Mochi dễ thương** *(Cập nhật CR-013)*: **Mèo (`cat`)**, **Cún (`dog`)**, **Slime (`slime`)**, **Chim (`bird`)**, **Thỏ (`bunny`)**, **Cáo (`fox`)**, **Rồng con (`dragon`)**, **Gấu trúc (`panda`)**, **Capybara (`capybara`)**, **Cánh cụt (`penguin`)**.
   - Lưu trữ cục bộ và mô phỏng suy giảm chỉ số theo **thời gian thực ngay cả khi tắt ứng dụng** (không có ngưỡng đệm).
3. **Hệ thống chỉ số thực tế & Chăm sóc (Cho ăn, Chữa bệnh, Sổ kỷ niệm):**
   - Quản lý các chỉ số: **Độ no (`satiety`)**, **Vui vẻ (`happiness`)**, **Sức khỏe (`health`)**, **EXP (`exp`)**, trạng thái **Ốm (`isSick`)** và **Sống/Chết (`isAlive`)**.
   - 4 loại thức ăn miễn phí (khác biệt về No / Vui vẻ / EXP) + 1 loại Thuốc chữa ốm miễn phí.
   - Xử lý khi pet chết: hiển thị trạng thái đã chết trên desktop, lưu vào **Sổ kỷ niệm (Memorial)** và cho phép dọn khỏi desktop.
4. **Pet lớn lên qua 4 giai đoạn:**
   - `EGG` (Trứng) → `BABY` (Bé) → `TEEN` (Thiếu niên) → `ADULT` (Trưởng thành) dựa trên điểm `EXP`, không tự tụt giai đoạn.
   - Mỗi loài và mỗi giai đoạn có ngoại hình/kích thước Pixel Art phân biệt rõ ràng.
5. **Tương tác & Mini-game trên desktop:**
   - Click / vuốt ve pet (ấp trứng khi là `EGG`, hiện tim và tăng Vui vẻ/EXP khi đã nở).
   - Kéo thả pet tự do trên desktop (có phản ứng khi nhấc/thả và rơi về mép trên Taskbar).
   - Tự đi lại dọc mép Taskbar và tương tác nhẹ giữa các pet khi đi gần nhau.
   - Bong bóng thoại ngắn & biểu cảm pixel theo sự kiện/trạng thái.
   - Mini-game **Ném bóng** ngay trên desktop cho pet chạy bắt.

### 4.2. Out of Scope (Ngoài phạm vi)

- Hỗ trợ hệ điều hành khác ngoài Windows (macOS, Linux, Mobile).
- Hiệu ứng âm thanh / nhạc nền (Sound Effects / Audio).
- Hệ thống tiền tệ ảo, cửa hàng mua bán, giao dịch tiền thật.
- Tính năng trực tuyến (multiplayer, mạng xã hội, cloud sync, bảng xếp hạng).
- Tích hợp AI chatbot / trợ lý ảo.
- Chỉnh sửa hoặc import sprite tùy chỉnh từ người dùng ở phiên bản đầu.

---

## 5. User Stories

| ID | Vai trò | Mong muốn | Giá trị mang lại | Mức độ |
| --- | --- | --- | --- | --- |
| **US-001** | Người dùng Windows | Thấy các pet 2D Pixel Art sinh hoạt trực tiếp trên desktop mà không cản trở thao tác chuột/phím ở ứng dụng khác | Giải trí liền mạch trong lúc làm việc | Bắt buộc |
| **US-002** | Người dùng Windows | Nhận nuôi nhiều pet với tên và loài khác nhau, xem chi tiết chỉ số từng pet | Cá nhân hóa đàn thú ảo theo sở thích | Bắt buộc |
| **US-003** | Người dùng Windows | Cho pet ăn từ nhiều loại thức ăn và chữa bệnh khi pet bị ốm | Duy trì sức khỏe, tâm trạng và giúp pet lớn lên | Bắt buộc |
| **US-004** | Người dùng Windows | Chứng kiến pet lớn qua 4 giai đoạn (Trứng → Bé → Thiếu niên → Trưởng thành) nhờ tích lũy EXP | Có cảm giác gắn bó và thành quả chăm sóc | Bắt buộc |
| **US-005** | Người dùng Windows | Tương tác đa dạng với pet (vuốt ve, kéo thả, xem pet đi lại & giao tiếp nhau, đọc bong bóng thoại, ném bóng) | Tăng tính sống động và thư giãn tức thì | Bắt buộc |
| **US-006** | Người dùng Windows | Chịu trách nhiệm chăm sóc thật vì chỉ số vẫn giảm theo thời gian thực khi tắt app và pet có thể ốm/chết; lưu kỷ niệm nếu pet mất | Tạo chiều sâu giống Tamagotchi cổ điển | Bắt buộc |
| **US-007** | Người dùng Windows | Điều khiển nhanh qua System Tray (ẩn/hiện, bật/tắt Always-on-top, bật/tắt khởi động cùng Windows, thoát an toàn) | Kiểm soát hoàn toàn không gian làm việc | Bắt buộc |

---

## 6. Functional Requirements (Yêu cầu chức năng — Toàn bộ là MUST)

| ID | Tên yêu cầu | Mô tả chi tiết | Liên kết |
| --- | --- | --- | --- |
| **FR-001** | Hiển thị nền trong suốt & chế độ lớp cửa sổ | Hiển thị toàn bộ pet 2D Vector / Cartoon dễ thương trên cửa sổ trong suốt không khung bao phủ vùng làm việc desktop Windows; vùng không có pet/bóng/UI phải cho phép click xuyên qua (click-through). Hỗ trợ chuyển đổi giữa `Always-on-top` (mặc định bật) và `Nền dưới` (nằm dưới cửa sổ ứng dụng khác). | US-001, US-007 |
| **FR-002** | Nhận nuôi, quản lý & xóa nhiều pet *(Cập nhật CR-012)* | Cho phép nhận nuôi pet mới với tên (1–24 ký tự, đã trim, không rỗng) và loài thuộc `{cat, dog, slime, bird}` (khởi tạo trực tiếp giai đoạn `BABY`). Không giới hạn cứng số lượng pet; khi số pet đang hiển thị trên desktop `> 5`, hiển thị cảnh báo hiệu năng rõ ràng trước/khi nhận nuôi thêm nhưng vẫn cho phép người dùng xác nhận tiếp tục. Cho phép **xóa pet khỏi desktop** từ menu chuột phải trên pet (có hộp thoại xác nhận trước khi xóa và tự lưu ngay). | US-002 |
| **FR-003** | Hệ thống chỉ số thực tế & vòng đời sức khỏe | Mỗi pet duy trì: `satiety` (0–100), `happiness` (0–100), `health` (0–100), `exp` (≥ 0), `isSick` (boolean), `isAlive` (boolean). Khi pet đã nở (`stage ≠ EGG`) và còn sống (`isAlive = true`), các chỉ số cập nhật theo thời gian thực dựa trên các quy tắc `BR-001` → `BR-005`. | US-002, US-006 |
| **FR-004** | Cho pet ăn (4 loại thức ăn miễn phí) | Người dùng chọn một pet và chọn 1 trong 4 loại thức ăn miễn phí (`kibble`, `rice_ball`, `fish_treat`, `sweet_cake`). Nếu thỏa `BR-006`, pet phát hoạt ảnh ăn, hiện bong bóng phản hồi và cập nhật `satiety`, `happiness`, `exp` theo bảng giá trị quy định. | US-003 |
| **FR-005** | Chữa bệnh khi pet ốm | Người dùng dùng hành động **Chữa bệnh (`medicine`)** miễn phí lên pet đang sống và bị ốm (`isSick = true`). Pet khỏi bệnh (`isSick = false`), hồi `+25 health` (tối đa `100`), nhận `+5 exp` và hiển thị phản hồi trực quan. Nếu pet không ốm, thông báo "Đang khỏe mạnh!" và không đổi chỉ số. | US-003 |
| **FR-006** | Tiến hóa 4 giai đoạn theo EXP | Pet chuyển giai đoạn 1 chiều theo ngưỡng EXP (`BR-007`): `EGG` (`0–29`) → `BABY` (`30–149`) → `TEEN` (`150–399`) → `ADULT` (`≥ 400`). Khi chuyển giai đoạn, pet hiển thị hiệu ứng/bong bóng chúc mừng và đổi sang bộ sprite Pixel Art tương ứng với loài và giai đoạn mới. | US-004 |
| **FR-007** | Tương tác Click / Vuốt ve | Khi người dùng click/vuốt ve pet: (a) nếu `EGG`: trứng rung, `+10 exp` (cooldown 2 giây); (b) nếu đã nở & còn sống: hiện hiệu ứng tim pixel, `+10 happiness`, `+5 exp` (cooldown cộng chỉ số 5 giây, hiệu ứng vui vẫn phát); (c) nếu đã chết: hiện thông báo trạng thái đã mất và tùy chọn đưa vào Sổ kỷ niệm. | US-005 |
| **FR-008** | Kéo thả pet (Drag & Drop) & Hoạt ảnh ngã đau *(Cập nhật CR-005)* | Người dùng nhấn giữ chuột trái và kéo pet tới vị trí bất kỳ trong vùng làm việc màn hình Windows. Khi đang kéo, pet chuyển trạng thái `DRAGGED`; khi thả chuột từ trên cao (`≥ 40px` so với mặt sàn), pet rơi theo trọng lực xuống mép trên Taskbar, kích hoạt **hoạt ảnh ngã đau (`HURT`)** (bẹp người, mắt nhắm đau `> <`, cục u & sao xoay trên đầu, khói bụi tiếp đất kèm bong bóng `"Ui da!"` trong `1.6 giây`) rồi hồi phục sinh hoạt bình thường; luôn giữ trong biên màn hình hợp lệ (`BR-010`). | US-005 |
| **FR-009** | Hành vi tự động đa hướng & tương tác giữa các pet *(Cập nhật CR-004)* | Pet đã nở và còn sống tự sinh hoạt theo 3 góc nhìn đồng nhất dáng chibi (`Front` chính diện, `ThreeQuarterFront` chéo 3/4 trái/phải, `Back` quay lưng — không dùng góc ngang hông `Side` để giữ đúng nhận diện nhân vật) và di chuyển linh hoạt theo 2 chiều trên không gian desktop (ngang, dọc, chéo, dừng nhìn người dùng, ngồi/ngủ), với kích thước hiển thị lớn rõ ràng theo từng giai đoạn (`84 / 104 / 124 / 148 px`). Khi 2 pet còn sống đi vào khoảng cách `≤ 72px` và hết cooldown (`30 giây` cho cặp đó), cả hai dừng ngắn, quay về phía nhau, phát biểu cảm/bong bóng chào nhau và mỗi pet nhận `+3 happiness`. | US-005 |
| **FR-010** | Bong bóng thoại ngắn & biểu cảm Pixel | Hiển thị bong bóng thoại ngắn (tự ẩn sau 2–4 giây) và biểu tượng cảm xúc Pixel Art phía trên pet khi xảy ra sự kiện: đói (`satiety ≤ 25`), ốm (`isSick = true`), vừa ăn, từ chối ăn khi no, vừa chữa bệnh, vừa lớn lên, tương tác với pet khác, hoặc thắng mini-game. | US-005 |
| **FR-011** | Mini-game Ném bóng trên desktop | Người dùng kích hoạt **Ném bóng** từ menu pet hoặc System Tray. Một quả bóng pixel xuất hiện với chuyển động nảy theo vật lý đơn giản trong vùng desktop phía trên Taskbar. Các pet đã nở, còn sống và không ốm sẽ chạy đuổi theo bóng; pet đầu tiên chạm bóng bắt được bóng, hiện ăn mừng và nhận `+15 happiness`, `+12 exp` (cooldown thưởng 15 giây). Người dùng có thể kết thúc hoặc ném lượt mới. | US-005 |
| **FR-012** | Xử lý pet chết & Sổ kỷ niệm (Memorial) | Khi `health` về `0`, pet chuyển sang `isAlive = false`, ghi nhận `diedAt` và hiển thị sprite bia mộ/linh hồn pixel trên desktop. Người dùng có thể chọn **Đưa vào Sổ kỷ niệm** để dọn khỏi desktop và lưu bản ghi (tên, loài, giai đoạn cao nhất đạt được, ngày nhận nuôi, ngày mất) vào danh sách Sổ kỷ niệm để xem lại. | US-006 |
| **FR-013** | Lưu trữ cục bộ & Mô phỏng thời gian thực offline | Lưu toàn bộ danh sách pet, Sổ kỷ niệm và cài đặt ứng dụng ra file cục bộ (định kỳ và trước khi thoát). Khi mở lại ứng dụng, tính `elapsed = now - lastUpdatedAt` và mô phỏng chính xác suy giảm/hồi phục/ốm/chết theo thời gian thực không có ngưỡng đệm (`BR-009`). | US-006 |
| **FR-014** | System Tray, Bảng quản lý & Khởi động cùng Windows | Cung cấp biểu tượng **System Tray** với menu: Ẩn/Hiện pet trên desktop, Mở bảng Quản lý Pet (xem chỉ số tất cả pet, nhận nuôi mới, xem Sổ kỷ niệm), Ném bóng, Bật/Tắt Always-on-top, Bật/Tắt Khởi động cùng Windows, Thoát ứng dụng an toàn. | US-007 |

| **FR-015** | Ngôi nhà cho Pet trên Desktop *(Bổ sung CR-006)* | Hiển thị ngôi nhà 2D Vector Cartoon ấm cúng trên desktop (kéo thả đổi vị trí tự do, ẩn/hiện qua chuột phải hoặc System Tray, lưu vị trí). Kéo thả pet vào nhà hoặc chọn "Về nhà nghỉ ngơi" đưa pet vào trong nhà (đèn cửa sổ & cửa nhà sáng vàng ấm, ống khói bốc khói, tốc độ giảm Vui vẻ chậm còn 1/2 và hồi Sức khỏe nhanh gấp đôi `+4/h` khi `No ≥ 40` & không ốm). Click vào nhà hoặc chọn "Gọi pet ra chơi" đưa pet ra ngoài. | US-001, US-005 |
| **FR-016** | Khay đồ ăn cho Pet trên Desktop *(Bổ sung CR-008)* & Bỏ qua bước ấp trứng *(CR-009)* | Hiển thị khay đồ ăn gốm pastel 2D Vector trên desktop (chứa tối đa `3` phần, hiển thị đúng món ăn bên trong trong 4 món miễn phí, kéo thả đổi vị trí, click trái để đổ đầy/đổi món, chuột phải để chọn món/dọn sạch/ẩn khay). Khi khay có đồ ăn, pet đói (`No ≤ 75`) tự động chạy lại ăn và giảm 1 phần; kéo thả pet vào khay cho ăn ngay. Khi nhận nuôi/thả mới, pet khởi tạo trực tiếp ở giai đoạn **`Baby` (`30 EXP`)** bỏ qua bước ấp trứng (`CR-009`). | US-002, US-003, US-005 |

### 6.2. Yêu cầu phi chức năng — Liên kết NFR-001..006

| ID | Nhóm | Mô tả định lượng / kiểm chứng được | Mức độ |
| --- | --- | --- | --- |
| **NFR-001** | Nền tảng | Chạy ổn định trên Windows 10 và Windows 11 (64-bit). | Bắt buộc |
| **NFR-002** | Hiệu năng | Với `≤ 5` pet hoạt động đồng thời ở trạng thái bình thường, mức sử dụng CPU trung bình `≤ 5%` trên máy Windows phổ thông và hoạt ảnh duy trì mượt (`≥ 30 FPS`, khuyến nghị `60 FPS` cho vật lý di chuyển/bóng). | Bắt buộc |
| **NFR-003** | Không xâm lấn | Vùng nền trong suốt cho phép click xuyên qua 100%; ứng dụng không tự cướp focus bàn phím khi pet di chuyển, hiện bong bóng hay đổi trạng thái. | Bắt buộc |
| **NFR-004** | Chất lượng hiển thị 2D Vector / Cartoon | Toàn bộ nhân vật, biểu cảm và vật phẩm được dựng bằng đồ họa vector 2D mượt mà, nét viền cartoon dễ thương, khử răng cưa chuẩn và sắc nét tuyệt đối ở mọi mức Windows DPI scaling (`100%`, `125%`, `150%`, `200%`). | Bắt buộc |
| **NFR-005** | Toàn vẹn dữ liệu | Ghi file lưu trữ theo cơ chế an toàn (ghi file tạm rồi đổi tên / atomic write) để tránh hỏng dữ liệu; tự động phục hồi an toàn nếu file bị thiếu hoặc lỗi JSON. | Bắt buộc |
| **NFR-006** | Hoạt động offline & 1 tiến trình | Hoạt động 100% offline không cần Internet; giới hạn chỉ 1 tiến trình ứng dụng chạy đồng thời (single-instance). | Bắt buộc |

---

## 8. Business Rules (Quy tắc nghiệp vụ chi tiết)

| ID | Tên quy tắc | Quy tắc cụ thể |
| --- | --- | --- |
| **BR-001** | Giới hạn biên chỉ số | `satiety`, `happiness`, `health` luôn bị kẹp (clamp) trong đoạn `[0, 100]`; `exp` luôn `≥ 0`. |
| **BR-002** | Miễn nhiễm giai đoạn Trứng | Khi `stage === EGG`, pet không bị suy giảm `satiety`, `happiness`, `health` và không thể bị ốm hay chết. |
| **BR-003** | Tốc độ suy giảm theo thời gian thực | Đối với pet đã nở và còn sống: `satiety` giảm `4.0 / giờ`; `happiness` giảm `3.0 / giờ` (nếu `satiety < 20` hoặc `isSick = true` thì giảm thêm `3.0 / giờ`, tổng `6.0 / giờ`). |
| **BR-004** | Quy tắc bị ốm (`isSick`) | Pet đã nở và còn sống chuyển sang `isSick = true` nếu: (a) `satiety === 0` kéo dài liên tục `≥ 6 giờ`, HOẶC (b) `satiety ≤ 10` đồng thời `happiness ≤ 20`. Pet chỉ khỏi ốm khi được dùng Thuốc (`medicine`). |
| **BR-005** | Quy tắc Sức khỏe & Chết | Đối với pet đã nở và còn sống: (a) khi `satiety === 0`: `health` giảm `3.0 / giờ`; (b) khi `isSick === true`: `health` giảm thêm `4.0 / giờ` (cả hai cùng xảy ra: `7.0 / giờ`); (c) khi `isSick === false`, `satiety ≥ 60`, `happiness ≥ 60`: `health` hồi phục `+2.0 / giờ` (tối đa `100`); (d) khi `health ≤ 0`: `health = 0`, `isAlive = false`, ghi nhận `diedAt`. |
| **BR-006** | Quy tắc cho ăn | Chỉ cho ăn khi `isAlive === true`, `stage !== EGG`, `satiety < 100` và đã hết cooldown `3 giây`. Bảng giá trị thức ăn: `kibble` (`+20 No`, `+5 Vui`, `+8 EXP`), `rice_ball` (`+35 No`, `+5 Vui`, `+10 EXP`), `fish_treat` (`+25 No`, `+20 Vui`, `+15 EXP`), `sweet_cake` (`+15 No`, `+30 Vui`, `+12 EXP`). Nếu `isSick === true`, lượng `EXP` từ ăn giảm 50% (làm tròn xuống). |
| **BR-007** | Ngưỡng tiến hóa 4 giai đoạn | `EGG`: `0–29 EXP`; `BABY`: `30–149 EXP` (khi nở từ `EGG` sang `BABY`, khởi tạo `satiety = 80`, `happiness = 80`, `health = 100`, `isSick = false`); `TEEN`: `150–399 EXP`; `ADULT`: `≥ 400 EXP`. Tiến hóa là 1 chiều, không tụt cấp. |
| **BR-008** | Quy tắc tương tác & Mini-game | Vuốt ve `EGG`: `+10 EXP` (cooldown `2 giây`). Vuốt ve pet đã nở còn sống: `+10 happiness`, `+5 EXP` (cooldown `5 giây`). Giao tiếp giữa 2 pet gần nhau (`≤ 72px`): `+3 happiness` mỗi pet (cooldown `30 giây`/cặp). Bắt bóng mini-game (chỉ pet đã nở, còn sống, không ốm): `+15 happiness`, `+12 EXP` (cooldown thưởng `15 giây`/pet). |
| **BR-009** | Mô phỏng thời gian offline không ngưỡng đệm | Khi tính thời gian trôi qua `elapsed = now - lastUpdatedAt`: nếu `elapsed > 0`, mô phỏng theo bước thời gian rời rạc nhỏ (ví dụ mỗi bước `1 phút` ảo) để đảm bảo tính tất định (deterministic) cho mốc `satiety = 0`, mốc `isSick = true` (sau 6 giờ đói = 0) và mốc `diedAt` chính xác. Nếu `elapsed < 0` (đồng hồ bị chỉnh lùi), bỏ qua suy giảm và đặt lại `lastUpdatedAt = now`. |
| **BR-010** | Giới hạn vùng màn hình | Mọi pet và quả bóng mini-game phải luôn nằm hoàn toàn bên trong vùng làm việc hợp lệ (work area — không bị khuất sau Taskbar hoặc văng khỏi màn hình). Khi thay đổi độ phân giải/màn hình, tự động kéo pet về biên hợp lệ gần nhất. |
| **BR-011** | Cảnh báo hiệu năng nhiều pet | Không giới hạn cứng số lượng pet; khi số pet đang hoạt động trên desktop `> 5` (tức nhận nuôi pet thứ 6 trở lên), hệ thống bắt buộc hiển thị cảnh báo hiệu năng rõ ràng trước khi xác nhận nhận nuôi. |

---

## 9. User Flow (Luồng người dùng chính)

1. **Khởi chạy lần đầu *(Cập nhật CR-002 ngày 29/12/2026)*:**
   - Mở ứng dụng → Nếu chưa có pet nào, hệ thống tự động thả ngay một pet đầu tiên (khởi tạo ở giai đoạn `EGG`) trực tiếp xuống desktop Windows phía trên Taskbar **mà không bật cửa sổ chọn/cấu hình gây gián đoạn**.
   - Người dùng có thể chuột phải trực tiếp lên pet hoặc System Tray để thả thêm pet mới (`Mèo / Cún / Slime`) ngay lập tức (hoặc mở Bảng Quản lý khi muốn đổi tên/xem Sổ kỷ niệm/cài đặt).
2. **Ấp nở & Chăm sóc hằng ngày:**
   - Người dùng click/vuốt ve trứng 3 lần (`30 EXP`) → Trứng nở thành `BABY` với hoạt ảnh và bong bóng chúc mừng.
   - Người dùng mở menu nhanh (chuột phải hoặc click nút menu cạnh pet) để xem chỉ số, chọn 1 trong 4 món ăn khi pet đói, hoặc bấm Chữa bệnh nếu pet bị ốm.
3. **Nhận nuôi thêm & Tương tác đàn pet:**
   - Người dùng mở bảng Quản lý Pet từ System Tray → Bấm "Nhận nuôi mới" (nếu đã có `≥ 5` pet trên desktop, hiển thị cảnh báo hiệu năng và yêu cầu xác nhận) → Các pet cùng đi lại dọc Taskbar và tự chào nhau khi đi gần.
   - Người dùng bấm "Ném bóng" → Bóng pixel nảy trên desktop → Các pet khỏe mạnh chạy bắt bóng, tăng Vui vẻ và EXP.
4. **Đóng ứng dụng & Mở lại sau thời gian dài:**
   - Khi đóng app → Lưu toàn bộ trạng thái và mốc `lastUpdatedAt`.
   - Khi mở lại sau `N` giờ/ngày → Chạy mô phỏng offline chính xác → Cập nhật chỉ số; nếu pet bị bỏ quên quá lâu, pet chuyển sang ốm hoặc đã chết (hiển thị bia mộ/linh hồn pixel).
   - Với pet đã chết → Người dùng chọn "Đưa vào Sổ kỷ niệm" để dọn khỏi desktop và lưu vào lịch sử kỷ niệm.
5. **Điều khiển chế độ làm việc:**
   - Chuột phải biểu tượng System Tray → Ẩn/Hiện toàn bộ pet, chuyển Always-on-top ↔ Nền dưới, bật/tắt Khởi động cùng Windows, hoặc Thoát an toàn.

---

## 10. Input và Output

### Input
- Thao tác chuột lên pet và UI quản lý (click, double-click/vuốt ve, kéo thả, chuột phải/menu, chọn thức ăn, chữa bệnh, ném bóng, nhận nuôi, đưa vào Sổ kỷ niệm).
- Thao tác trên System Tray (ẩn/hiện, chuyển chế độ lớp cửa sổ, bật/tắt auto-start, thoát).
- Tên và loài pet khi nhận nuôi mới.
- Thời gian hệ thống (`timestamp`) và kích thước vùng làm việc màn hình Windows (`workArea`).
- File dữ liệu lưu trữ cục bộ khi khởi chạy.

### Output
- Hiển thị trực quan 2D Pixel Art của các pet, hiệu ứng tim/ăn/chữa bệnh/tiến hóa, bong bóng thoại và bóng mini-game trên desktop Windows.
- Bảng Quản lý Pet (chỉ số, trạng thái sống/ốm/giai đoạn) và Sổ kỷ niệm (Memorial).
- Cảnh báo hiệu năng khi nuôi `> 5` pet.
- File lưu trữ trạng thái cục bộ và thiết lập Auto-start của Windows (khi người dùng bật).

---

## 11. Điều kiện và ràng buộc (Conditions & Constraints)

- **Hệ điều hành:** Windows 10/11 64-bit.
- **Tài sản đồ họa:** Toàn bộ sprite 2D Pixel Art phải tự đóng gói nội bộ (offline), hỗ trợ đủ 3 loài × 4 giai đoạn + trạng thái hành vi (idle, walk, eat, happy, dragged, sick, dead) + 4 loại thức ăn + thuốc + quả bóng.
- **Chưa áp đặt tech stack ở Step 02:** Lựa chọn công nghệ cụ thể (ví dụ: Electron / Tauri / WPF / WinUI / C# / Rust...) sẽ được khảo sát, so sánh ưu/nhược điểm và chốt cùng User tại **Step 03 — PLAN**.

---

## 12. Các trường hợp ngoại lệ (Exceptions & Edge Cases)

| ID | Tình huống ngoại lệ | Hành vi bắt buộc |
| --- | --- | --- |
| **EX-001** | File dữ liệu lưu bị thiếu hoặc hỏng JSON | Không crash; sao lưu file lỗi (nếu đọc được raw) và khởi tạo trạng thái sạch an toàn, thông báo nhẹ cho người dùng. |
| **EX-002** | Mở ứng dụng lần thứ 2 khi đang chạy | Chặn chạy tiến trình trùng lặp (single-instance) và đưa ứng dụng/bảng quản lý hiện có lên hiển thị. |
| **EX-003** | Thay đổi độ phân giải hoặc tháo màn hình phụ | Tự động đưa toàn bộ pet có tọa độ ngoài vùng hợp lệ về bên trong `workArea` màn hình chính. |
| **EX-004** | Tắt app dài ngày (ví dụ 7 ngày) rồi mở lại | Mô phỏng offline chạy nhanh và tất định, không treo UI; pet có thể chết và ghi nhận đúng mốc `diedAt`, các chỉ số kẹp trong `[0, 100]`. |
| **EX-005** | Spam click cho ăn hoặc vuốt ve liên tục | Cooldown chặn cộng chỉ số/EXP trùng lặp và ngăn lỗi hoạt ảnh. |
| **EX-006** | Đồng hồ hệ thống Windows bị chỉnh lùi (`now < lastUpdatedAt`) | Không cộng ngược chỉ số, bỏ qua suy giảm ở bước này và cập nhật `lastUpdatedAt = now`. |
| **EX-007** | Thực hiện hành động chăm sóc lên pet không hợp lệ (cho trứng ăn, cho pet no 100% ăn, chữa bệnh pet khỏe, chăm sóc pet đã chết) | Từ chối thao tác đúng quy tắc, hiển thị phản hồi rõ ràng và không thay đổi chỉ số trái phép. |
| **EX-008** | Nhập tên pet rỗng, chỉ có khoảng trắng hoặc vượt 24 ký tự | Chặn tạo pet và hiển thị thông báo validation cụ thể. |

---

## 13. Acceptance Criteria (Tiêu chí nghiệm thu — Đo lường & kiểm thử được)

| ID | Liên kết | Tiêu chí nghiệm thu |
| --- | --- | --- |
| **AC-001** | FR-001, NFR-003 | Pet hiển thị nền trong suốt sắc nét Pixel Art trên desktop Windows; click ngoài vùng pet đi xuyên xuống ứng dụng phía dưới; nút chuyển `Always-on-top` ↔ `Nền dưới` đổi đúng thứ tự lớp cửa sổ. |
| **AC-002** | FR-002, BR-011, EX-008 | Tạo được nhiều pet với tên hợp lệ (1–24 ký tự) và 1 trong 3 loài (`cat`, `dog`, `slime`), khởi tạo ở `EGG`. Tên không hợp lệ bị từ chối. Khi tạo pet thứ 6 trở lên, hiển thị cảnh báo hiệu năng trước khi xác nhận và vẫn cho tạo nếu đồng ý. |
| **AC-003** | FR-003, BR-001 → BR-005 | Khi mô phỏng thời gian trôi qua: trứng không giảm chỉ số; pet đã nở giảm `4/h` No và `3/h` Vui (hoặc `6/h` khi đói `<20`/ốm); bị ốm khi thỏa `BR-004`; giảm Sức khỏe và chuyển `isAlive = false` khi `health = 0`; mọi chỉ số luôn nằm trong `[0, 100]`. |
| **AC-004** | FR-004, BR-006, EX-005, EX-007 | Cho ăn từng loại trong 4 thức ăn cộng đúng lượng No/Vui/EXP (giảm 50% EXP nếu đang ốm); bị từ chối khi `satiety = 100`, `stage = EGG`, `isAlive = false`, hoặc trong cooldown 3s. |
| **AC-005** | FR-005, EX-007 | Dùng Thuốc trên pet đang ốm đặt `isSick = false`, cộng `+25 health` (kẹp 100), `+5 exp`; dùng trên pet khỏe không đổi chỉ số và có phản hồi rõ. |
| **AC-006** | FR-006, BR-007 | Pet chuyển đúng giai đoạn tại các mốc `30`, `150`, `400` EXP (`EGG → BABY → TEEN → ADULT`), không bao giờ tụt giai đoạn và cập nhật đúng ngoại hình Pixel Art. |
| **AC-007** | FR-007, FR-008, BR-008, BR-010 | Click/vuốt ve `EGG` cộng `+10 EXP` (cooldown 2s); click/vuốt ve pet đã nở cộng `+10 Vui`, `+5 EXP` (cooldown 5s). Kéo thả chuyển trạng thái `DRAGGED`, thả rơi về mép trên Taskbar và không vượt biên `workArea`. |
| **AC-008** | FR-009, FR-010 | Pet tự di chuyển dọc Taskbar; khi 2 pet còn sống đến gần `≤ 72px` (hết cooldown 30s), cả 2 phát tương tác và mỗi pet tăng `+3 Vui`. Bong bóng thoại hiển thị đúng sự kiện và tự ẩn sau 2–4s. |
| **AC-009** | FR-011, BR-008 | Kích hoạt Ném bóng sinh quả bóng nảy trên desktop; pet đã nở, còn sống, không ốm chạy bắt bóng và nhận `+15 Vui`, `+12 EXP` (cooldown 15s); pet đang ốm/trứng/chết không tham gia bắt bóng. |
| **AC-010** | FR-012 | Khi pet chết (`isAlive = false`), hiển thị bia mộ/linh hồn pixel; thao tác "Đưa vào Sổ kỷ niệm" gỡ pet khỏi desktop và lưu đầy đủ bản ghi trong Sổ kỷ niệm. |
| **AC-011** | FR-013, BR-009, EX-001, EX-004, EX-006 | Đóng và mở lại app khôi phục đúng dữ liệu pet, Sổ kỷ niệm, cài đặt và áp dụng mô phỏng thời gian offline chính xác không ngưỡng đệm; đồng hồ chỉnh lùi không làm sai chỉ số; file hỏng không làm crash app. |
| **AC-012** | FR-014, EX-002 | System Tray thực hiện đầy đủ Ẩn/Hiện, Quản lý Pet, Ném bóng, chuyển Always-on-top, bật/tắt Khởi động cùng Windows, Thoát an toàn (lưu trước khi đóng); mở instance thứ 2 không tạo 2 tiến trình song song. |

---

## 14. Quality Gate

### Quality Gate — Step 01 (SPEC)
- [x] Mục tiêu tính năng đã được xác định.
- [x] Phạm vi (In Scope / Out of Scope) đã được xác định.
- [x] Các yêu cầu chính (US, FR, NFR, BR) đã được ghi nhận.
- [x] Acceptance Criteria sơ bộ đã được xác định.
- [x] Các vấn đề chưa rõ đã được đánh dấu.
- [x] **User đã xác nhận bản Spec để chuyển sang Step 02 — CLARIFY.** (29/12/2026)

### Quality Gate — Step 02 (CLARIFY)
- [x] Không còn yêu cầu nghiệp vụ quan trọng chưa rõ.
- [x] Không còn mâu thuẫn chưa được giải quyết.
- [x] Các trường hợp ngoại lệ quan trọng đã được xác định (`EX-001` → `EX-008`).
- [x] Acceptance Criteria đủ rõ và định lượng để kiểm thử (`AC-001` → `AC-012`).
- [x] Toàn bộ quyết định đã được ghi nhận trong `clarifications.md` và cập nhật vào `spec.md` (v1.0).
- [x] **User đã xác nhận `spec.md` (v1.0) sau khi làm rõ để chuyển sang Step 03 — PLAN.** (29/12/2026)

## CR-024 — Pet trưởng thành mặc đồ và bước chạy
10 loài trưởng thành dùng trang phục đã duyệt, giữ dáng riêng khi đứng, chạy, vui, ngủ, kéo và đau. Giữ nguyên pet nhỏ, nơ thiếu niên và dữ liệu lưu. Tách hai chân, tính pha bước theo quãng đường, tăng nhịp khi chạy, hạ chân khi dừng. Kiểm tra đủ ảnh, chân luân phiên, tốc độ khung hình khác nhau, chuyển hướng và xuất EXE win-x64.

## CR-025 — Xóa tất cả pet từ khay hệ thống
Xóa ngay toàn bộ danh sách, đồng bộ và lưu một lần. Không tự thả mèo sau khi xóa hết. Giữ đồ dùng, cài đặt và hành vi lần đầu mở ứng dụng. Kiểm tra lưu và đọc lại.

## CR-026 — Cành cây bốn mùa
Thay hai góc trên theo mẫu duyệt. Giữ nền trong suốt, xuyên chuột, ẩn riêng khi hover. Tính gió và đèn theo thời gian thực. Kiểm tra ảnh WPF từng mùa, đổi kích thước, tắt hiệu ứng và độ mượt ở các tần số khung hình.

## CR-027 — Chi tiết vật thể rơi
Mỗi mùa có bốn hình minh họa trong suốt. Căn độ lớn và độ tương phản trên nền sáng và tối, kiểm tra hình WPF thật, xoay, phân bố và mờ dần khi gần chuột.

CR-028 — Giảm kích thước còn 12–20 DIP và mật độ 4–8 hình. Đã kiểm tra WPF 1366×768, 1920×1080 và 3840×2160. 98/98 test đạt. Bản win-x64-seasons5.

## CR-029 — Viền đất bốn mùa
Minh họa viền đất sát đáy vùng làm việc theo từng mùa, giữ tỷ lệ hoa lá và khoảng trống cho pet. Kiểm tra WPF trên nhiều tỷ lệ màn hình, xuyên chuột, ẩn khi hover và giữ mật độ vật thể rơi.

## CR-030 — Bước chân, bạn đồng hành, thời tiết và sân chơi
Pet nhỏ và thiếu niên đổi tư thế theo quãng đường. Tính cách bền vững theo ID, bạn bè và phản ứng riêng. Dùng giờ máy cho ngày đêm, thời tiết mô phỏng theo mùa, hiệu ứng thưa có thể tắt. Xích đu, cầu trượt, bập bênh cho hai pet, hỗ trợ tự chơi và nhấp gọi, tùy chọn ẩn. Kiểm tra ngắt tương tác, dữ liệu cũ, WPF và bản phát hành.
