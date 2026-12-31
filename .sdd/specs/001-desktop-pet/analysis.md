# ANALYSIS — 001-desktop-pet

- **Feature ID:** 001-desktop-pet
- **Giai đoạn:** Step 04 — ANALYZE
- **Phiên bản:** 1.0
- **Ngày tạo:** 29/12/2026
- **Tài liệu đối chiếu:** `spec.md` (v1.0), `clarifications.md` (v1.0), `plan.md` (v1.0), `data-model.md` (v1.0)
- **Trạng thái:** APPROVED (theo ủy quyền tự chủ của User ngày 29/12/2026)

---

## 1. Requirement Coverage Matrix (Spec ↔ Plan)

| Requirement ID | Nội dung tóm tắt | Plan ID phụ trách | Mức độ bao phủ |
| --- | --- | --- | --- |
| **FR-001** | Overlay trong suốt Pixel Art, click-through, Always-on-top ↔ Nền dưới | PLAN-007, PLAN-008 | Đầy đủ |
| **FR-002** | Nhận nuôi nhiều pet (3 loài, tên 1–24 ký tự), cảnh báo hiệu năng `> 5` pet | PLAN-001, PLAN-002, PLAN-009 | Đầy đủ |
| **FR-003** | Bộ chỉ số thực tế (`satiety`, `happiness`, `health`, `exp`, `isSick`, `isAlive`) | PLAN-001, PLAN-003 | Đầy đủ |
| **FR-004** | Cho ăn 4 món miễn phí, không ăn khi no 100%, cooldown 3s, giảm 50% EXP khi ốm | PLAN-001, PLAN-004 | Đầy đủ |
| **FR-005** | Thuốc chữa ốm miễn phí (`isSick=false`, `+25 Health`, `+5 EXP`) | PLAN-004 | Đầy đủ |
| **FR-006** | Tiến hóa 4 giai đoạn 1 chiều (`30 / 150 / 400 EXP`) & đổi sprite Pixel Art | PLAN-004, PLAN-007 | Đầy đủ |
| **FR-007** | Click / vuốt ve (`EGG`: `+10 EXP`/2s; đã nở: `+10 Vui`, `+5 EXP`/5s; đã chết: mở tùy chọn Sổ kỷ niệm) | PLAN-004, PLAN-005, PLAN-008 | Đầy đủ |
| **FR-008** | Kéo thả tự do (`DRAGGED`), trọng lực rơi về mép trên Taskbar, clamp biên màn hình | PLAN-005, PLAN-008 | Đầy đủ |
| **FR-009** | Tự đi lại dọc Taskbar & 2 pet gặp nhau `≤ 72px` (`+3 Vui`, cooldown `30s`/cặp) | PLAN-005 | Đầy đủ |
| **FR-010** | Bong bóng thoại ngắn (2–4s) & biểu cảm pixel theo sự kiện/trạng thái | PLAN-005, PLAN-007, PLAN-008 | Đầy đủ |
| **FR-011** | Mini-game Ném bóng vật lý nảy; pet khỏe mạnh chạy bắt (`+15 Vui`, `+12 EXP`, cooldown `15s`) | PLAN-005, PLAN-007, PLAN-008 | Đầy đủ |
| **FR-012** | Pet chết hiển thị bia mộ/linh hồn pixel; đưa vào Sổ kỷ niệm và dọn khỏi desktop | PLAN-002, PLAN-007, PLAN-009 | Đầy đủ |
| **FR-013** | Lưu trữ JSON cục bộ an toàn + mô phỏng thời gian thực offline không ngưỡng đệm | PLAN-003, PLAN-006 | Đầy đủ |
| **FR-014** | System Tray đầy đủ menu, Bảng Quản lý Pet, Khởi động cùng Windows, Single-instance | PLAN-009 | Đầy đủ |
| **NFR-001..006** | Windows 10/11 64-bit, nhẹ CPU/RAM, click-through + không cướp focus, Pixel Art sắc nét, atomic JSON, offline & single-instance | PLAN-006, PLAN-007, PLAN-008, PLAN-009 | Đầy đủ |

---

## 2. Danh sách vấn đề phát hiện & phương án xử lý

| Issue ID | Severity | Requirement liên quan | Mô tả & Nguyên nhân | Ảnh hưởng | Phương án xử lý & Quyết định | Trạng thái |
| --- | --- | --- | --- | --- | --- | --- |
| **AN-001** | MEDIUM | FR-006, BR-002, BR-007 | Khi pet nở từ `EGG` sang `BABY`, nếu không đặt lại `LastUpdatedAtUtc = now` và `ZeroSatietyMinutes = 0`, thời gian tích lũy ở giai đoạn trứng có thể ảnh hưởng nhầm. | Sai chỉ số ngay khi nở. | Trong `PetCareService.ApplyEvolutionIfNeeded`, khi chuyển `Egg → Baby`, thiết lập tường minh `Satiety = 80`, `Happiness = 80`, `Health = 100`, `IsSick = false`, `ZeroSatietyMinutes = 0`, `LastUpdatedAtUtc = now`. | RESOLVED |
| **AN-002** | MEDIUM | FR-001, NFR-003 | Trên WPF `AllowsTransparency=True`, nhấp chuột vào pet có thể kích hoạt cửa sổ (cướp focus bàn phím) hoặc làm cửa sổ nổi lên khi đang ở chế độ `DesktopBottom`. | Vi phạm `NFR-003` và `FR-001`. | Trong `Win32WindowInterop`, áp dụng `WS_EX_TOOLWINDOW \| WS_EX_NOACTIVATE` và hook `WndProc` xử lý `WM_MOUSEACTIVATE` trả về `MA_NOACTIVATE` (3) + `WM_WINDOWPOSCHANGING` giữ `HWND_BOTTOM` khi ở chế độ `DesktopBottom`. | RESOLVED |
| **AN-003** | MEDIUM | FR-008, BR-010, EX-003 | Màn hình Windows nhiều monitor có thể khác DPI gây lệch tọa độ trên một cửa sổ layered duy nhất. | Pet lệch vị trí hoặc văng khỏi màn hình phụ. | Giới hạn vùng `DesktopOverlayWindow` theo `WorkArea` màn hình chính (`SystemParameters.WorkArea`); khi nhận sự kiện `SystemEvents.DisplaySettingsChanged`, cập nhật kích thước overlay và clamp lại toàn bộ pet + quả bóng vào `WorkArea` mới. | RESOLVED |
| **AN-004** | LOW | FR-010 | Spec yêu cầu bong bóng thoại tự báo khi đói (`satiety ≤ 25`) hoặc ốm (`isSick`), nếu không có cooldown riêng thì bong bóng sẽ hiện liên tục gây rối mắt. | Trải nghiệm rối mắt. | Thêm cooldown nhắc trạng thái tự động (`45 giây`/pet) trong `DesktopWorldEngine`, vẫn cho phép sự kiện chủ động (ăn, chữa bệnh, tiến hóa, vuốt ve) ghi đè ngay lập tức. | RESOLVED |
| **AN-005** | LOW | User Flow 1, FR-002 | Lần mở app đầu tiên chưa có pet nào; nếu chỉ hiện System Tray người dùng có thể tưởng app không chạy. | Khó nhận biết ở lần chạy đầu. | Khi khởi chạy mà `AppState.Pets.Count == 0`, tự động mở `ManagementWindow` tại tab Đàn Pet (có sẵn form Nhận nuôi nhanh). | RESOLVED |
| **AN-006** | LOW | FR-004, BR-006 | Khi `IsSick == true`, lượng EXP nhận được từ cho ăn giảm 50% — cần thống nhất cách làm tròn để tránh sai lệch kiểm thử. | Sai assertion test `EXP`. | Quy ước tường minh dùng chia nguyên làm tròn xuống (`food.ExpGain / 2`, ví dụ `15 → 7`, `8 → 4`, `10 → 5`, `12 → 6`), khớp đúng `BR-006`. | RESOLVED |

---

## 3. Phân tích phạm vi, ảnh hưởng & rủi ro

- **Scope Analysis:** Không phát hiện chức năng ngoài phạm vi Spec (không có audio, không có xu/shop, không có network). Toàn bộ 14 `FR` và 6 `NFR` đều có module triển khai tương ứng.
- **Impact Analysis:** Dự án xây dựng mới hoàn toàn, không gây regression tới code cũ.
- **Residual Risks:**
  - Các kiểm tra giao diện Win32 thực tế (click-through trên desktop thực, vị trí dưới cửa sổ khác, System Tray visual) không thể xác minh hoàn toàn bằng xUnit headless; cần tách tối đa logic có thể test tự động vào `DesktopPet.Core` và xác minh build WPF đầy đủ + ghi nhận rõ phần cần kiểm tra trực quan khi User mở file `.exe`.

---

## 4. Quality Gate — Step 04 (ANALYZE)

- [x] Plan bao phủ 100% yêu cầu bắt buộc trong Spec (`FR-001` → `FR-014`, `NFR-001` → `NFR-006`).
- [x] Không còn sai lệch chưa được xử lý.
- [x] Không còn mâu thuẫn nghiêm trọng.
- [x] Không còn vấn đề CRITICAL hoặc HIGH chưa được xử lý (6 vấn đề MEDIUM/LOW đều đã có phương án xử lý rõ ràng).
- [x] Các rủi ro còn lại đã được ghi nhận cùng biện pháp kiểm soát.
- [x] Đã xác nhận hoàn tất Step 04 — ANALYZE (theo ủy quyền tự chủ của User ngày 29/12/2026).

---

## 5. Change Impact Analysis — `CR-001` (29/12/2026: Đổi sang 2D Vector / Cartoon dễ thương)

- **Yêu cầu bị ảnh hưởng:** `FR-001`, `FR-006`, `FR-010`, `FR-011`, `FR-012`, `NFR-004`, `AC-001`, `AC-006`.
- **Module không bị ảnh hưởng (giữ nguyên & tái sử dụng 100%):** `PetRosterService`, `PetSimulationService`, `PetCareService`, `DesktopWorldEngine`, `JsonStateRepository`, `Win32WindowInterop`, `WindowsAutoStartService`, `SingleInstanceGuard`, cùng 5 file test nghiệp vụ đã khóa (44/47 test executions giữ nguyên tuyệt đối).
- **Module thay thế sạch (không để dead code):**
  - `DesktopPet.Core/Sprites/PixelSpriteCatalog.cs` → thay bằng `VectorSpriteCatalog.cs` (scene graph 2D Vector thuần `.NET 10`).
  - `DesktopPet.App/Rendering/PixelBitmapFactory.cs` → thay bằng `VectorDrawingFactory.cs` (WPF `DrawingImage` `Freeze()`, sắc nét vô hạn theo DPI + `RenderTargetBitmap` cho System Tray icon).
  - `PetVisualControl.xaml(.cs)`, `DesktopOverlayWindow.xaml(.cs)`, `ManagementWindow.xaml(.cs)`, `TrayIconService.cs`: chuyển `BitmapScalingMode` sang `HighQuality` và chỉnh giao diện bong bóng thoại / thẻ pet theo phong cách Cartoon bo tròn mềm mại dễ thương.
  - `PixelSpriteCatalogTests.cs` → thay bằng `VectorSpriteCatalogTests.cs` (kiểm thử toàn bộ tổ hợp loài × giai đoạn × trạng thái, độ phân biệt trực quan, và tính hợp lệ của hình học vector) rồi khóa lại `test-lock.md` (v2.0).
