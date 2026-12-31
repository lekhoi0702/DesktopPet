# TASKS — 001-desktop-pet

- **Feature ID:** 001-desktop-pet
- **Giai đoạn:** Step 05 — TASKS (Autonomous Mode)
- **Phiên bản:** 1.0
- **Ngày tạo:** 29/12/2026
- **Liên kết:** `spec.md` (v1.0), `plan.md` (v1.0), `data-model.md` (v1.0), `analysis.md` (v1.0)

---

## Danh sách Task triển khai (Sắp xếp theo Dependency)

### T-001 — Khởi tạo cấu trúc Solution & Projects (.NET 10)
- **Description:** Tạo `DesktopPet.sln`, `src/DesktopPet.Core/DesktopPet.Core.csproj` (`net10.0`), `src/DesktopPet.App/DesktopPet.App.csproj` (`net10.0-windows`, `UseWPF=true`, `UseWindowsForms=true`), và `tests/DesktopPet.Tests/DesktopPet.Tests.csproj` (`net10.0`, tham chiếu xUnit 2.9.3 từ cache).
- **Related Requirements:** NFR-001, NFR-006
- **Dependencies:** None
- **Affected Files:** `DesktopPet.sln`, `src/DesktopPet.Core/DesktopPet.Core.csproj`, `src/DesktopPet.App/DesktopPet.App.csproj`, `tests/DesktopPet.Tests/DesktopPet.Tests.csproj`
- **Completion Criteria:** `dotnet build DesktopPet.sln` biên dịch thành công (0 lỗi).
- **Verification Method:** Chạy `dotnet build DesktopPet.sln`.
- **Status:** `COMPLETED`

---

### T-002 — Định nghĩa Abstractions & Domain Models (`PLAN-001`)
- **Description:** Tạo `IClock`, `IStateRepository`, `IAutoStartService` và toàn bộ models/enums/catalog (`Enums.cs`, `FoodCatalog.cs`, `PetEntity.cs`, `MemorialRecord.cs`, `AppSettings.cs`, `AppState.cs`, `RuntimeModels.cs`, `ActionResult.cs`).
- **Related Requirements:** FR-002, FR-003, FR-004, FR-012, BR-001, BR-006, BR-007
- **Dependencies:** T-001
- **Affected Files:** `src/DesktopPet.Core/Abstractions/*`, `src/DesktopPet.Core/Models/*`
- **Completion Criteria:** Toàn bộ kiểu dữ liệu khớp `data-model.md`, compile sạch.
- **Verification Method:** Build + unit test models & food catalog.
- **Status:** `COMPLETED`

---

### T-003 — Triển khai `PetRosterService` (`PLAN-002`)
- **Description:** Xử lý nhận nuôi pet (validate tên `Trim()` 1–24 ký tự, loài hợp lệ, khởi tạo `EGG` với tọa độ hợp lệ trong `WorkArea`), kiểm tra cờ cảnh báo hiệu năng khi số pet đang hiển thị `>= 5` (pet thứ 6 trở lên), và lưu pet đã chết vào `Memorials` + gỡ khỏi `Pets`.
- **Related Requirements:** FR-002, FR-012, BR-011, EX-008
- **Dependencies:** T-002
- **Affected Files:** `src/DesktopPet.Core/Services/PetRosterService.cs`
- **Completion Criteria:** Tất cả test case `PetRosterServiceTests` đều PASS.
- **Verification Method:** `dotnet test` (PetRosterServiceTests).
- **Status:** `COMPLETED`

---

### T-004 — Triển khai `PetSimulationService` (`PLAN-003`)
- **Description:** Triển khai mô phỏng thời gian thực và offline rời rạc từng bước `1 phút` ảo (`SimulateElapsed`, `SimulateAll`): miễn nhiễm `EGG`, suy giảm `Satiety` (`-4/h`), `Happiness` (`-3/h` hoặc `-6/h`), kích hoạt `IsSick` (`ZeroSatietyMinutes >= 360` hoặc `Satiety <= 10 && Happiness <= 20`), giảm/hồi `Health`, đánh dấu chết + `DiedAtUtc` chính xác, kẹp `[0, 100]`, xử lý đồng hồ chỉnh lùi (`elapsed < 0`).
- **Related Requirements:** FR-003, FR-013, BR-001..005, BR-009, EX-004, EX-006
- **Dependencies:** T-002
- **Affected Files:** `src/DesktopPet.Core/Services/PetSimulationService.cs`
- **Completion Criteria:** Tất cả test case `PetSimulationServiceTests` đều PASS.
- **Verification Method:** `dotnet test` (PetSimulationServiceTests).
- **Status:** `COMPLETED`

---

### T-005 — Triển khai `PetCareService` (`PLAN-004`)
- **Description:** Triển khai `Feed`, `GiveMedicine`, `PetInteract`, và tiến hóa 1 chiều `EGG(0–29) → BABY(30–149) → TEEN(150–399) → ADULT(≥400)`. Xử lý đầy đủ cooldown (`3s` ăn, `2s` ấp trứng, `5s` vuốt ve), từ chối khi `Satiety >= 100` / `Egg` / `Dead` / khỏe dùng thuốc, giảm 50% EXP làm tròn xuống khi ốm, và reset `80/80/100` + `LastUpdatedAtUtc` khi nở thành `BABY` (`AN-001`).
- **Related Requirements:** FR-004, FR-005, FR-006, FR-007, BR-006, BR-007, BR-008, EX-005, EX-007
- **Dependencies:** T-002
- **Affected Files:** `src/DesktopPet.Core/Services/PetCareService.cs`
- **Completion Criteria:** Tất cả test case `PetCareServiceTests` đều PASS.
- **Verification Method:** `dotnet test` (PetCareServiceTests).
- **Status:** `COMPLETED`

---

### T-006 — Triển khai `DesktopWorldEngine` (`PLAN-005`)
- **Description:** Triển khai vòng lặp thế giới (`Step`, `BeginDrag`, `UpdateDrag`, `EndDrag`, `ThrowBall`, `StopBall`, `ClampAllToWorkArea`, `TriggerSpeech`): đi lại tự động dọc mép dưới `WorkArea`, kéo thả + trọng lực rơi xuống sàn, clamp biên màn hình, giao tiếp 2 pet gần nhau `≤ 72px` (`+3 Happiness`, cooldown `30s`/cặp), bong bóng thoại tự ẩn `2–4s` + nhắc đói/ốm tự động (`45s` cooldown), và mini-game Ném bóng (vật lý nảy + pet đã nở/sống/không ốm chạy bắt nhận `+15 Vui`, `+12 EXP`, cooldown `15s`).
- **Related Requirements:** FR-008, FR-009, FR-010, FR-011, BR-008, BR-010, EX-003
- **Dependencies:** T-002, T-005
- **Affected Files:** `src/DesktopPet.Core/Services/DesktopWorldEngine.cs`
- **Completion Criteria:** Tất cả test case `DesktopWorldEngineTests` đều PASS.
- **Verification Method:** `dotnet test` (DesktopWorldEngineTests).
- **Status:** `COMPLETED`

---

### T-007 — Triển khai `JsonStateRepository` (`PLAN-006`)
- **Description:** Triển khai đọc/ghi JSON cục bộ với atomic write (`*.tmp` → `File.Move`), sao lưu tệp hỏng sang `state.corrupt.<ts>.json` khi JSON lỗi và trả về `AppState` sạch hợp lệ, chuẩn hóa clamp chỉ số khi nạp.
- **Related Requirements:** FR-013, NFR-005, EX-001
- **Dependencies:** T-002
- **Affected Files:** `src/DesktopPet.Core/Storage/JsonStateRepository.cs`
- **Completion Criteria:** Tất cả test case `JsonStateRepositoryTests` đều PASS.
- **Verification Method:** `dotnet test` (JsonStateRepositoryTests).
- **Status:** `COMPLETED`

---

### T-008 — Triển khai `PixelSpriteCatalog` (`PLAN-007` — Core Data)
- **Description:** Xây dựng bộ ma trận 2D Pixel Art thủ công sắc nét cho 3 loài (`Cat`, `Dog`, `Slime`) × 4 giai đoạn (`Egg`, `Baby`, `Teen`, `Adult`) × đầy đủ trạng thái (`Idle`, `Walk`, `Eat`, `Happy`, `Dragged`, `Sick`, `Sleep`, `Dead`) + icon biểu cảm (`heart`, `hungry`, `sick`, `sparkle`), 4 loại thức ăn, thuốc và quả bóng.
- **Related Requirements:** FR-001, FR-006, FR-010, FR-011, FR-012, NFR-004
- **Dependencies:** T-002
- **Affected Files:** `src/DesktopPet.Core/Sprites/PixelSpriteFrame.cs`, `src/DesktopPet.Core/Sprites/PixelSpriteCatalog.cs`
- **Completion Criteria:** Tất cả test case `PixelSpriteCatalogTests` đều PASS (đủ mọi tổ hợp loài × giai đoạn × trạng thái, ma trận hợp lệ, màu sắc phân biệt giữa loài và giai đoạn).
- **Verification Method:** `dotnet test` (PixelSpriteCatalogTests).
- **Status:** `COMPLETED`

---

### T-009 — Triển khai Windows Interop, Auto-start & Single-instance (`PLAN-008`, `PLAN-009`)
- **Description:** Tạo `Win32WindowInterop` (`WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE`, `WM_MOUSEACTIVATE → MA_NOACTIVATE`, `HWND_TOPMOST` / `HWND_BOTTOM` + `WM_WINDOWPOSCHANGING`), `WindowsAutoStartService` (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`), và `SingleInstanceGuard` (`Mutex` + `NamedPipeServerStream`).
- **Related Requirements:** FR-001, FR-014, NFR-001, NFR-003, NFR-006, EX-002
- **Dependencies:** T-001, T-002
- **Affected Files:** `src/DesktopPet.App/Interop/Win32WindowInterop.cs`, `src/DesktopPet.App/Interop/WindowsAutoStartService.cs`, `src/DesktopPet.App/Interop/SingleInstanceGuard.cs`
- **Completion Criteria:** Biên dịch sạch trên `net10.0-windows`, xử lý ngoại lệ an toàn không crash.
- **Verification Method:** `dotnet build DesktopPet.sln` + unit test hợp đồng nếu phù hợp.
- **Status:** `COMPLETED`

---

### T-010 — Triển khai `PixelBitmapFactory`, `PetVisualControl` & `DesktopOverlayWindow` (`PLAN-007`, `PLAN-008`)
- **Description:** Chuyển `PixelSpriteFrame` sang `Frozen` `BitmapSource` (`NearestNeighbor`), dựng `PetVisualControl` (hiển thị sprite pet, bong bóng thoại pixel, icon cảm xúc, thanh chỉ số nhỏ khi hover, menu chuột phải cho ăn 4 món / chữa bệnh / ném bóng / đưa vào Sổ kỷ niệm), và `DesktopOverlayWindow` (nền trong suốt click-through, kéo thả mượt, vẽ bóng mini-game, xử lý `DisplaySettingsChanged`).
- **Related Requirements:** FR-001, FR-004, FR-005, FR-007, FR-008, FR-009, FR-010, FR-011, FR-012, NFR-002, NFR-003, NFR-004, EX-003
- **Dependencies:** T-006, T-008, T-009
- **Affected Files:** `src/DesktopPet.App/Rendering/PixelBitmapFactory.cs`, `src/DesktopPet.App/Rendering/PetVisualControl.xaml`, `src/DesktopPet.App/Rendering/PetVisualControl.xaml.cs`, `src/DesktopPet.App/Windows/DesktopOverlayWindow.xaml`, `src/DesktopPet.App/Windows/DesktopOverlayWindow.xaml.cs`
- **Completion Criteria:** Build sạch `DesktopPet.App`, đầy đủ tương tác chuột, menu nhanh, hiển thị bóng và xử lý đổi độ phân giải.
- **Verification Method:** `dotnet build DesktopPet.sln`.
- **Status:** `COMPLETED`

---

### T-011 — Triển khai `ManagementWindow`, `TrayIconService`, `DesktopAppController` & `App.xaml` (`PLAN-009`)
- **Description:** Dựng cửa sổ Quản lý 3 tab (Đàn Pet + Nhận nuôi mới kèm cảnh báo hiệu năng `> 5` pet / Sổ kỷ niệm / Cài đặt Always-on-top & Khởi động cùng Windows), biểu tượng System Tray đầy đủ menu, bộ điều phối `DesktopAppController` (vòng lặp 30 FPS, simulation tick 10s, auto-save 60s, chạy mô phỏng offline khi khởi chạy, tự mở Quản lý khi chưa có pet `AN-005`, lưu trạng thái khi thoát), và điểm vào `App.xaml.cs` có `SingleInstanceGuard`.
- **Related Requirements:** FR-002, FR-012, FR-013, FR-014, NFR-005, NFR-006, BR-011, EX-002
- **Dependencies:** T-003, T-004, T-005, T-006, T-007, T-009, T-010
- **Affected Files:** `src/DesktopPet.App/Windows/ManagementWindow.xaml`, `src/DesktopPet.App/Windows/ManagementWindow.xaml.cs`, `src/DesktopPet.App/Services/TrayIconService.cs`, `src/DesktopPet.App/Services/DesktopAppController.cs`, `src/DesktopPet.App/App.xaml`, `src/DesktopPet.App/App.xaml.cs`
- **Completion Criteria:** Build toàn giải pháp thành công (0 lỗi), chạy toàn bộ bộ test đã khóa 100% PASS, publish Release `win-x64` thành công.
- **Verification Method:** `dotnet build`, `dotnet test`, `dotnet publish`.
- **Status:** `COMPLETED`

---

### CR-001 Tasks (29/12/2026 — Chuyển phong cách sang 2D Vector / Cartoon dễ thương)

#### T-012 — Thiết kế & Khóa Test cho `VectorSpriteCatalog` (`CR-001`)
- **Description:** Tạo hợp đồng `VectorSprite` / `VectorShape` / `VectorSpriteCatalog` stub, thay `PixelSpriteCatalogTests.cs` bằng `VectorSpriteCatalogTests.cs`, chạy baseline thất bại do `NotImplementedException` và khóa lại `test-lock.md` (v2.0).
- **Related Requirements:** FR-001, FR-006, FR-010, FR-011, FR-012, NFR-004
- **Dependencies:** T-001
- **Status:** `COMPLETED`

#### T-013 — Triển khai `VectorSpriteCatalog` 2D Cartoon dễ thương (`CR-001`)
- **Description:** Vẽ toàn bộ nhân vật 2D Vector Cartoon kawaii (Mèo, Cún, Slime × 4 giai đoạn Trứng/Bé/Thiếu niên/Trưởng thành × 8 trạng thái Idle/Walk/Eat/Happy/Dragged/Sick/Sleep/Dead) + 4 món ăn, thuốc, bóng, 4 biểu cảm; gỡ bỏ `PixelSpriteCatalog.cs` (không để dead code).
- **Related Requirements:** FR-001, FR-006, FR-010, FR-011, FR-012, NFR-004
- **Dependencies:** T-012
- **Status:** `COMPLETED`

#### T-014 — Nâng cấp WPF Renderer sang `VectorDrawingFactory` & UI Cartoon (`CR-001`)
- **Description:** Tạo `VectorDrawingFactory.cs` (WPF `DrawingImage` `Freeze()`, gradient mềm, nét viền bo tròn, icon Tray anti-aliased), gỡ `PixelBitmapFactory.cs`, cập nhật `PetVisualControl`, `DesktopOverlayWindow`, `ManagementWindow`, `TrayIconService` sang phong cách 2D Vector Cartoon mượt mà.
- **Related Requirements:** FR-001, FR-006, FR-010, FR-011, FR-014, NFR-002, NFR-004
- **Dependencies:** T-013
- **Status:** `COMPLETED`

---

### CR-003 Tasks (29/12/2026 — Pet to hơn, đa góc nhìn & di chuyển 2D)

#### T-015 — Thêm `PetFacingAngle`, viết & khóa test `MultiAngleAndScaleTests.cs` (`CR-003`)
- **Description:** Mở rộng enum `PetFacingAngle` (`Front`, `ThreeQuarterFront`, `Side`, `Back`), thêm thuộc tính `FacingAngle` và `IsFalling` vào `PetRuntimeState`, tạo `MultiAngleAndScaleTests.cs` (`TC-035` → `TC-038`) và khóa lại `test-lock.md` (v3.0).
- **Related Requirements:** FR-001, FR-006, FR-009, NFR-004
- **Status:** `COMPLETED`

#### T-016 — Vẽ đủ 4 góc nhìn 2D Vector Cartoon & tăng kích thước pet (`CR-003`)
- **Description:** Nâng kích thước pet lên `84 / 104 / 124 / 148 px` (bóng `36px`), vẽ thủ công đủ 4 góc nhìn (`Front`, `ThreeQuarterFront`, `Side`, `Back`) cho cả 3 loài `Cat`, `Dog`, `Slime` × 4 giai đoạn × 8 trạng thái trong `VectorSpriteCatalog.cs`.
- **Related Requirements:** FR-001, FR-006, FR-009, NFR-004
- **Status:** `COMPLETED`

#### T-017 — Nâng cấp `DesktopWorldEngine` di chuyển 2D đa hướng & cập nhật WPF Renderer (`CR-003`)
- **Description:** Cho pet di chuyển 2 chiều (ngang, chéo lên/xuống, đi lên quay lưng, dừng quay mặt chính diện) với `FacingAngle` tự đồng bộ theo vector vận tốc; giữ rơi trọng lực khi thả tay kéo (`EndDrag`); nối `FacingAngle` qua `VectorDrawingFactory` và `PetVisualControl`.
- **Related Requirements:** FR-008, FR-009, FR-011, BR-010
- **Status:** `COMPLETED`

---

## Quality Gate — Step 05 (TASKS)

- [x] Tất cả yêu cầu bắt buộc (`FR-001` → `FR-014`, `NFR-001` → `NFR-006`) đều có task tương ứng (`T-001` → `T-011`).
- [x] Tất cả task có ID duy nhất.
- [x] Dependency giữa các task đã được xác định rõ.
- [x] Thứ tự triển khai hợp lý (Core + Tests trước, WPF Shell tích hợp sau).
- [x] Tiêu chí hoàn thành và phương pháp kiểm chứng đã xác định cho từng task.
- [x] Không có task ngoài phạm vi Spec.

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
