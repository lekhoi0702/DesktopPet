# TECHNICAL PLAN — 001-desktop-pet

- **Feature ID:** 001-desktop-pet
- **Giai đoạn:** Step 03 — PLAN
- **Phiên bản:** 1.1 (Cập nhật `CR-001`: Đồ họa 2D Vector / Cartoon dễ thương)
- **Ngày tạo:** 29/12/2026
- **Liên kết Spec:** `spec.md` (v1.0), `clarifications.md` (v1.0), `data-model.md` (v1.0)
- **Trạng thái:** WAITING_FOR_USER

---

## 1. Mục tiêu kỹ thuật & Kết quả khảo sát môi trường

### Hiện trạng môi trường đã xác minh
- **Workspace:** `D:\source\github\DesktopPet` (chưa có source code, dự án xây dựng mới từ đầu).
- **SDK & Runtime cài sẵn:** `.NET SDK 11.0.101`, gói targeting `Microsoft.WindowsDesktop.App.Ref` `10.0.16` (LTS) và `8.0.34` (LTS).
- **Local NuGet Cache đã có sẵn:** `Microsoft.NET.Test.Sdk 17.14.1`, `xunit 2.9.3`, `xunit.runner.visualstudio 3.1.4` → có thể build và chạy kiểm thử hoàn toàn offline.
- **Lưu ý môi trường:** Cần đặt `DOTNET_CLI_TELEMETRY_OPTOUT=1` khi chạy lệnh `dotnet` trong môi trường hạn chế quyền Registry.

### Quyết định công nghệ đã thống nhất cùng User
- **Ngôn ngữ & Framework:** C# / **WPF trên .NET 10 Windows Desktop (`net10.0-windows`)** cho tầng giao diện desktop, kết hợp thư viện lõi thuần **`.NET 10` (`net10.0`)** không phụ thuộc UI.
- **Lý do chọn:** Tối ưu tài nguyên chạy nền (`NFR-002`), hỗ trợ native Win32 cho click-through và chuyển đổi lớp cửa sổ `Always-on-top` ↔ `Nền dưới` (`FR-001`, `NFR-003`), render Pixel Art `NearestNeighbor` sắc nét chuẩn DPI (`NFR-004`), không cần tải dependency nặng bên ngoài.

---

## 2. Kiến trúc hệ thống (System Architecture)

Áp dụng kiến trúc phân tầng gọn nhẹ gồm **2 dự án ứng dụng + 1 dự án kiểm thử** trong giải pháp `DesktopPet.sln`:

```
DesktopPet.sln
├── src/
│   ├── DesktopPet.Core/          (Target: net10.0 — Pure Domain, Simulation, Physics, Storage, Pixel Atlas Data)
│   └── DesktopPet.App/           (Target: net10.0-windows, UseWPF=true, UseWindowsForms=true — Overlay, UI, Tray, Win32)
└── tests/
    └── DesktopPet.Tests/         (Target: net10.0 — xUnit Automated Test Suite cho toàn bộ Core + Contracts)
```

### Nguyên tắc tách lớp
1. **`DesktopPet.Core` (Không phụ thuộc WPF/Win32):**
   - Chứa toàn bộ **Business Rules (`BR-001` → `BR-011`)**, mô phỏng thời gian thực & offline (`PetSimulationService`), hành động chăm sóc (`PetCareService`), quản lý đàn pet & Sổ kỷ niệm (`PetRosterService`), vật lý di chuyển / kéo thả / giao tiếp cặp pet / mini-game ném bóng (`DesktopWorldEngine`), lưu trữ JSON an toàn (`JsonStateRepository`), bộ dữ liệu ma trận 2D Pixel Art (`PixelSpriteCatalog`), và các interface trừu tượng (`IClock`, `IAutoStartService`, `IScreenBoundsProvider`).
   - Toàn bộ thời gian chạy qua `IClock` (cho phép inject `FakeClock` trong test) → kiểm thử tất định 100%, không flaky!
2. **`DesktopPet.App` (WPF Desktop Shell & Windows Interop):**
   - **Overlay Window (`DesktopOverlayWindow`):** Cửa sổ trong suốt không khung phủ `WorkArea`, render toàn bộ pet, bong bóng thoại, hiệu ứng tim/biểu cảm và bóng mini-game bằng `Canvas` + `Image` (`BitmapScalingMode.NearestNeighbor`) từ cache `Frozen` `BitmapSource`.
   - **Quick Menu Popup (`PetContextMenu`):** Menu chuột phải ngay cạnh pet (xem chỉ số nhanh, chọn 1 trong 4 món ăn, Chữa bệnh, Ném bóng, Đưa vào Sổ kỷ niệm nếu đã chết, Mở bảng quản lý).
   - **Management Window (`ManagementWindow`):** Cửa sổ quản lý gọn nhẹ (Tab 1: Đàn Pet + nhận nuôi mới có cảnh báo hiệu năng `> 5` pet; Tab 2: Sổ kỷ niệm Memorial; Tab 3: Cài đặt Always-on-top & Khởi động cùng Windows).
   - **Windows Integration:** `Win32WindowInterop` (Always-on-top / Bottom z-order, `WS_EX_TOOLWINDOW`, `WS_EX_NOACTIVATE`), `TrayIconService` (`System.Windows.Forms.NotifyIcon`), `WindowsAutoStartService` (Registry `HKCU\...\Run`), `SingleInstanceGuard` (`Mutex` + `NamedPipeServerStream`).

---

## 3. Phân rã Module & Truy xuất yêu cầu (Plan Traceability)

| Plan ID | Module / Thành phần | Trách nhiệm kỹ thuật | Liên kết Spec |
| --- | --- | --- | --- |
| **PLAN-001** | `DesktopPet.Core.Models` | Định nghĩa `PetEntity`, `MemorialRecord`, `AppSettings`, `AppState`, `FoodCatalog`, `PetRuntimeState`, `BallRuntimeState`, `WorkAreaRect`. | FR-002, FR-003, FR-004, FR-012 |
| **PLAN-002** | `PetRosterService` | Nhận nuôi pet (validate tên `1..24` ký tự, 3 loài, khởi tạo `EGG`), kiểm tra cảnh báo hiệu năng khi `activeCount >= 5` (tạo pet thứ 6+), đưa pet đã chết vào `Memorials`. | FR-002, FR-012, BR-011, EX-008 |
| **PLAN-003** | `PetSimulationService` | Mô phỏng thời gian thực & offline rời rạc từng bước `1 phút` ảo (`BR-009`): miễn nhiễm `EGG`, suy giảm `Satiety` (`-4/h`), `Happiness` (`-3/h` hoặc `-6/h`), kích hoạt `IsSick` (`6h` đói `0` hoặc `Satiety≤10 & Happiness≤20`), giảm/hồi `Health`, xác định chính xác `DiedAtUtc`, xử lý đồng hồ chỉnh lùi (`elapsed < 0`). | FR-003, FR-013, BR-001..005, BR-009, EX-004, EX-006 |
| **PLAN-004** | `PetCareService` | Xử lý cho ăn 4 loại thức ăn (kiểm tra `isAlive`, `stage ≠ EGG`, `satiety < 100`, cooldown `3s`, giảm 50% EXP khi ốm), dùng Thuốc chữa ốm (`isSick → false`, `+25 Health`, `+5 EXP`), vuốt ve (`EGG`: `+10 EXP`/2s; đã nở: `+10 Vui`, `+5 EXP`/5s), và tự động tiến hóa 1 chiều theo mốc `30 / 150 / 400 EXP` (nở `EGG → BABY` khởi tạo `80/80/100`). | FR-004, FR-005, FR-006, FR-007, BR-006..008, EX-005, EX-007 |
| **PLAN-005** | `DesktopWorldEngine` | Vòng lặp thế giới (`Step(deltaSeconds, workArea, now)`): đi lại tự động dọc mép dưới `WorkArea`, kéo thả (`BeginDrag`, `UpdateDrag`, `EndDrag`) + trọng lực rơi xuống sàn, clamp tọa độ khi đổi màn hình (`BR-010`, `EX-003`), phát hiện 2 pet gần nhau `≤ 72px` (cooldown `30s`, `+3 Happiness`), bong bóng thoại tự ẩn `2–4s`, và mini-game Ném bóng (vật lý nảy + pet khỏe mạnh đuổi bắt → `+15 Vui`, `+12 EXP`, cooldown `15s`). | FR-008, FR-009, FR-010, FR-011, BR-008, BR-010, EX-003 |
| **PLAN-006** | `JsonStateRepository` | Lưu/nạp `AppState` từ JSON cục bộ với atomic write (`state.json.tmp` → `File.Move`), sao lưu file hỏng `state.corrupt.<ts>.json` và phục hồi an toàn không crash, chuẩn hóa clamp chỉ số khi nạp. | FR-013, NFR-005, EX-001 |
| **PLAN-007** | `VectorSpriteCatalog` & `VectorDrawingFactory` | Mô tả cảnh đồ họa vector 2D (`100×100` viewbox gồm ellipse, rounded rect, đường cong Bézier SVG path, tô chuyển màu dịu mắt, viền cartoon tròn) cho 3 loài (`Cat`, `Dog`, `Slime`) × 4 giai đoạn (`Egg`, `Baby`, `Teen`, `Adult`) × 8 trạng thái (`Idle`, `Walk`, `Eat`, `Happy`, `Dragged`, `Sick`, `Sleep`, `Dead`) + 4 món ăn, thuốc, bóng, 4 biểu cảm; chuyển sang `Frozen` WPF `DrawingImage` sắc nét vô hạn ở mọi DPI (`BitmapScalingMode.HighQuality`) và icon System Tray khử răng cưa. | FR-001, FR-006, FR-010, NFR-002, NFR-004 |
| **PLAN-008** | `DesktopOverlayWindow` & `Win32WindowInterop` | Cửa sổ WPF trong suốt không khung bao phủ `WorkArea`, click-through tự nhiên trên pixel alpha=0, `WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE` không cướp focus bàn phím, chuyển đổi `AlwaysOnTop` (`HWND_TOPMOST`) ↔ `DesktopBottom` (`HWND_BOTTOM` kèm chặn `WM_WINDOWPOSCHANGING` trồi lên), lắng nghe `SystemEvents.DisplaySettingsChanged`. | FR-001, NFR-001, NFR-003, EX-003 |
| **PLAN-009** | `TrayIconService`, `ManagementWindow`, `WindowsAutoStartService`, `SingleInstanceGuard` | System Tray đầy đủ menu, bảng Quản lý Pet / Nhận nuôi (có dialog xác nhận cảnh báo hiệu năng `> 5` pet) / Sổ kỷ niệm, menu chuột phải chăm sóc nhanh trên pet, Registry `HKCU\...\Run` bật/tắt khởi động cùng Windows, và `Mutex` + `NamedPipe` chặn mở trùng tiến trình. | FR-002, FR-012, FR-014, NFR-006, BR-011, EX-002 |

---

## 4. Chi tiết thiết kế kỹ thuật trọng yếu

### 4.1. Vòng lặp cập nhật & Hiệu năng (`NFR-002`)
- **Frame Loop (`30–60 FPS`, dùng `DispatcherTimer` 33ms ≈ 30 FPS mặc định cho nhẹ CPU, hoặc 16ms khi đang kéo thả / ném bóng):**
  - Tính `deltaSeconds` bị kẹp tối đa `0.1s` để tránh nhảy vị trí nếu hệ thống lag nhẹ.
  - Gọi `DesktopWorldEngine.Step(...)` cập nhật tọa độ, vật lý bóng, hoạt ảnh, bong bóng thoại và tương tác cặp pet.
  - Cập nhật `Canvas.Left`, `Canvas.Top` và đổi tham chiếu `Image.Source` (đã pre-render & `Freeze()`, không tạo object mới mỗi frame).
- **Simulation Tick (`10 giây`/lần):**
  - Gọi `PetSimulationService.SimulateElapsed(...)` theo `IClock.UtcNow` để cập nhật chỉ số và kiểm tra ốm/chết theo thời gian thực.
- **Auto-Save Loop (`60 giây`/lần + ngay sau mọi thao tác quan trọng: nhận nuôi, cho ăn, chữa bệnh, tiến hóa, đưa vào Sổ kỷ niệm, đổi cài đặt, và khi thoát app):**
  - Ghi `AppState` an toàn qua `JsonStateRepository`.
- **Khi ẩn pet (`PetsVisible = false`):**
  - Ẩn `DesktopOverlayWindow` và tạm dừng timer render để CPU gần như `0%`, vẫn giữ Simulation Tick nhẹ (hoặc tính bù khi hiện lại/đóng app).

### 4.2. Cơ chế Click-Through & Always-on-top / Nền dưới trên Windows (`FR-001`, `NFR-003`)
- `DesktopOverlayWindow`:
  - `WindowStyle="None"`, `AllowsTransparency="True"`, `Background="Transparent"`, `ShowInTaskbar="False"`, `ResizeMode="NoResize"`.
  - Khi `SourceInitialized`, áp dụng Win32 Extended Style: `WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE` (ẩn khỏi Alt+Tab và không cướp focus bàn phím khi người dùng tương tác trực tiếp với pet).
  - Vùng nền `Canvas` có `Background="{x:Null}"` → WPF hit-testing bỏ qua vùng rỗng, Windows tự cho mọi click/cuộn chuột xuyên xuống ứng dụng bên dưới; chỉ các `FrameworkElement` hiển thị pet, quả bóng và nút tương tác nhận sự kiện chuột.
  - Chuyển chế độ `AlwaysOnTop`: đặt `Topmost = true` và `SetWindowPos(hwnd, HWND_TOPMOST, ...)`.
  - Chuyển chế độ `DesktopBottom`: đặt `Topmost = false`, gọi `SetWindowPos(hwnd, HWND_BOTTOM, ...)` và hook `WndProc` xử lý `WM_WINDOWPOSCHANGING` để giữ cờ `SWP_NOZORDER` / đẩy về `HWND_BOTTOM`, đảm bảo cửa sổ overlay không tự nhảy lên che cửa sổ làm việc khi người dùng nhấp vào pet.

### 4.3. Mô phỏng Offline Tất định (`BR-009`, `EX-004`, `EX-006`)
- Hàm `PetSimulationService.SimulateElapsed(pet, nowUtc)`:
  1. Nếu `!pet.IsAlive`: giữ nguyên, không đổi chỉ số.
  2. Tính `elapsed = nowUtc - pet.LastUpdatedAtUtc`.
  3. Nếu `elapsed <= TimeSpan.Zero`: đặt `pet.LastUpdatedAtUtc = nowUtc` và kết thúc (chống đồng hồ chỉnh lùi `EX-006`).
  4. Nếu `pet.Stage == GrowthStage.Egg`: đặt `pet.LastUpdatedAtUtc = nowUtc` và kết thúc (`BR-002`).
  5. Chia `elapsed` thành các bước rời rạc `stepMinutes = 1.0` (và phần dư lẻ cuối cùng nếu có; với khoảng thời gian rất dài nhiều năm, dừng ngay vòng lặp ngay khi `IsAlive` trở thành `false` nên vòng lặp tối đa chỉ vài nghìn bước ~ `< 1ms`!).
  6. Trong mỗi bước `dtHours = dtMinutes / 60.0`:
     - Cập nhật `Satiety = Clamp(Satiety - 4.0 * dtHours, 0, 100)`.
     - Tính tốc độ giảm `Happiness`: `base = 3.0`, nếu `Satiety < 20.0 || IsSick` cộng thêm `3.0` (tổng `6.0/h`) → `Happiness = Clamp(Happiness - rate * dtHours, 0, 100)`.
     - Cập nhật `ZeroSatietyMinutes`: nếu `Satiety <= 0` cộng `dtMinutes`, ngược lại reset về `0`.
     - Kiểm tra điều kiện ốm (`BR-004`): nếu `!IsSick && (ZeroSatietyMinutes >= 360.0 || (Satiety <= 10.0 && Happiness <= 20.0))` → `IsSick = true`.
     - Cập nhật `Health` (`BR-005`):
       - Tính `healthDelta = 0`:
       - Nếu `Satiety <= 0`: `healthDelta -= 3.0 * dtHours`.
       - Nếu `IsSick`: `healthDelta -= 4.0 * dtHours`.
       - Nếu `!IsSick && Satiety >= 60.0 && Happiness >= 60.0`: `healthDelta += 2.0 * dtHours`.
       - `Health = Clamp(Health + healthDelta, 0, 100)`.
     - Nếu `Health <= 0`: đặt `Health = 0`, `IsAlive = false`, `DiedAtUtc = currentSimTime`, `LastUpdatedAtUtc = nowUtc`, dừng mô phỏng ngay!
  7. Sau vòng lặp, cập nhật `LastUpdatedAtUtc = nowUtc`.

### 4.4. Bảo mật, Dữ liệu & Xử lý lỗi
- Không lưu thông tin nhạy cảm, không kết nối mạng (`NFR-006`).
- Tên pet được `Trim()` và kiểm tra độ dài `1..24` ký tự tại boundary (`PetRosterService`).
- Auto-start Windows chỉ ghi/xóa khóa `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\DesktopPet` của tài khoản người dùng hiện tại, không cần UAC/Administrator.
- Mọi thao tác đọc/ghi file và Win32 interop được bọc xử lý lỗi cụ thể, ghi log xoay vòng gọn vào `%LOCALAPPDATA%\DesktopPet\app.log` và không làm treo/crash UI.

### 4.5. Thiết kế UI/UX (Đơn giản, rõ ràng, theo chủ đề Pixel Art)
- **Trên Desktop (`DesktopOverlayWindow`):**
  - Mỗi pet kích thước hiển thị lớn, rõ nét theo giai đoạn *(Cập nhật CR-003)*: `Egg` (`84×84`), `Baby` (`104×104`), `Teen` (`124×124`), `Adult` (`148×148`) — render vector mượt mà đa góc nhìn (`Front`, `ThreeQuarterFront`, `Side`, `Back`) kết hợp di chuyển 2D linh hoạt trên desktop.
  - Khi rê chuột hoặc chuột phải lên pet: mở **Menu nhanh gọn** ngay cạnh pet hiển thị Tên, Giai đoạn, 3 thanh chỉ số nhỏ (`No`, `Vui`, `Sức khỏe`) + thanh `EXP`, nút **Cho ăn (4 món)**, nút **Chữa bệnh** (chỉ bật khi ốm), nút **Ném bóng**, nút **Đưa vào Sổ kỷ niệm** (khi đã chết).
  - Bong bóng thoại phong cách khung pixel gọn phía trên pet, tự biến mất sau `3 giây`.
- **Cửa sổ Quản lý (`ManagementWindow`):**
  - 3 tab sạch sẽ, dễ thao tác:
    1. **Đàn Pet:** Danh sách tất cả pet hiện có (avatar pixel, tên, loài, giai đoạn, trạng thái Sống/Ốm/Chết, các chỉ số, nút thao tác nhanh) + Form **Nhận nuôi mới** (tên + chọn loài Mèo/Cún/Slime + hộp thoại xác nhận cảnh báo hiệu năng nếu đang có `≥ 5` pet).
    2. **Sổ kỷ niệm (Memorial):** Danh sách pet đã mất (tên, loài, giai đoạn cao nhất, ngày nhận nuôi, ngày mất).
    3. **Cài đặt:** Chuyển đổi `Always-on-top` / `Nền dưới`, bật/tắt `Khởi động cùng Windows`, hiển thị vị trí lưu dữ liệu.

---

## 5. Danh sách Dependencies

### Ứng dụng (`DesktopPet.Core` & `DesktopPet.App`)
- **0 package bên thứ ba** — sử dụng 100% thư viện chuẩn `.NET 10` (`System.Text.Json`, `WPF`, `System.Windows.Forms` cho `NotifyIcon`, `Microsoft.Win32` cho `Registry` & `SystemEvents`, Win32 P/Invoke `user32.dll`).

### Kiểm thử (`DesktopPet.Tests`)
- `Microsoft.NET.Test.Sdk` (`17.14.1`) — đã có sẵn trong local NuGet cache.
- `xunit` (`2.9.3`) — đã có sẵn trong local NuGet cache.
- `xunit.runner.visualstudio` (`3.1.4`) — đã có sẵn trong local NuGet cache.

---

## 6. Cấu trúc thư mục & Danh sách file dự kiến tạo

```
DesktopPet.sln
src/
  DesktopPet.Core/
    DesktopPet.Core.csproj
    Abstractions/
      IClock.cs
      IStateRepository.cs
      IAutoStartService.cs
    Models/
      Enums.cs
      FoodCatalog.cs
      PetEntity.cs
      MemorialRecord.cs
      AppSettings.cs
      AppState.cs
      RuntimeModels.cs
      ActionResult.cs
    Services/
      PetRosterService.cs
      PetSimulationService.cs
      PetCareService.cs
      DesktopWorldEngine.cs
    Storage/
      JsonStateRepository.cs
    Sprites/
      PixelSpriteFrame.cs
      PixelSpriteCatalog.cs
  DesktopPet.App/
    DesktopPet.App.csproj
    App.xaml
    App.xaml.cs
    Interop/
      Win32WindowInterop.cs
      WindowsAutoStartService.cs
      SingleInstanceGuard.cs
    Rendering/
      PixelBitmapFactory.cs
      PetVisualControl.xaml
      PetVisualControl.xaml.cs
    Services/
      TrayIconService.cs
      DesktopAppController.cs
    Windows/
      DesktopOverlayWindow.xaml
      DesktopOverlayWindow.xaml.cs
      ManagementWindow.xaml
      ManagementWindow.xaml.cs
tests/
  DesktopPet.Tests/
    DesktopPet.Tests.csproj
    TestDoubles/
      FakeClock.cs
    PetRosterServiceTests.cs
    PetSimulationServiceTests.cs
    PetCareServiceTests.cs
    DesktopWorldEngineTests.cs
    JsonStateRepositoryTests.cs
    PixelSpriteCatalogTests.cs
```

---

## 7. Chiến lược Build, Đóng gói & Rollback

- **Build & Test:**
  - `DOTNET_CLI_TELEMETRY_OPTOUT=1 dotnet build DesktopPet.sln`
  - `DOTNET_CLI_TELEMETRY_OPTOUT=1 dotnet test DesktopPet.sln`
- **Đóng gói chạy thử trên Windows:**
  - `dotnet publish src/DesktopPet.App/DesktopPet.App.csproj -c Release -r win-x64 --no-self-contained` (chạy trực tiếp bằng runtime `.NET 10 WindowsDesktop` đã cài sẵn, file nhẹ vài MB).
- **Chiến lược Rollback / An toàn dữ liệu:**
  - Dữ liệu người dùng chỉ nằm trong `%LOCALAPPDATA%\DesktopPet\state.json`; mỗi khi phát hiện file lỗi đều giữ bản sao `.corrupt.<timestamp>.json` trước khi tạo mới.
  - Khi tắt tùy chọn "Khởi động cùng Windows" hoặc gỡ app, xóa sạch khóa `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\DesktopPet`.

---

## 8. Đánh giá ảnh hưởng & Rủi ro kỹ thuật sơ bộ

- **Dự án mới:** Không ảnh hưởng hay gây regression tới source code hiện có.
- **Rủi ro chính cần kiểm soát:**
  1. Hành vi `DesktopBottom` trên Windows (đảm bảo bấm vào pet không làm overlay nhảy lên trên cửa sổ làm việc khác) → xử lý tường minh trong `Win32WindowInterop` bằng `WM_WINDOWPOSCHANGING`.
  2. Multi-monitor / thay đổi độ phân giải → lắng nghe `SystemEvents.DisplaySettingsChanged` và clamp lại toàn bộ tọa độ pet vào `WorkArea` mới.
  3. Chạy nhiều pet (`> 5` pet) → dùng `Frozen` `BitmapSource` dùng chung theo key `(species, stage, state, frame)` thay vì cấp phát bitmap riêng cho từng pet.

---

## 9. Quality Gate — Step 03 (PLAN)

- [x] Giải pháp kỹ thuật đã được xác định (`PLAN-001` → `PLAN-009`).
- [x] Công nghệ đã được thống nhất (C# / WPF `.NET 10 Windows Desktop` + `xUnit`).
- [x] Kiến trúc 2 lớp (`DesktopPet.Core` + `DesktopPet.App`) đã được xác định.
- [x] Các module, data model (`data-model.md`) và danh sách file cần tạo đã được xác định.
- [x] Các dependency (0 runtime 3rd-party; xUnit test packages đã xác minh có sẵn local cache) đã được xác định.
- [x] Các ràng buộc kỹ thuật và rủi ro sơ bộ đã được ghi nhận.
- [x] **User đã phê duyệt Plan để chuyển sang Step 04 — ANALYZE.** (29/12/2026 — User ủy quyền tự chủ toàn bộ các bước còn lại đến thành phẩm)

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
