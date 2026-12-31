# SDD Status — 001-desktop-pet

- **Feature:** `001-desktop-pet` — Ứng dụng Nuôi Thú Ảo Trên Desktop Windows
- **Updated:** 30/12/2026

## Workflow State

- `CURRENT_PHASE`: `09-CONVERSE`
- `EXECUTION_MODE`: `AUTONOMOUS`
- `WORKFLOW_STATUS`: `COMPLETED`

## Approval & Gate Flags

- `SPEC_APPROVED`: `TRUE`
- `CLARIFY_APPROVED`: `TRUE`
- `PLAN_APPROVED`: `TRUE`
- `ANALYSIS_APPROVED`: `TRUE`
- `TASKS_COMPLETED`: `TRUE`
- `CHECKLIST_PASSED`: `TRUE`
- `TEST_APPROVED`: `TRUE`
- `TEST_LOCKED`: `TRUE`
- `IMPLEMENTATION_COMPLETED`: `TRUE`
- `BUILD_PASSED`: `TRUE`
- `TEST_PASSED`: `TRUE`
- `CONVERSE_PASSED`: `TRUE`
- `FEATURE_COMPLETED`: `TRUE`

## Artifacts

| Phase | Artifact | Version | Status |
| --- | --- | --- | --- |
| 01-SPEC | `spec.md` | 1.0 | APPROVED (Updated in Clarify) |
| 02-CLARIFY | `clarifications.md` | 1.0 | APPROVED |
| 03-PLAN | `plan.md`, `data-model.md` | 1.0 | APPROVED |
| 04-ANALYZE | `analysis.md` | 1.0 | APPROVED |
| 05-TASKS | `tasks.md` | 1.0 | COMPLETED |
| 06-CHECKLIST | `checklist.md` | 1.0 | PASSED |
| 07-TEST | `test.md`, `test-lock.md` | 1.0 | LOCKED |
| 08-IMPLEMENT | Source Code (`DesktopPet.Core`, `DesktopPet.App`) | 1.0 | COMPLETED |
| 09-CONVERSE | `converse.md` | 1.0 | PASSED |

## History

- `29/12/2026`: Khởi tạo feature `001-desktop-pet`, hoàn thành bản nháp `spec.md` (v0.1), chờ User xác nhận Quality Gate Step 01 để chuyển sang Step 02 — CLARIFY.
- `29/12/2026`: User xác nhận Step 01 — SPEC (`SPEC_APPROVED = TRUE`). Chuyển sang Step 02 — CLARIFY, tạo `clarifications.md` (v0.1) để làm rõ `OQ-001` → `OQ-010`.
- `29/12/2026`: User trả lời đầy đủ Q1–Q8. Hoàn thiện `clarifications.md` (v1.0) và cập nhật `spec.md` (v1.0) với Business Rules và Acceptance Criteria định lượng; chờ User xác nhận Quality Gate Step 02 để chuyển sang Step 03 — PLAN.
- `29/12/2026`: User xác nhận Step 02 — CLARIFY (`CLARIFY_APPROVED = TRUE`). Chuyển sang Step 03 — PLAN, bắt đầu khảo sát môi trường và thiết kế kiến trúc kỹ thuật.
- `29/12/2026`: User chọn tech stack C# / WPF (.NET Windows Desktop). Hoàn thiện `plan.md` (v1.0) và `data-model.md` (v1.0); chờ User phê duyệt Quality Gate Step 03 để chuyển sang Step 04 — ANALYZE.
- `29/12/2026`: User cấp quyền tự chủ thực hiện đầy đủ các bước SDD cho đến thành phẩm. Hoàn tất Step 03 (`PLAN_APPROVED = TRUE`), Step 04 (`analysis.md`, `ANALYSIS_APPROVED = TRUE`), Step 05 (`tasks.md`, `TASKS_COMPLETED = TRUE`), Step 06 (`checklist.md`, `CHECKLIST_PASSED = TRUE`). Chuyển sang Step 07 — TEST.
- `29/12/2026`: Hoàn tất Step 07 — TEST (47 test cases xUnit chạy baseline 47 FAIL do `NotImplementedException`), ghi nhận SHA-256 và khóa bộ test (`TEST_APPROVED = TRUE`, `TEST_LOCKED = TRUE`). Chuyển sang Step 08 — IMPLEMENT.
- `29/12/2026`: Hoàn tất Step 08 — IMPLEMENT (`T-001` → `T-011`), build `DesktopPet.sln` thành công (`0 warnings, 0 errors`), 47/47 locked tests PASS, publish `publish/win-x64/DesktopPet.exe` thành công. Hoàn tất Step 09 — CONVERSE (`converse.md`, 8/8 SHA-256 test-lock MATCH). Feature đạt trạng thái `COMPLETED`.
- `29/12/2026`: Thực hiện Change Requests `CR-001` (vẽ lại toàn bộ sang **2D Vector / Cartoon dễ thương**) và `CR-002` (thả pet trực tiếp xuống desktop khi mở app, không bật cửa sổ chọn, thêm thả nhanh 1 click ở menu pet & System Tray). Build `0 warnings, 0 errors`, **48/48 locked tests PASS** (Test Lock v2.0), cập nhật `publish/win-x64/DesktopPet.exe` và Converse v1.1 (`COMPLETED`).
- `29/12/2026`: Thực hiện Change Request `CR-003` (tăng kích thước pet `84/104/124/148 px`, vẽ đủ 4 góc nhìn `Front / ThreeQuarterFront / Side / Back` cho cả 3 loài và nâng cấp di chuyển 2D đa hướng). Build `0 warnings, 0 errors`, **54/54 locked tests PASS** (Test Lock v3.0), xuất bản `publish/win-x64-v2/DesktopPet.exe` (`COMPLETED`).
- `29/12/2026`: Thực hiện Change Request `CR-004` (bỏ góc ngang hông `Side` khi di chuyển để giữ nguyên tạo hình chibi dễ thương; dùng `Front`, `ThreeQuarterFront` trái/phải và `Back`). Build `0 warnings, 0 errors`, **54/54 locked tests PASS**, xuất bản `publish/win-x64-v3/DesktopPet.exe` (`COMPLETED`).
- `29/12/2026`: Thực hiện Change Requests `CR-005` (animation ngã đau `Hurt` khi rơi từ độ cao `≥ 40px`), `CR-006` (ngôi nhà 2D Vector Cartoon cho Pet có kéo thả, nghỉ hồi sức khỏe nhanh, đèn ấm & ống khói) và sửa triệt để lỗi giật hình khi hover bằng fixed-anchor `Canvas`. Build `0 warnings, 0 errors`, **63/63 locked tests PASS**, xuất bản `publish/win-x64-v4/DesktopPet.exe` (`COMPLETED`).
- `29/12/2026`: Thực hiện Change Request `CR-007` (vẽ lại toàn bộ theo đúng style **Mochi-Loaf 2D Vector Cartoon** như ảnh tham chiếu với má hồng radial + vạch `//`, viền nâu-mận ấm, bóng bụng hồng-đào, chân tròn có vạch ngón). Build `0 warnings, 0 errors`, **63/63 locked tests PASS**, xuất bản `publish/win-x64-v5/DesktopPet.exe` (`COMPLETED`).
- `29/12/2026`: Thực hiện Change Requests `CR-008` (Khay đồ ăn 2D Vector trên desktop chứa 3 phần, hiển thị 4 món ăn, pet đói tự chạy lại ăn & kéo thả cho ăn) và `CR-009` (bỏ qua bước ấp trứng, thả pet ra thẳng giai đoạn `Baby`). Build `0 warnings, 0 errors`, **67/67 locked tests PASS**, xuất bản `publish/win-x64-v6/DesktopPet.exe` (`COMPLETED`).
- `29/12/2026`: Thực hiện Change Request `CR-010` (loại bỏ hoàn toàn `ManagementWindow`, đơn giản hóa toàn bộ thao tác trực tiếp trên Desktop + System Tray gọn nhẹ). Build `0 warnings, 0 errors`, **67/67 locked tests PASS**, xuất bản `publish/win-x64-v7/DesktopPet.exe` (`COMPLETED`).
- `29/12/2026`: Thực hiện Change Request `CR-011` (thêm loài pet thứ 4: **Chim / `Bird` — `Chíp`** theo đúng style Mochi Cartoon dễ thương, đầy đủ cánh vỗ, mào lông, mỏ cam, 3 giai đoạn & 9 trạng thái). Build `0 warnings, 0 errors`, **69/69 locked tests PASS**, xuất bản `publish/win-x64-v8/DesktopPet.exe` (`COMPLETED`).
- `29/12/2026`: Thực hiện Change Request `CR-012` (thêm chức năng xóa pet từ menu chuột phải có hộp thoại xác nhận & tự lưu). Build `0 warnings, 0 errors`, **71/71 locked tests PASS**, xuất bản `publish/win-x64-v9/DesktopPet.exe` (`COMPLETED`).
- `30/12/2026`: Thực hiện Change Request `CR-013` (vẽ lại toàn bộ pet cũ theo chuẩn bản phác thảo duyệt + thêm đủ 6 loài mới thành **10 loài Mochi Loaf**, nâng cấp chuyển động **60 FPS** với chu kỳ 6 frame, nhún nhảy parabol theo cá tính loài, chớp mắt tự nhiên & nghiêng lắc khi kéo). Build `0 warnings, 0 errors`, **73/73 locked tests PASS**, xuất bản `publish/win-x64-final/DesktopPet.exe` (`COMPLETED`).
- `30/12/2026`: Thực hiện Change Request `CR-014` (**Studio-Illustrated Transparent PNG Sprite Pipeline**): thay thế các hình khối vẽ tay bằng code đơn giản bằng bộ **66 sprite PNG độ phân giải cao trong suốt chuẩn studio** (10 loài × 6 dáng biểu cảm `Idle / Walk / Happy / Dragged / Hurt / Sleep` + 6 đạo cụ Nhà trống / Nhà sáng đèn khói ống khói / Khay ăn trống / Khay đầy cá-cơm nắm / Bóng bãi biển / Bia mộ thiên thần) tách nền chroma-key + khử viền màu tuyệt đối (0 halo trên cả nền tối lẫn nền sáng), đồng bộ tỷ lệ & trục chân cố định, kết hợp hiệu ứng **60 FPS** hít thở phồng-xẹp, nhún-nảy theo cung parabol, bóng tiếp đất co giãn theo độ cao, lắc lư khi bị nhấc & run nhẹ khi ngã đau. Build `0 warnings, 0 errors`, **73/73 locked tests PASS**, xuất bản `publish/win-x64-studio/DesktopPet.exe` (`COMPLETED`).
- `30/12/2026`: Thực hiện Change Request `CR-015` (xóa pet ngay lập tức bằng 1 click từ menu chuột phải, không hiện hộp thoại hỏi xác nhận lại). Build `0 warnings, 0 errors`, **73/73 locked tests PASS**, xuất bản `publish/win-x64-studio2/DesktopPet.exe` (`COMPLETED`).
- `30/12/2026`: Thực hiện Change Request `CR-016` (bỏ menu "Ném bóng chơi đùa" trên Pet & System Tray, thay bằng **Máy ném bóng tự động** ngay trên desktop theo đúng style Studio 2D Cartoon — click trái để bắn bóng bay vồng kèm hiệu ứng giật nảy & khói lấp lánh, tự xoay hướng bắn vào lòng màn hình khi kéo thả đổi vị trí, thêm ẩn/hiện ở System Tray). Build `0 warnings, 0 errors`, **76/76 locked tests PASS**, xuất bản `publish/win-x64-studio3/DesktopPet.exe` (`COMPLETED`).
- `30/12/2026`: Thực hiện Change Request `CR-017` (đơn giản hóa toàn bộ nhãn tên pet, bỏ ngoặc đơn `(...)` ở System Tray, menu chuột phải của Pet và Sổ kỷ niệm). Build `0 warnings, 0 errors`, **76/76 tests PASS**, xuất bản `publish/win-x64-studio4/DesktopPet.exe` (`COMPLETED`).
- `30/12/2026`: Thực hiện Change Request `CR-018` (xóa bỏ hoàn toàn Sổ kỷ niệm khỏi giao diện & tăng cường lưu trữ dữ liệu local bền vững tại `%LocalAppData%\DesktopPet\state.json` kèm bản sao lưu dự phòng tự động `state.json.bak`, tự lưu mỗi 10–15 giây và ngay khi thoát/tắt máy). Build `0 warnings, 0 errors`, **76/76 tests PASS**, xuất bản `publish/win-x64-studio5/DesktopPet.exe` (`COMPLETED`).
- `30/12/2026`: Thực hiện Change Request `CR-019` (mặc định hiển thị đầy đủ toàn bộ item — Pet, Nhà, Khay đồ ăn, Máy ném bóng — mỗi khi mở ứng dụng). Build `0 warnings, 0 errors`, **76/76 tests PASS**, xuất bản `publish/win-x64-studio6/DesktopPet.exe` (`COMPLETED`).
- `30/12/2026`: Thực hiện Change Requests `CR-020` & `CR-021` (**Mega Update Nhóm 1 + 2 + 3 + Tự lớn theo thời gian**): Xếp chồng tháp Mochi (tối đa 4 tầng), Pet ngồi/đi trên mép cửa sổ Windows đang mở (Win32 `EnumWindows`/`DWM`), Chế độ tia laser rượt con trỏ 60 FPS, Phụ kiện theo cấp lớn (Nơ san hô `Teen`, Vương miện vàng đá ruby `Adult`), Kỹ năng riêng 10 loài kèm hiệu ứng hạt (Rồng khè lửa, Capybara thiền, Chim bay vòng, Cánh cụt trượt tuyết...), Đổi tên pet nhanh, Bồn tắm bong bóng mini, Nệm ngủ ấm áp, và tự tăng EXP + tự trưởng thành theo thời gian (`+1 EXP/phút` khi khỏe mạnh). Build `0 warnings, 0 errors`, **85/85 tests PASS**, xuất bản `publish/win-x64-mega/DesktopPet.exe` (`COMPLETED`).
- `30/12/2026`: Thực hiện Change Request `CR-022` (**Khung nền Desktop 4 Mùa Xuân – Hạ – Thu – Đông**): 12 sprite minh họa chuẩn Studio 2D Cartoon (cành hoa đào / hoa hướng dương & tia nắng / lá phong & quả sồi / cành thông phủ tuyết, băng & sao treo + thảm viền chân màn hình), 100% xuyên chuột (`IsHitTestVisible=False`), đung đưa theo gió & 26 hạt rơi 60 FPS (cánh hoa đào / đốm nắng bokeh / lá phong xoay / bông tuyết), hành vi pet tương tác theo mùa, chọn trực tiếp ở System Tray (**Tự động theo tháng / Xuân / Hạ / Thu / Đông / Tắt**) và lưu bền vững JSON. Build `0 warnings, 0 errors`, **88/88 tests PASS**, xuất bản `publish/win-x64-seasons/DesktopPet.exe` (`COMPLETED`).
- `30/12/2026`: Thực hiện Change Request `CR-023` (tự động ẩn mượt từng mảng khung mùa — góc trên trái, góc trên phải, viền chân màn hình và hạt rơi gần trỏ chuột — khi hover chuột vào để không bao giờ che nút/nội dung). Build `0 warnings, 0 errors`, **88/88 tests PASS**, xuất bản `publish/win-x64-seasons2/DesktopPet.exe` (`COMPLETED`).

## CR-024 — 2026-12-30
Đã đóng gói publish/win-x64-adult/DesktopPet.exe độc lập. 10 loài trưởng thành mặc trang phục theo hai ảnh đã duyệt. Chuyển động hai chân độc lập theo quãng đường, thân nghiêng và bóng thay đổi theo nhịp. Giữ nơ thiếu niên. 92/92 test đạt. Đã xem 60 ảnh tư thế và 60 khung WPF hai hướng ở 148 px. Chưa chạy trực tiếp EXE với dữ liệu người dùng.

CR-025 — Xóa tất cả pet từ khay hệ thống, giữ danh sách trống khi mở lại. 93/93 test đạt. Bản win-x64-clear giữ nguyên đồ họa mùa hiện tại.

CR-026 — Tám góc cây theo mẫu duyệt, gió lệch nhịp, chuông và pha lê chuyển động riêng, đèn mùa đông. 98/98 test đạt. WPF 1024 và 1520 px kiểm tra hover, tắt và đổi mùa. EXE độc lập tại publish/win-x64-seasons3.

CR-027 — 16 ảnh rơi, 24–43 DIP, giảm số lượng theo diện tích. Kiểm tra WPF nền sáng và tối, 98/98 test đạt. Bản win-x64-seasons4.

CR-028 — Giảm kích thước còn 12–20 DIP và mật độ 4–8 hình. Đã kiểm tra WPF 1366×768, 1920×1080 và 3840×2160. 98/98 test đạt. Bản win-x64-seasons5.

CR-029 — Nền đất bốn mùa mới. WPF kiểm tra pet và hover ở 1024×768, 1920×1080 và 3440×1440. 98/98 test đạt. Bản win-x64-seasons6.
