# CLARIFICATIONS — 001-desktop-pet

- **Feature ID:** 001-desktop-pet
- **Giai đoạn:** Step 02 — CLARIFY
- **Phiên bản:** 1.0 (Đã hoàn tất trả lời, chờ User xác nhận Spec v1.0)
- **Ngày cập nhật:** 29/12/2026
- **Trạng thái:** WAITING_FOR_USER

---

## Tổng hợp câu hỏi, câu trả lời và quyết định cuối cùng

### Q1 — Số lượng & Loài Pet (`OQ-001`)
- **Vấn đề:** Nuôi 1 pet hay nhiều pet cùng lúc; có cho chọn loài và đặt tên không?
- **Lý do:** Ảnh hưởng trực tiếp đến mô hình dữ liệu, quản lý nhiều thực thể trên desktop, tài sản đồ họa và hiệu năng.
- **Trả lời của User:** Nuôi nhiều pet cùng lúc trên desktop (kết hợp Q8: không giới hạn cứng số pet, cảnh báo hiệu năng nếu > 5 pet).
- **Quyết định cuối cùng:**
  - Hỗ trợ nuôi **nhiều pet cùng lúc** trên desktop, mỗi pet có tên riêng (1–24 ký tự) và chọn từ **3 loài ban đầu** (`Mèo`, `Cún`, `Slime`).
  - **Không giới hạn cứng** số lượng pet; khi số pet đang hoạt động trên desktop **> 5**, hiển thị cảnh báo hiệu năng (vẫn cho phép tiếp tục).

---

### Q2 — Phong cách hình ảnh (`OQ-002`) *(Cập nhật CR-001 ngày 29/12/2026)*
- **Vấn đề:** Phong cách hiển thị của pet trên desktop.
- **Lý do:** Quyết định định dạng tài sản đồ họa, độ mượt nét vẽ theo DPI Windows và phong cách biểu cảm/hiệu ứng.
- **Trả lời ban đầu:** 2D Pixel Art.
- **Change Request `CR-001` (29/12/2026):** User yêu cầu *"vẽ lại bằng style khác: 2D vector, cartoon dễ thương đi"*.
- **Quyết định cuối cùng (hiện hành):**
  - Toàn bộ nhân vật, biểu cảm, thức ăn, thuốc, bóng mini-game và trạng thái bia mộ sử dụng phong cách **2D Vector / Cartoon dễ thương** (đường cong vector mượt mà, viền cartoon mềm mại, phối màu tươi sáng, sắc nét ở mọi mức DPI).

---

### Q3 — Cơ chế pet lớn lên & các giai đoạn phát triển (`OQ-003`)
- **Vấn đề:** Số giai đoạn phát triển và điều kiện để pet lớn lên.
- **Lý do:** Xác định vòng lặp gameplay cốt lõi và ngưỡng chuyển giai đoạn có thể kiểm thử.
- **Trả lời của User:** 4 giai đoạn (Trứng → Bé → Thiếu niên → Trưởng thành), lớn bằng EXP từ cho ăn & tương tác.
- **Quyết định cuối cùng:**
  - 4 giai đoạn phát triển 1 chiều (không tụt cấp): `EGG` (0–29 EXP) → `BABY` (30–149 EXP) → `TEEN` (150–399 EXP) → `ADULT` (≥ 400 EXP).
  - Giai đoạn `EGG` nở bằng tương tác ấp/vuốt ve (`+10 EXP`/lần, 3 lần nở thành `BABY`); các giai đoạn sau tích lũy EXP từ cho ăn, vuốt ve, chữa bệnh và mini-game ném bóng.

---

### Q4 — Bộ chỉ số & Chế độ thực tế (`OQ-004`, `OQ-005`)
- **Vấn đề:** Bộ chỉ số sống của pet và hành vi khi bị bỏ quên lâu ngày.
- **Lý do:** Quyết định mô hình trạng thái sống, cơ chế ốm/chết và các quy tắc kiểm thử.
- **Trả lời của User:** Chế độ thực tế (có Sức khỏe, có thể bị ốm/chết nếu bỏ quên lâu ngày).
- **Quyết định cuối cùng:**
  - Theo dõi 4 chỉ số cho mỗi pet: `Satiety` (Độ no: 0–100), `Happiness` (Vui vẻ: 0–100), `Health` (Sức khỏe: 0–100), `EXP` (≥ 0), cùng trạng thái `isSick` và `isAlive`.
  - Trứng (`EGG`) không bị suy giảm chỉ số và không thể bị ốm/chết trước khi nở.
  - Pet đã nở khi bị bỏ quên sẽ giảm Độ no, Vui vẻ → bị ốm (`isSick = true`) → giảm Sức khỏe → chết (`isAlive = false`) khi `Health = 0`.

---

### Q5 — Cơ chế cho ăn & Chữa bệnh (`OQ-006`)
- **Vấn đề:** Cách cho pet ăn và xử lý khi pet bị ốm.
- **Lý do:** Xác định danh mục vật phẩm chăm sóc và có cần hệ thống kinh tế xu hay không.
- **Trả lời của User:** 3–4 loại thức ăn miễn phí + thuốc chữa ốm (không cần cày xu, không ăn khi no 100%).
- **Quyết định cuối cùng:**
  - Cung cấp **4 loại thức ăn miễn phí** (`Hạt cơ bản`, `Cơm nắm`, `Món đặc biệt`, `Bánh ngọt`) với mức tăng No / Vui vẻ / EXP khác nhau, và **1 loại Thuốc chữa ốm** miễn phí.
  - Không có hệ thống tiền tệ / cửa hàng xu.
  - Từ chối cho ăn khi `Satiety >= 100`, khi pet đang ở giai đoạn `EGG`, hoặc khi pet đã chết; áp dụng cooldown cho ăn `3 giây`.

---

### Q6 — Các kiểu tương tác & Âm thanh (`OQ-007`, `OQ-008`)
- **Vấn đề:** Danh sách tương tác hỗ trợ và yêu cầu về hiệu ứng âm thanh.
- **Lý do:** Chốt phạm vi tương tác bắt buộc và loại trừ rõ tính năng không cần thiết.
- **Trả lời của User:** Chọn 5 tương tác:
  1. Click / vuốt ve pet (hiện tim, tăng Vui vẻ & EXP).
  2. Kéo thả pet tự do trên desktop (có phản ứng khi nhấc/thả).
  3. Tự đi lại dọc Taskbar và tương tác nhẹ giữa các pet khi đi gần nhau.
  4. Bong bóng thoại ngắn & biểu cảm pixel (báo đói, ốm, chào, mừng lớn).
  5. Mini-game nhẹ trên desktop (ném bóng cho pet chạy bắt).
  - **Không chọn** hiệu ứng âm thanh.
- **Quyết định cuối cùng:**
  - Triển khai đầy đủ 5 nhóm tương tác trên trong In Scope.
  - **Âm thanh (Sound Effects / Audio)** được đưa vào **Out of Scope** của phiên bản này.

---

### Q7 — Hiển thị Windows & Tiện ích hệ thống (`OQ-009`, `OQ-010`)
- **Vấn đề:** Chế độ chồng lớp cửa sổ trên Windows và tích hợp hệ thống.
- **Lý do:** Xác định hành vi cửa sổ hệ điều hành, System Tray và trải nghiệm chạy nền.
- **Trả lời của User:** Cho chuyển đổi Always-on-top / Nền dưới + System Tray (ẩn/hiện/thoát) + Khởi động cùng Windows.
- **Quyết định cuối cùng:**
  - Hỗ trợ chuyển đổi linh hoạt giữa **Always-on-top** (mặc định bật) và **Nền dưới** (dưới các cửa sổ ứng dụng khác).
  - Tích hợp **System Tray** với đầy đủ thao tác nhanh (Ẩn/Hiện pet, Quản lý Pet / Sổ kỷ niệm, Ném bóng, chuyển Always-on-top, bật/tắt Khởi động cùng Windows, Thoát an toàn).

---

### Q8 — Thời gian offline & Xử lý khi pet chết (Bổ sung từ Q1 & Q4)
- **Vấn đề:** Giới hạn nhiều pet, cách tính thời gian khi tắt app và cách xử lý khi pet chết.
- **Lý do:** Loại bỏ mọi mơ hồ cho logic mô phỏng thời gian thực và vòng đời pet.
- **Trả lời của User:** Không giới hạn cứng số pet (cảnh báo hiệu năng nếu > 5); tắt app vẫn tính thời gian thực không có ngưỡng đệm (có thể chết khi offline lâu).
- **Quyết định cuối cùng:**
  - Khi mở lại ứng dụng, hệ thống mô phỏng chính xác theo **thời gian thực đã trôi qua** (`elapsed = now - lastUpdatedAt`) không có ngưỡng đệm bảo vệ; pet có thể bị ốm hoặc chết trong lúc ứng dụng đóng.
  - Nếu đồng hồ hệ thống bị chỉnh lùi (`elapsed < 0`), bỏ qua bước suy giảm và chuẩn hóa lại mốc thời gian để không làm lỗi dữ liệu.
  - Khi pet chết: hiển thị biểu tượng đã chết (bia mộ/linh hồn pixel) trên desktop; người dùng có thể đưa vào **Sổ kỷ niệm (Memorial)** để dọn khỏi desktop và nhận nuôi pet mới bất kỳ lúc nào.

---

## Trạng thái làm rõ

- Toàn bộ `OQ-001` → `OQ-010` và các điểm phát sinh từ chế độ nhiều pet / chế độ thực tế đã được làm rõ.
- Tất cả quyết định đã được cập nhật vào `spec.md` (v1.0).
- **Chờ User xác nhận `spec.md` (v1.0) để hoàn thành Quality Gate Step 02 — CLARIFY và chuyển sang Step 03 — PLAN.**
