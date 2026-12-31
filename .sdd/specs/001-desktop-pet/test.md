# TEST SUITE — 001-desktop-pet

- **Feature ID:** 001-desktop-pet
- **Giai đoạn:** Step 07 — TEST (Test-First + Test Lock)
- **Phiên bản:** 1.0
- **Ngày tạo:** 29/12/2026
- **Framework kiểm thử:** xUnit 2.9.3 (`net10.0`, `Microsoft.NET.Test.Sdk 17.14.1`)
- **Trạng thái:** `TEST_APPROVED = TRUE`, `TEST_LOCKED = TRUE` (theo ủy quyền tự chủ của User ngày 29/12/2026)

---

## 1. Test Coverage Matrix (Spec ↔ Test Cases)

| Test Case ID | File kiểm thử | Requirement / AC liên quan | Loại test | Kết quả Baseline (Trước Implement) |
| --- | --- | --- | --- | --- |
| **TC-001** (3 data rows) | `PetRosterServiceTests.cs` | FR-002, AC-002 | Unit / Positive / Boundary | FAIL (`NotImplementedException`) |
| **TC-002** (3 data rows) | `PetRosterServiceTests.cs` | FR-002, EX-008, AC-002 | Unit / Negative / Boundary | FAIL (`NotImplementedException`) |
| **TC-003** | `PetRosterServiceTests.cs` | FR-002, BR-011, AC-002 | Unit / Boundary | FAIL (`NotImplementedException`) |
| **TC-004** | `PetRosterServiceTests.cs` | FR-012, AC-010 | Unit / Positive | FAIL (`NotImplementedException`) |
| **TC-005** | `PetRosterServiceTests.cs` | FR-012, EX-007 | Unit / Negative | FAIL (`NotImplementedException`) |
| **TC-006** | `PetSimulationServiceTests.cs` | FR-003, BR-002, AC-003 | Unit / Edge | FAIL (`NotImplementedException`) |
| **TC-007** | `PetSimulationServiceTests.cs` | FR-003, BR-003, AC-003 | Unit / Positive | FAIL (`NotImplementedException`) |
| **TC-008** | `PetSimulationServiceTests.cs` | FR-003, BR-003, AC-003 | Unit / Positive | FAIL (`NotImplementedException`) |
| **TC-009** | `PetSimulationServiceTests.cs` | FR-003, BR-004, AC-003 | Unit / Boundary | FAIL (`NotImplementedException`) |
| **TC-010** | `PetSimulationServiceTests.cs` | FR-003, BR-004, AC-003 | Unit / Boundary | FAIL (`NotImplementedException`) |
| **TC-011** | `PetSimulationServiceTests.cs` | FR-003, BR-005, AC-003 | Unit / Positive | FAIL (`NotImplementedException`) |
| **TC-012** | `PetSimulationServiceTests.cs` | FR-003, FR-013, BR-005, BR-009, EX-004, AC-011 | Unit / Integration / Edge | FAIL (`NotImplementedException`) |
| **TC-013** | `PetSimulationServiceTests.cs` | FR-013, BR-009, EX-006, AC-011 | Unit / Edge | FAIL (`NotImplementedException`) |
| **TC-014** | `PetSimulationServiceTests.cs` | FR-003, BR-005 | Unit / Negative | FAIL (`NotImplementedException`) |
| **TC-015** (4 data rows) | `PetCareServiceTests.cs` | FR-004, BR-006, AC-004 | Unit / Positive | FAIL (`NotImplementedException`) |
| **TC-016** | `PetCareServiceTests.cs` | FR-004, BR-006, EX-005, EX-007, AC-004 | Unit / Negative / Boundary | FAIL (`NotImplementedException`) |
| **TC-017** | `PetCareServiceTests.cs` | FR-004, BR-006, AC-004 | Unit / Edge | FAIL (`NotImplementedException`) |
| **TC-018** | `PetCareServiceTests.cs` | FR-005, EX-007, AC-005 | Unit / Positive & Negative | FAIL (`NotImplementedException`) |
| **TC-019** | `PetCareServiceTests.cs` | FR-006, FR-007, BR-007, BR-008, AC-006, AC-007 | Unit / Integration | FAIL (`NotImplementedException`) |
| **TC-020** (8 data rows) | `PetCareServiceTests.cs` | FR-006, BR-007, AC-006 | Unit / Boundary | FAIL (`NotImplementedException`) |
| **TC-021** | `PetCareServiceTests.cs` | FR-007, BR-008, EX-005, AC-007 | Unit / Positive & Negative | FAIL (`NotImplementedException`) |
| **TC-022** | `PetCareServiceTests.cs` | FR-011, BR-008, AC-009 | Unit / Positive & Negative | FAIL (`NotImplementedException`) |
| **TC-023** | `DesktopWorldEngineTests.cs` | FR-008, BR-010, AC-007 | Unit / Physics | FAIL (`NotImplementedException`) |
| **TC-024** | `DesktopWorldEngineTests.cs` | BR-010, EX-003 | Unit / Edge | FAIL (`NotImplementedException`) |
| **TC-025** | `DesktopWorldEngineTests.cs` | FR-009, BR-008, AC-008 | Unit / Integration | FAIL (`NotImplementedException`) |
| **TC-026** | `DesktopWorldEngineTests.cs` | FR-010, AC-008 | Unit / Positive | FAIL (`NotImplementedException`) |
| **TC-027** | `DesktopWorldEngineTests.cs` | FR-011, BR-008, AC-009 | Integration / Physics | FAIL (`NotImplementedException`) |
| **TC-028** | `JsonStateRepositoryTests.cs` | FR-013, NFR-005, AC-011 | Integration / IO | FAIL (`NotImplementedException`) |
| **TC-029** | `JsonStateRepositoryTests.cs` | EX-001, NFR-005, AC-011 | Integration / Negative | FAIL (`NotImplementedException`) |
| **TC-030** | `JsonStateRepositoryTests.cs` | BR-001, NFR-005 | Integration / Boundary | FAIL (`NotImplementedException`) |
| **TC-031** | `PixelSpriteCatalogTests.cs` | FR-001, FR-006, FR-012, NFR-004, AC-001 | Unit / Asset Integrity | FAIL (`NotImplementedException`) |
| **TC-032** | `PixelSpriteCatalogTests.cs` | FR-006, AC-006 | Unit / Visual Distinctness | FAIL (`NotImplementedException`) |
| **TC-033** | `PixelSpriteCatalogTests.cs` | FR-004, FR-005, FR-010, FR-011 | Unit / Asset Integrity | FAIL (`NotImplementedException`) |

- **Tổng số test execution:** **48** (gồm các `[Theory]` data rows; đã cập nhật `CR-001` thay `PixelSpriteCatalogTests.cs` bằng `VectorSpriteCatalogTests.cs` gồm `TC-031` → `TC-034`).
- **Kết quả Baseline `CR-001`:** `Failed: 4, Passed: 44, Skipped: 0, Total: 48` (4 test vector mới fail do `NotImplementedException`).
- **Kết quả cuối sau Implement `CR-001` + `CR-002`:** `Passed: 48, Failed: 0, Skipped: 0, Total: 48`.

---

## 2. Yêu cầu cần kiểm chứng thủ công trên Desktop Windows thực tế (Giới hạn của bộ test headless)

Các mục sau phụ thuộc trực tiếp vào Windows Desktop Window Manager (DWM) và tương tác chuột/màn hình thực tế, được xác minh biên dịch (`dotnet build`) + rà soát code và ghi rõ hướng dẫn kiểm chứng trực quan cho User khi chạy `DesktopPet.exe`:

- **MTC-001 (`FR-001`, `NFR-003`, `AC-001`):** Click vùng trong suốt xung quanh pet đi xuyên qua xuống ứng dụng bên dưới; bấm pet không cướp focus gõ phím.
- **MTC-002 (`FR-001`, `AC-001`):** Chuyển đổi `Always-on-top` ↔ `Nền dưới` qua System Tray hoặc Cài đặt giữ đúng thứ tự lớp cửa sổ.
- **MTC-003 (`FR-014`, `EX-002`, `AC-012`):** System Tray hiển thị icon, ẩn/hiện pet, bật/tắt Khởi động cùng Windows, mở file `.exe` lần 2 không tạo 2 tiến trình song song.
- **MTC-004 (`NFR-002`, `NFR-004`):** Kiểm tra trực quan độ sắc nét Pixel Art trên DPI Windows và mức CPU/RAM khi nuôi 5 pet trong Task Manager.

---

## 3. Quality Gate — Step 07 (TEST)

- [x] Bộ test được xây dựng hoàn chỉnh trước khi viết business logic.
- [x] Toàn bộ yêu cầu cốt lõi có test tự động (`TC-001` → `TC-033`, 47 executions) và các yêu cầu Win32 UI có phương pháp kiểm chứng thủ công (`MTC-001` → `MTC-004`).
- [x] Expected Result đã được xác định cụ thể trong từng assertion.
- [x] Test infrastructure (xUnit + `FakeClock`) đã chạy thành công và xác minh baseline đỏ (`47/47` fail do `NotImplementedException`).
- [x] Các giới hạn kiểm thử headless đã được ghi nhận.
- [x] Bộ test đã được phê duyệt và khóa (`TEST_LOCKED = TRUE`, xem `test-lock.md`).

## CR-024 — Pet trưởng thành mặc đồ và bước chạy
10 loài trưởng thành dùng trang phục đã duyệt, giữ dáng riêng khi đứng, chạy, vui, ngủ, kéo và đau. Giữ nguyên pet nhỏ, nơ thiếu niên và dữ liệu lưu. Tách hai chân, tính pha bước theo quãng đường, tăng nhịp khi chạy, hạ chân khi dừng. Kiểm tra đủ ảnh, chân luân phiên, tốc độ khung hình khác nhau, chuyển hướng và xuất EXE win-x64.

## CR-025 — Xóa tất cả pet từ khay hệ thống
Xóa ngay toàn bộ danh sách, đồng bộ và lưu một lần. Không tự thả mèo sau khi xóa hết. Giữ đồ dùng, cài đặt và hành vi lần đầu mở ứng dụng. Kiểm tra lưu và đọc lại.

## CR-026 — Cành cây bốn mùa
Thay hai góc trên theo mẫu duyệt. Giữ nền trong suốt, xuyên chuột, ẩn riêng khi hover. Tính gió và đèn theo thời gian thực. Kiểm tra ảnh WPF từng mùa, đổi kích thước, tắt hiệu ứng và độ mượt ở các tần số khung hình.

## CR-027 — Chi tiết vật thể rơi
Mỗi mùa có bốn hình minh họa trong suốt. Căn độ lớn và độ tương phản trên nền sáng và tối, kiểm tra hình WPF thật, xoay, phân bố và mờ dần khi gần chuột.

## CR-029 — Viền đất bốn mùa
Minh họa viền đất sát đáy vùng làm việc theo từng mùa, giữ tỷ lệ hoa lá và khoảng trống cho pet. Kiểm tra WPF trên nhiều tỷ lệ màn hình, xuyên chuột, ẩn khi hover và giữ mật độ vật thể rơi.

## CR-030 — Bước chân, bạn đồng hành, thời tiết và sân chơi
Pet nhỏ và thiếu niên đổi tư thế theo quãng đường. Tính cách bền vững theo ID, bạn bè và phản ứng riêng. Dùng giờ máy cho ngày đêm, thời tiết mô phỏng theo mùa, hiệu ứng thưa có thể tắt. Xích đu, cầu trượt, bập bênh cho hai pet, hỗ trợ tự chơi và nhấp gọi, tùy chọn ẩn. Kiểm tra ngắt tương tác, dữ liệu cũ, WPF và bản phát hành.
