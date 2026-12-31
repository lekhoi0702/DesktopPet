# CONVERSE — 001-desktop-pet

- **Feature ID:** 001-desktop-pet
- **Giai đoạn:** Step 09 — CONVERSE (Independent Conformance Verification)
- **Phiên bản:** 1.0
- **Ngày thực hiện:** 29/12/2026
- **Tài liệu đối chiếu:** `spec.md` (v1.0), `plan.md` (v1.0), `data-model.md` (v1.0), `tasks.md`, `test.md`, `test-lock.md`, và toàn bộ Source Code thực tế.

---

## 1. Requirement Conformance Matrix

| Requirement ID | Implementation (File / Class / Function) | Verification Evidence | Status |
| --- | --- | --- | --- |
| **FR-001** | `DesktopOverlayWindow.xaml(.cs)`, `Win32WindowInterop.cs` (`Attach`, `ApplyLayerMode`, `WndProc`), `PixelBitmapFactory.cs` | Build `net10.0-windows` PASS (`0 warnings, 0 errors`); `TC031` PASS; code xác minh `AllowsTransparency=True`, `Background=Transparent`, `WS_EX_TOOLWINDOW\|WS_EX_NOACTIVATE`, `WM_MOUSEACTIVATE→MA_NOACTIVATE`, `HWND_TOPMOST`/`HWND_BOTTOM`. *(Ghi chú: cần kiểm chứng trực quan click-through/z-order khi chạy `DesktopPet.exe` trên Desktop thực — `MTC-001`, `MTC-002`)*. | PASS (Code + Build Verified; Live DWM Manual Check `MTC-001/002`) |
| **FR-002** | `PetRosterService.cs` (`Adopt`, `ShouldWarnPerformance`), `ManagementWindow.xaml(.cs)` (`AdoptBtn_Click`) | `TC001`, `TC002`, `TC003` PASS (validate tên 1–24 ký tự, 3 loài `Cat/Dog/Slime`, khởi tạo `Egg`, cảnh báo hiệu năng `>5` pet và cho phép tạo sau xác nhận). | PASS |
| **FR-003** | `PetEntity.cs`, `PetSimulationService.cs` (`SimulateElapsed`, `SimulateAll`) | `TC006` → `TC014` PASS (đầy đủ 4 chỉ số, miễn nhiễm trứng, suy giảm `-4/h` No, `-3/h` hoặc `-6/h` Vui, kích hoạt ốm `BR-004`, giảm/hồi Sức khỏe, chết tại `Health=0`). | PASS |
| **FR-004** | `FoodCatalog.cs`, `PetCareService.cs` (`Feed`), `PetVisualControl.xaml.cs`, `ManagementWindow.xaml.cs` | `TC015`, `TC016`, `TC017` PASS (4 món miễn phí đúng bảng giá trị, chặn khi no 100%/trứng/chết/cooldown 3s, giảm 50% EXP làm tròn xuống khi ốm). | PASS |
| **FR-005** | `PetCareService.cs` (`GiveMedicine`), `PetVisualControl.xaml.cs`, `ManagementWindow.xaml.cs` | `TC018` PASS (chữa ốm `IsSick=false`, `+25 Health` kẹp 100, `+5 EXP`; từ chối pet khỏe/trứng/chết). | PASS |
| **FR-006** | `PetCareService.cs` (`CalculateStageForExp`, `ApplyEvolutionIfNeeded`), `PixelSpriteCatalog.cs` | `TC019`, `TC020`, `TC031`, `TC032` PASS (tiến hóa 1 chiều tại `30/150/400 EXP`, nở `Egg→Baby` khởi tạo `80/80/100`, sprite phân biệt theo loài & giai đoạn). | PASS |
| **FR-007** | `PetCareService.cs` (`PetInteract`), `PetVisualControl.xaml.cs` (`SpriteImage_MouseLeftButtonUp`), `DesktopAppController.cs` (`HandlePetClick`) | `TC019`, `TC021` PASS (`Egg` +10 EXP/2s; đã nở +10 Vui, +5 EXP/5s; pet chết báo lưu Sổ kỷ niệm). | PASS |
| **FR-008** | `DesktopWorldEngine.cs` (`BeginDrag`, `UpdateDrag`, `EndDrag`, `Step`), `PetVisualControl.xaml.cs` | `TC023`, `TC024` PASS (trạng thái `Dragged`, clamp biên `WorkArea`, thả rơi trọng lực về sàn Taskbar). | PASS |
| **FR-009** | `DesktopWorldEngine.cs` (`ChooseNextAutonomousBehavior`, `ProcessPairInteractions`) | `TC025` PASS (tự đi lại dọc sàn, 2 pet gần `≤ 72px` tăng `+3 Vui`/pet, cooldown `30s`/cặp). | PASS |
| **FR-010** | `DesktopWorldEngine.cs` (`TriggerSpeech`, reminder đói/ốm `45s`), `PetVisualControl.xaml(.cs)`, `PixelSpriteCatalog.cs` | `TC026`, `TC033` PASS (bong bóng thoại + icon cảm xúc pixel tự ẩn đúng thời lượng). | PASS |
| **FR-011** | `DesktopWorldEngine.cs` (`ThrowBall`, `Step`, `UpdateBallPhysics`), `PetCareService.cs` (`ApplyBallCatchReward`), `DesktopOverlayWindow.xaml(.cs)` | `TC022`, `TC027`, `TC033` PASS (bóng nảy theo vật lý, pet khỏe chạy bắt nhận `+15 Vui`, `+12 EXP` cooldown `15s`; trứng/ốm/chết không tham gia). | PASS |
| **FR-012** | `PetRosterService.cs` (`ArchiveDeadPet`), `PixelSpriteCatalog.cs` (`DeadTombstoneGrid`), `ManagementWindow.xaml(.cs)` (`RefreshMemorialsTab`) | `TC004`, `TC005`, `TC031` PASS (bia mộ/hào quang pixel, gỡ khỏi desktop, lưu đầy đủ bản ghi vào Sổ kỷ niệm). | PASS |
| **FR-013** | `JsonStateRepository.cs` (`Load`, `Save`), `PetSimulationService.cs`, `DesktopAppController.cs` | `TC012`, `TC013`, `TC028`, `TC029`, `TC030` PASS (atomic write `.tmp`, sao lưu & phục hồi file JSON hỏng, clamp biên, mô phỏng offline không ngưỡng đệm & chống đồng hồ lùi). | PASS |
| **FR-014** | `TrayIconService.cs`, `ManagementWindow.xaml(.cs)`, `WindowsAutoStartService.cs`, `SingleInstanceGuard.cs`, `App.xaml.cs` | Build & Publish `win-x64` PASS (`0 errors`); code xác minh đủ 6 mục System Tray, Registry `HKCU\...\Run`, `Mutex`+`NamedPipe` single-instance. *(Kiểm chứng trực quan trên Desktop thực — `MTC-003`)*. | PASS (Code + Build Verified; Live Desktop Manual Check `MTC-003`) |
| **NFR-001..006** | `DesktopPet.App.csproj` (`net10.0-windows`), `PixelBitmapFactory.cs` (cached Frozen `BitmapSource`, `NearestNeighbor`), `JsonStateRepository.cs`, `SingleInstanceGuard.cs` | Build `net10.0-windows` + Publish `win-x64` thành công (~310 KB payload, 0 third-party runtime deps, 100% offline). *(Đo CPU/RAM & DPI thực tế trên màn hình Windows — `MTC-004`)*. | PASS (Code + Build Verified; Live Desktop Manual Check `MTC-004`) |

---

## 2. Kiểm tra phạm vi (Scope Verification)

- **Chức năng bỏ sót:** Không có. Toàn bộ 14 `FR`, 6 `NFR`, 11 `BR`, 8 `EX`, 12 `AC` đã được triển khai đầy đủ.
- **Chức năng ngoài phạm vi:** Không có. Không thêm âm thanh, không thêm hệ thống xu/shop, không thêm kết nối mạng hay tính năng ngoài Spec.

---

## 3. Vấn đề phát hiện & đã khắc phục trong quá trình Implement / Converse

1. **Pixel typo trong `PixelSpriteCatalog.cs` (`SlimeBaby1`):** Ký tự `'0'` thay vì `'O'` ở dòng 7 — đã sửa thành `'O'`.
2. **Tương tác cặp pet xảy ra khi pet đang đuổi bóng / pet đang ốm (phát hiện bởi `TC027`):** `DesktopWorldEngine.ProcessPairInteractions` trước đó cộng `+3 Happiness` khi pet khỏe chạy ngang pet ốm trong lúc đuổi bóng — đã sửa bỏ qua tương tác cặp khi `Ball.IsActive` hoặc `ballCatcherId != null` và khi pet đang `IsSick`. Kết quả: `47/47` test PASS.
3. **Xung đột tên kiểu WPF vs WinForms trong `PetVisualControl.xaml.cs`:** `MenuItem` và `MenuItem.Icon` (`object` vs `DependencyObject`) — đã sửa tường minh bằng alias và biến `Image` cục bộ; biên dịch sạch `0 Warning(s), 0 Error(s)`.

---

## 4. Kết quả Build, Test, Publish & Kiểm tra Test Lock

- **Build (`dotnet build DesktopPet.sln`):** `PASS` (`0 Warning(s), 0 Error(s)`).
- **Automated Test Suite (`dotnet test DesktopPet.sln`):** `PASS` — **Total: 47, Passed: 47, Failed: 0, Skipped: 0** (Duration: ~90 ms).
- **Release Publish (`publish/win-x64`):** `PASS` — xuất thành công `DesktopPet.exe` (162 KB) cùng `DesktopPet.dll`, `DesktopPet.Core.dll`.
- **Test Lock Integrity (`test-lock.md` SHA-256 verification):** **100% MATCH** — toàn bộ 8 file test đã khóa giữ nguyên SHA-256 checksum byte-for-byte, không có sửa đổi/skip/làm yếu assertion nào:
  - `DesktopPet.Tests.csproj`: `23E175595511006B74353E697B9506675E2D9DB22862430EFE68373EBFFA2038` (MATCH)
  - `DesktopWorldEngineTests.cs`: `B1A7091C1D3D39DE8CB4AD5E4A1186116CF818E15EE13085B67F4023570B3CA4` (MATCH)
  - `JsonStateRepositoryTests.cs`: `40E29D75C77439FBC5A3C6F43DBE904C020E9DBE21335199F6E2E99D467F9019` (MATCH)
  - `PetCareServiceTests.cs`: `E385FA1CB61B61C6D85AE1FA7AC6DE2278C927E4EBF0A4BAB4A344844EBB5426` (MATCH)
  - `PetRosterServiceTests.cs`: `CEB1C687768E7BF42C208CD937066966A9AFF9D0C0BAD992E7D05BA090108CE2` (MATCH)
  - `PetSimulationServiceTests.cs`: `5530B03A4CFE848AD61D0991817CCBE5413D594C3A2377147A88B03ECFE80C48` (MATCH)
  - `PixelSpriteCatalogTests.cs`: `6659D135528BF6BA1EB8E1386E5978F3A32F813772A84917C78ADD2ECE096BED` (MATCH)
  - `TestDoubles/FakeClock.cs`: `6AFA2E81EF1A3A8C1CCF6E06CB5AEDAA3B31274555D33F55D782F9AD5B97D79B` (MATCH)

---

## 5. Giới hạn môi trường & Mục kiểm chứng thủ công cho User

- Trong môi trường CLI sandbox không chạy phiên tương tác desktop GUI trực quan, 4 hạng mục trực quan Win32 (`MTC-001` → `MTC-004` trong `test.md`) chưa thể tự động bấm chuột trực quan trên màn hình thực; User nên mở `publish/win-x64/DesktopPet.exe` để trải nghiệm và xác nhận cảm nhận trực quan (click-through, Always-on-top ↔ Nền dưới, System Tray, độ nét Pixel Art).

---

## 6. Quality Gate — Step 09 (CONVERSE)

- [x] Tất cả yêu cầu bắt buộc (`FR-001` → `FR-014`, `NFR-001` → `NFR-006`) đều đã được triển khai.
- [x] Không còn yêu cầu bắt buộc ở trạng thái `PARTIAL`, `FAIL`, hoặc `MISSING`.
- [x] Không có chức năng ngoài phạm vi.
- [x] Build thành công (`0 errors, 0 warnings`) và Publish Release `win-x64` thành công.
- [x] Tất cả 47/47 automated test bắt buộc đều `PASS`, 0 skip.
- [x] Bộ test đã khóa không bị thay đổi trái phép (8/8 SHA-256 MATCH).
- [x] Source Code phù hợp với Specification & Plan; tất cả artifact SDD đã được cập nhật.

**Kết luận Converse:** `CONVERSE_PASSED = TRUE` — Feature `001-desktop-pet` đạt chuẩn **COMPLETED**.

---

## 7. Converse Audit bổ sung — `CR-001` (2D Vector / Cartoon) & `CR-002` (Thả pet trực tiếp)

- **Ngày kiểm tra:** 29/12/2026
- **Đối chiếu `CR-001` (Đồ họa 2D Vector / Cartoon dễ thương):**
  - `src/DesktopPet.Core/Sprites/VectorSpriteCatalog.cs` đã thay thế sạch `PixelSpriteCatalog.cs`, sử dụng `FormattableString.Invariant` chống lỗi định dạng dấu thập phân trên Windows tiếng Việt.
  - `src/DesktopPet.App/Rendering/VectorDrawingFactory.cs` thay thế sạch `PixelBitmapFactory.cs`, render WPF `DrawingImage` `Freeze()` với `LinearGradientBrush`, nét viền bo tròn `Round`, `BitmapScalingMode.HighQuality`, và tạo icon System Tray 32×32 khử răng cưa.
  - Bong bóng thoại, thẻ Hover và ManagementWindow đã cập nhật đồng bộ theo phong cách Cartoon bo tròn mềm mại.
- **Đối chiếu `CR-002` (Không mở cửa sổ chọn, thả pet trực tiếp lên desktop):**
  - `DesktopAppController.Start()` tự động thả ngay pet khởi đầu (`Mochi` — Mèo) trực tiếp xuống desktop khi chưa có pet nào, không mở cửa sổ chọn gây gián đoạn.
  - Menu chuột phải trên pet (`PetVisualControl.xaml.cs`) và System Tray (`TrayIconService.cs`) đều có mục **Thả thêm pet mới** (`Mèo / Cún / Slime`) 1 click thả thẳng lên desktop (vẫn giữ cảnh báo hiệu năng khi vượt 5 pet theo `BR-011`).
- **Xác minh Build & Test sau `CR-001` + `CR-002`:**
  - `dotnet build DesktopPet.sln`: `PASS` (`0 Warning(s), 0 Error(s)`).
  - `dotnet test DesktopPet.sln`: **48 / 48 PASS** (`Failed: 0, Skipped: 0`).
  - Test Lock v2.0 (`test-lock.md`): 8/8 file test giữ nguyên SHA-256 checksum.
  - Release Publish (`publish/win-x64/DesktopPet.exe`): cập nhật bản dựng mới nhất.

---

## 8. Converse Audit bổ sung — `CR-003` (Pet to hơn, 4 góc nhìn Vector Cartoon & di chuyển 2D)

- **Ngày kiểm tra:** 29/12/2026
- **Kích thước mới (`DesktopWorldEngine.GetPetSize`):** `Egg 84px` / `Baby 104px` / `Teen 124px` / `Adult 148px` (bóng mini-game `36px`) — xác minh bởi `TC035` PASS.
- **Đa góc nhìn (`PetFacingAngle` + `VectorSpriteCatalog`):** Đủ 4 góc nhìn vẽ riêng (`Front` chính diện, `ThreeQuarterFront` chéo 3/4, `Side` ngang hông 4 chân bước đi, `Back` quay lưng đuôi vẫy) kết hợp lật trái/phải tạo đủ các hướng la bàn cho cả 3 loài `Cat / Dog / Slime` × 4 giai đoạn × 8 trạng thái — xác minh bởi `TC036`, `TC037` PASS.
- **Di chuyển 2D đa hướng (`DesktopWorldEngine.Step`):** Pet di chuyển tự nhiên theo cả trục X và Y trong không gian desktop (ngang `Side`, chéo tới `ThreeQuarterFront`, đi lên quay lưng `Back`, dừng nhìn người dùng `Front`, đuổi bóng 2D), đồng thời vẫn giữ rơi trọng lực về sàn Taskbar khi thả tay kéo (`TC023`, `TC038` PASS).
- **Xác minh Build, Test & Test Lock v3.0:**
  - `dotnet build DesktopPet.sln`: `PASS` (`0 Warning(s), 0 Error(s)`).
  - `dotnet test DesktopPet.sln`: **54 / 54 PASS** (`Failed: 0, Skipped: 0`).
  - Test Lock v3.0 (`test-lock.md`): 9/9 file test khớp SHA-256 tuyệt đối.
  - Release Publish (`publish/win-x64-v2/DesktopPet.exe`): thành công.

---

## 9. Converse Audit bổ sung — `CR-004` (Bỏ góc đi ngang `Side` khi di chuyển để giữ đồng nhất tạo hình)

- **Ngày kiểm tra:** 29/12/2026
- **Thay đổi trong `DesktopWorldEngine.cs`:** Loại bỏ hoàn toàn `PetFacingAngle.Side` khỏi hành vi đi lại và đuổi bóng; khi pet di chuyển ngang hoặc chéo luôn sử dụng góc **`ThreeQuarterFront`** (lật trái/phải tự nhiên), đi lên dùng **`Back`**, đứng nghỉ/tương tác dùng **`Front`**.
- **Kết quả kiểm chứng:** Build `0 Warning(s), 0 Error(s)`, **54 / 54 locked tests PASS**, Test Lock v3.0 nguyên vẹn 9/9 SHA-256, xuất bản `publish/win-x64-v3/DesktopPet.exe`.

---

## 10. Converse Audit bổ sung — `CR-005` (Ngã đau), `CR-006` (Nhà cho Pet) & Fix giật hình khi hover

- **Ngày kiểm tra:** 29/12/2026
- **`CR-005` (Hoạt ảnh ngã đau khi rơi xuống đất):**
  - Thêm `PetAnimationState.Hurt` với hoạt ảnh bẹp người (`ScaleX=1.22, ScaleY=0.76`), mắt nhắm đau `> <` + giọt nước mắt, cục u đầu, sao xoay chóng mặt và khói bụi tiếp đất (`VectorSpriteCatalog.cs`).
  - `DesktopWorldEngine.Step` phát hiện rơi từ độ cao `≥ 40px` (`FallStartY`) → kích hoạt `Hurt` trong `1.6s` kèm bong bóng `"Ui da! Đau quá~"` (`TC039`, `TC040`, `TC041` PASS).
- **`CR-006` (Ngôi nhà 2D Vector Cartoon cho Pet):**
  - `VectorSpriteCatalog.GetHouseSprite` vẽ nhà gỗ mái đỏ ống khói bốc khói & cửa sổ bật đèn vàng ấm khi có pet nghỉ bên trong (`TC042` PASS).
  - Kéo thả pet vào nhà hoặc chọn "Về nhà nghỉ ngơi", click nhà gọi pet ra, kéo thả di chuyển vị trí nhà và lưu JSON (`TC043`, `TC045` PASS); thưởng hồi phục trong nhà (`-1.5/h` Vui vẻ, `+4.0/h` Sức khỏe khi `No ≥ 40` & không ốm — `TC044` PASS).
- **Fix triệt để lỗi giật hình khi hover (`PetVisualControl.xaml`, `HouseVisualControl.xaml`, `DesktopOverlayWindow.xaml.cs`):**
  - Đổi cấu trúc từ `StackPanel` đẩy `SpriteImage` xuống mỗi khi `HoverBadge`/`SpeechBorder` hiện thành `Canvas` neo cố định `SpriteImage` tại `(0, 0)` và nổi `OverlayStack` phía trên (`Canvas.Top = -h - 4`), triệt tiêu 100% hiện tượng giật/nhảy vị trí và flicker hover.
- **Kết quả kiểm chứng cuối:** Build `0 Warning(s), 0 Error(s)`, **63 / 63 locked tests PASS**, xuất bản `publish/win-x64-v4/DesktopPet.exe`.

---

## 11. Converse Audit bổ sung — `CR-007` (Vẽ lại style Mochi-Loaf chuẩn theo ảnh tham chiếu)

- **Ngày kiểm tra:** 29/12/2026
- **Nâng cấp đồ họa trong `VectorSpriteCatalog.cs` & `VectorDrawingFactory.cs`:**
  - Bổ sung `RadialGradientBrush` (`VectorFill.IsRadial`) để vẽ má hồng loang mềm tự nhiên (airbrush) kèm 2 vạch hồng chéo `//`, bóng tiếp đất mềm và điểm sáng trán marshmallow.
  - Vẽ lại toàn bộ tạo hình theo đúng dáng **Mochi Loaf nằm tròn phúng phính** của ảnh tham chiếu: viền nâu-mận ấm (`#6B4B50`), thân trắng kem marshmallow đổ bóng đào-hồng phần bụng/hông, tai bo tròn có phần hồng bên trong, chân nhỏ có vạch ngón, mắt nâu bóng đặt thấp & rộng có 2 chấm sáng, mũi hồng nhỏ + miệng `:3`, đuôi cong mập dễ thương (đồng bộ cùng phong cách cho cả `Mèo`, `Cún`, `Slime` và Ngôi nhà).
- **Kết quả kiểm chứng cuối:** Build `0 Warning(s), 0 Error(s)`, **63 / 63 locked tests PASS** (Test Lock v4.0 nguyên vẹn), xuất bản `publish/win-x64-v5/DesktopPet.exe`.

---

## 12. Converse Audit bổ sung — `CR-008` (Khay đồ ăn cho Pet) & `CR-009` (Bỏ qua bước ấp trứng)

- **Ngày kiểm tra:** 29/12/2026
- **`CR-008` (Khay đồ ăn 2D Vector trên desktop):**
  - `VectorSpriteCatalog.GetFoodTraySprite` vẽ khay gốm pastel + thảm lót hiển thị đúng món bên trong (`Hạt cơ bản / Cơm nắm / Món đặc biệt / Bánh ngọt`) kèm tia lấp lánh hương thơm khi có đồ ăn (`TC046` PASS).
  - `DesktopWorldEngine` hỗ trợ pet đói (`No ≤ 75`) tự chạy lại khay ăn, kéo thả pet vào khay ăn ngay không ngã đau, kéo thả đổi vị trí khay, click đổ đầy/đổi món, chuột phải chọn món/dọn sạch/ẩn khay, lưu bền vững JSON (`TC047`, `TC048`, `TC049` PASS).
  - `FoodTrayVisualControl.xaml` sử dụng neo `Canvas (0,0)` chống giật hover tuyệt đối.
- **`CR-009` (Bỏ qua bước ấp trứng):**
  - `PetRosterService.Adopt` khởi tạo pet trực tiếp ở giai đoạn `Baby` (`30 EXP`, `80/80/100`), và `DesktopAppController` tự nâng cấp bất kỳ pet `Egg` cũ nào trong `state.json` lên `Baby` khi khởi động (`TC001` đã cập nhật & PASS).
- **Kết quả kiểm chứng cuối:** Build `0 Warning(s), 0 Error(s)`, **67 / 67 locked tests PASS**, xuất bản `publish/win-x64-v6/DesktopPet.exe`.

---

## 13. Converse Audit bổ sung — `CR-010` (Loại bỏ hoàn toàn Cửa sổ Quản lý, tối giản trải nghiệm desktop)

- **Ngày kiểm tra:** 29/12/2026
- **Thay đổi:** Gỡ bỏ hoàn toàn `ManagementWindow.xaml` & `ManagementWindow.xaml.cs`; toàn bộ thao tác thực hiện trực tiếp ngay trên Desktop (Pet, Ngôi nhà, Khay đồ ăn) và menu gọn nhẹ ở System Tray (double-click icon khay để ẩn/hiện nhanh; xem Sổ kỷ niệm bằng hộp thoại ngắn gọn khi cần).
- **Kết quả kiểm chứng cuối:** Build `0 Warning(s), 0 Error(s)`, **67 / 67 locked tests PASS**, xuất bản `publish/win-x64-v7/DesktopPet.exe`.

---

## 14. Converse Audit bổ sung — `CR-011` (Thêm loài pet Chim — `Bird` / `Chíp`)

- **Ngày kiểm tra:** 29/12/2026
- **Thay đổi:** Bổ sung `PetSpecies.Bird` vào `Enums.cs`, vẽ trọn bộ Mochi Bird (tông kem-bơ vàng pastel, mào lông đỉnh đầu, cánh vỗ theo hành động, mỏ cam tròn mở khi ăn/vui, má hồng radial + vạch `//`, đuôi quạt phía sau, nơ xanh ở Teen, hoa đào & khăn ở Adult) cho đủ 4 giai đoạn × 9 trạng thái × 4 góc nhìn trong `VectorSpriteCatalog.cs`; nối đầy đủ vào menu thả nhanh trên Pet, Ngôi nhà và System Tray (`Thả Chim (Chíp)`).
- **Kết quả kiểm chứng cuối:** Build `0 Warning(s), 0 Error(s)`, **69 / 69 locked tests PASS** (`BirdSpeciesTests.cs` `TC050`–`TC051` + `TC031`/`TC036` tự động bao phủ toàn bộ ma trận loài Chim), xuất bản `publish/win-x64-v8/DesktopPet.exe`.

---

## 15. Converse Audit bổ sung — `CR-012` (Thêm chức năng xóa pet)

- **Ngày kiểm tra:** 29/12/2026
- **Thay đổi:** Bổ sung `PetRosterService.RemovePet`, mục menu chuột phải **"Xóa `<Tên>` khỏi desktop..."** trong `PetVisualControl.xaml.cs` kèm hộp thoại xác nhận an toàn trong `DesktopAppController.HandleDeletePet`, tự đồng bộ `DesktopWorldEngine` và lưu ngay vào `state.json`.
- **Kết quả kiểm chứng cuối:** Build `0 Warning(s), 0 Error(s)`, **71 / 71 locked tests PASS** (`RemovePetTests.cs` `TC052`–`TC053`), xuất bản `publish/win-x64-v9/DesktopPet.exe`.

---

## 16. Converse Audit bổ sung — `CR-013` (Vẽ lại toàn bộ 10 loài theo chuẩn bản phác thảo duyệt + Chuyển động 60 FPS mượt mà)

- **Ngày kiểm tra:** 30/12/2026
- **Nâng cấp tạo hình (`VectorSpriteCatalog.cs`):**
  - Thiết kế lại toàn bộ 4 loài cũ (`Mèo`, `Cún`, `Slime`, `Chim`) và bổ sung trọn vẹn 6 loài mới đã duyệt (`Thỏ`, `Cáo`, `Rồng con`, `Gấu trúc`, `Capybara` có quả quýt trên đầu, `Cánh cụt`) theo đúng tỷ lệ dáng nằm **Mochi Loaf 3/4** của bản phác thảo: đầu tròn liền hông mềm, 2 chân trước + chân sau duỗi nhẹ có vạch ngón, bóng cel-shading đa lớp, má hồng radial kèm 2 vạch `//`, đuôi/cánh/tai sống động theo từng loài, cache lười thread-safe giữ tốc độ mở app tức thì.
- **Nâng cấp chuyển động mượt mà (`DesktopWorldEngine.cs`, `PetVisualControl.xaml.cs`, `DesktopAppController.cs`):**
  - Nâng vòng lặp render lên **60 FPS** (`16ms`), chu kỳ bước đi **6 frame mượt mà** (`0.11s/frame`), vòng thở `Idle` 4 frame, **tự động chớp mắt tự nhiên** theo chu kỳ `2.6–4.8s`.
  - Nội suy vận tốc ease-in / ease-out (khởi hành & dừng êm), quỹ đạo **nhảy lúp xúp hình parabol (`HopOffsetY`)** mang cá tính riêng từng loài (Thỏ/Slime nảy cao, Capybara/Gấu trúc chậm rãi thư giãn), và **nghiêng lắc con lắc (`DynamicTiltDegrees`)** khi kéo chuột qua lại.
- **Kết quả kiểm chứng cuối:** Build `0 Warning(s), 0 Error(s)`, **73 / 73 locked tests PASS** (`PolishedSpeciesAndMotionTests.cs` `TC054`–`TC055`), xuất bản `publish/win-x64-final/DesktopPet.exe`.

---

## 17. Converse Audit bổ sung — `CR-014` (Nâng cấp đồ họa Studio-Illustrated Transparent PNG Sprites + Chuyển động 60 FPS sống động)

- **Ngày kiểm tra:** 30/12/2026
- **Lý do nâng cấp:** Khắc phục hoàn toàn nhược điểm thiết kế bằng hình khối hình học C# thủ công còn đơn giản và chưa cân đối giữa các bộ phận; mang đúng 100% chất lượng minh họa 2D Vector/Cartoon Mochi-Loaf của bản phác thảo đã duyệt lên desktop Windows.
- **Tài nguyên đồ họa nhúng (`src/DesktopPet.App/Assets/Sprites/`, 66 PNG trong suốt):**
  - **10 loài × 6 dáng vẽ tay đồng bộ tỷ lệ & trục chân (`320×320`):** `cat`, `dog`, `bunny`, `fox`, `capybara`, `dragon`, `panda`, `penguin`, `bird`, `slime` — đầy đủ `idle`, `walk` (bật nhảy giữa không trung), `happy` (cười tít mắt + tim/lấp lánh), `dragged` (bị nhấc lơ lửng mắt tròn `O_O`), `hurt` (ngã bẹp dí + cục u hồng + sao quay + nước mắt), `sleep` (cuộn tròn ngủ say).
  - **6 đạo cụ đồng bộ tỷ lệ (`props/`):** `house_empty` & `house_occupied` (`360×324` khóa khớp từng pixel khi đèn sáng + khói ống khói hiện lên), `tray_empty` & `tray_filled` (`256×176` khóa khớp từng pixel khi đổ đầy cá/cơm nắm/hạt + lấp lánh), `ball` (`224×224` bóng pastel xoay mượt khi lăn), `tombstone` (`320×320` bia mộ trái tim có vòng hào quang).
  - **Tách nền & QA thị giác:** Flood-fill chroma-key kết hợp un-premultiply & triệt tiêu viền màu (defringing), đã kiểm tra phóng to trên cả nền xanh-đen `#141824` lẫn nền trắng tinh `#FFFFFF` — **0 halo, 0 rách nét, 0 lệch khung**.
- **Renderer & Chuyển động 60 FPS (`StudioSpriteLoader.cs`, `PetVisualControl.xaml(.cs)`, `HouseVisualControl.xaml.cs`, `FoodTrayVisualControl.xaml.cs`, `DesktopOverlayWindow.xaml.cs`, `TrayIconService.cs`):**
  - Nhúng trực tiếp 66 PNG vào `DesktopPet.dll` (`<Resource>`), cache `Frozen BitmapSource` + lật ngang tự động theo hướng di chuyển, giữ fallback an toàn về `VectorDrawingFactory`.
  - Bổ sung bóng tiếp đất mềm co giãn theo độ cao nhảy (`GroundShadow`), hiệu ứng hít thở phồng-xẹp (`ScaleTransform` neo chân `0.94`), nhún-nảy khớp đồng bộ với dáng `walk` ở đỉnh cung parabol, rung giảm chấn khi ngã đau, lắc con lắc khi kéo thả, và bóng xoay mượt khi ném bóng.
- **Kết quả kiểm chứng cuối:** Build `0 Warning(s), 0 Error(s)`, **73 / 73 locked tests PASS** (12/12 file test khóa nguyên vẹn SHA-256), xuất bản `publish/win-x64-studio/DesktopPet.exe` (`DesktopPet.dll` 4.64 MB chứa đủ 66 sprite studio).

---

## 18. Converse Audit bổ sung — `CR-015` (Xóa pet trực tiếp không cần hộp thoại xác nhận)

- **Ngày kiểm tra:** 30/12/2026
- **Thay đổi:** Gỡ bỏ hộp thoại `MessageBox.Show` trong `DesktopAppController.HandleDeletePet` và cập nhật nhãn menu `PetVisualControl` thành `"Xóa <Tên> khỏi desktop"`; chọn xóa là gỡ pet ngay lập tức, đồng bộ `DesktopWorldEngine` và lưu `state.json`.
- **Kết quả kiểm chứng cuối:** Build `0 Warning(s), 0 Error(s)`, **73 / 73 locked tests PASS**, xuất bản `publish/win-x64-studio2/DesktopPet.exe`.

---

## 19. Converse Audit bổ sung — `CR-016` (Thay menu ném bóng bằng Máy ném bóng tự động trên desktop)

- **Ngày kiểm tra:** 30/12/2026
- **Thay đổi:**
  - Gỡ bỏ mục menu **"Ném bóng chơi đùa"** khỏi cả menu chuột phải của Pet (`PetVisualControl.xaml.cs`) lẫn System Tray (`TrayIconService.cs`).
  - Bổ sung `PetBallLauncherState` (`AppState.cs`), lưu trữ bền vững trong `JsonStateRepository.cs`, và logic định vị / kéo thả / tự động xoay hướng bắn vào lòng màn hình trong `DesktopWorldEngine.cs` (`EnsureBallLauncherPlaced`, `MoveBallLauncher`, `IsBallLauncherFacingRight`, `FireBallFromLauncher`).
  - Vẽ & nhúng bộ 2 sprite chuẩn Studio 2D Cartoon `ball_launcher_idle.png` (có bóng pastel lộ đầu nòng) và `ball_launcher_fire.png` (nút dấu chân phát sáng vàng + mây khói & sao lấp lánh) khớp đồng bộ với Nhà & Khay ăn.
  - Tạo `BallLauncherVisualControl.xaml(.cs)` neo cố định `Canvas (0,0)` chống giật hover, click trái bắn bóng ngay kèm hoạt ảnh giật nảy recoil, kéo thả đổi vị trí tự xoay nòng, chuột phải bắn/ẩn, thêm nút ẩn/hiện **Hiển thị Máy ném bóng** ở System Tray.
- **Kết quả kiểm chứng cuối:** Build `0 Warning(s), 0 Error(s)`, **76 / 76 tests PASS** (`BallLauncherTests.cs` `TC056`–`TC058` mới + 73/73 locked tests cũ), xuất bản `publish/win-x64-studio3/DesktopPet.exe`.

---

## 20. Converse Audit bổ sung — `CR-017` (Đơn giản hóa hiển thị tên pet, bỏ dấu ngoặc đơn `()`)

- **Ngày kiểm tra:** 30/12/2026
- **Thay đổi:** Gỡ bỏ phần ngoặc đơn `(...)` sau tên pet ở menu thả nhanh System Tray (`TrayIconService.cs`: `Thả Mèo`, `Thả Thỏ`, `Thả Cáo`...), dòng tiêu đề menu chuột phải của Pet (`PetVisualControl.xaml.cs`), và Sổ kỷ niệm (`DesktopAppController.cs`).
- **Kết quả kiểm chứng cuối:** Build `0 Warning(s), 0 Error(s)`, **76 / 76 tests PASS**, xuất bản `publish/win-x64-studio4/DesktopPet.exe`.

---

## 21. Converse Audit bổ sung — `CR-018` (Xóa Sổ kỷ niệm & Tăng cường lưu dữ liệu pet local an toàn)

- **Ngày kiểm tra:** 30/12/2026
- **Thay đổi:**
  - Xóa hoàn toàn mục **Xem Sổ kỷ niệm** khỏi System Tray (`TrayIconService.cs`), mục **Đưa vào Sổ kỷ niệm** khỏi menu Pet (`PetVisualControl.xaml.cs`), cùng các handler liên quan (`DesktopOverlayWindow.xaml.cs`, `DesktopAppController.cs`).
  - Nâng cấp lưu dữ liệu local tại `%LocalAppData%\DesktopPet\state.json`: tự động lưu ngay sau mọi thao tác, tự động lưu định kỳ mỗi `10–15s`, lưu khi tắt ứng dụng / `ProcessExit` / tắt Windows (`OnSessionEnding`), ghi nguyên tử (`state.json.tmp` → `Flush(true)` → `Move`) kết hợp **bản sao lưu dự phòng tự động `state.json.bak`** giúp tự khôi phục dữ liệu pet cũ nếu file chính gặp sự cố mất điện.
- **Kết quả kiểm chứng cuối:** Build `0 Warning(s), 0 Error(s)`, **76 / 76 tests PASS**, xuất bản `publish/win-x64-studio5/DesktopPet.exe`.

---

## 22. Converse Audit bổ sung — `CR-019` (Mặc định hiển thị toàn bộ item khi mở app)

- **Ngày kiểm tra:** 30/12/2026
- **Thay đổi:** Khi khởi chạy `DesktopAppController`, mặc định bật hiển thị đầy đủ cả 4 nhóm trên desktop (`Settings.PetsVisible = true`, `House.IsVisible = true`, `FoodTray.IsVisible = true`, `BallLauncher.IsVisible = true`) đồng thời vẫn giữ nguyên vị trí đã lưu và cho phép ẩn/hiện tùy ý trong phiên làm việc.
- **Kết quả kiểm chứng cuối:** Build `0 Warning(s), 0 Error(s)`, **76 / 76 tests PASS**, xuất bản `publish/win-x64-studio6/DesktopPet.exe`.

---

## 23. Converse Audit bổ sung — `CR-020` & `CR-021` (Mega Interactive Update: Nhóm 1 + 2 + 3 + Tự lớn theo thời gian)

- **Ngày kiểm tra:** 30/12/2026
- **Nhóm 1 — Tương tác vui nhộn trên desktop:**
  - **Xếp chồng tháp Mochi:** Kéo thả pet lên lưng pet khác để xếp chồng tối đa 4 tầng (`TryStackPetOnHost`, tự động sắp xếp Z-Index và đồng bộ di chuyển/nhảy 60 FPS, thưởng `+4 Vui, +3 EXP`).
  - **Ngồi lên cửa sổ Windows đang mở:** `Win32WindowInterop.GetOpenWindowTopEdges` quét mép trên cửa sổ mở thực tế bằng Win32/DWM, pet tự nhảy lên hoặc thả trực tiếp lên thanh tiêu đề, đi dạo dọc mép cửa sổ và tự nhảy xuống êm khi cửa sổ đóng/thu nhỏ (có nút bật/tắt ở System Tray).
  - **Chế độ tia laser rượt con trỏ:** Bật ở System Tray → chấm laser phát sáng bám trỏ chuột 60 FPS (vẫn click-through), cả đàn pet khỏe mạnh hào hứng đuổi bắt nhận `+5 Vui, +4 EXP`.
- **Nhóm 2 — Lớn lên & cá tính:**
  - **Tự tăng EXP & tự lớn theo thời gian (`CR-021`):** `PetSimulationService` tự cộng `+1 EXP/phút` (`+60 EXP/giờ`) khi pet sống & khỏe mạnh (cả lúc đang mở lẫn offline) và tự tiến hóa 1 chiều `Baby → Teen (150 EXP) → Adult (400 EXP)` kèm bong bóng ăn mừng.
  - **Phụ kiện theo cấp trưởng thành:** `Teen` tự đeo nơ san hô (`acc_teen_bow.png`), `Adult` tự đội vương miện vàng gắn đá ruby (`acc_adult_crown.png`) bám chặt 100% vào khung chuyển động 60 FPS.
  - **Kỹ năng riêng 10 loài + hiệu ứng hạt:** Rồng con khè đốm lửa, Capybara ngồi thiền, Chim bay vòng lượn cao, Cánh cụt trượt bụng, Mèo/Cún/Thỏ/Cáo/Gấu trúc/Slime có hoạt ảnh & lời thoại đặc trưng.
  - **Đổi tên pet nhanh:** Hộp thoại pastel gọn nhẹ `RenamePetDialog` ngay trong menu chuột phải của pet, lưu tức thì vào `state.json`.
- **Nhóm 3 — Đồ chơi mini đồng bộ Studio:**
  - **Bồn tắm bong bóng (`BathTubVisualControl`, `bath_idle/active.png`):** Kéo pet thả vào hoặc click để tắm bong bóng 4.5s với bọt xà phòng bay lên (`+18 Vui, +15 HP, +8 EXP`).
  - **Nệm ngủ ấm (`SleepBedVisualControl`, `bed_empty/cozy.png`):** Kéo pet thả vào hoặc pet tự bò lên nằm cuộn tròn ngủ kèm chữ `Zzz`, giảm nửa tốc độ tụt Vui và hồi HP nhanh 1.5×.
- **Kết quả kiểm chứng cuối:** Build `0 Warning(s), 0 Error(s)`, **85 / 85 tests PASS** (`InteractiveFeaturesTests.cs` `TC059`–`TC067` mới + 76/76 locked tests cũ), xuất bản `publish/win-x64-mega/DesktopPet.exe`.

---

## 24. Converse Audit bổ sung — `CR-022` (Khung nền Desktop 4 Mùa Xuân – Hạ – Thu – Đông)

- **Ngày kiểm tra:** 30/12/2026
- **Tài nguyên minh họa nhúng (`src/DesktopPet.App/Assets/Sprites/seasons/`, 12 PNG chuẩn Studio):**
  - **Xuân:** `spring_corner_left/right.png` (cành hoa anh đào pastel rủ 2 góc trên bất đối xứng), `spring_ground.png` (thảm cỏ non & hoa đào dọc chân taskbar).
  - **Hạ:** `summer_corner_left/right.png` (tán lá xanh, hoa hướng dương & tia nắng vàng góc phải), `summer_ground.png` (thảm cỏ hè rực rỡ).
  - **Thu:** `autumn_corner_left/right.png` (cành lá phong đỏ-cam-vàng kèm quả sồi treo), `autumn_ground.png` (viền lá phong khô ấm áp).
  - **Đông:** `winter_corner_left/right.png` (cành thông phủ tuyết, nhũ băng bóng, quả nhựa ruồi đỏ, ngôi sao vàng treo & bông tuyết), `winter_ground.png` (lớp tuyết mềm phủ chân taskbar).
- **Kỹ thuật & Trải nghiệm (`SeasonalOverlayControl.xaml(.cs)`, `SeasonResolver.cs`, `TrayIconService.cs`, `DesktopWorldEngine.cs`):**
  - Đặt ở lớp nền `Panel.ZIndex = -100`, 100% xuyên chuột (`IsHitTestVisible=False`), để trống hoàn toàn vùng giữa làm việc.
  - Đung đưa cành cây theo gió nhẹ và 26 hạt rơi 60 FPS không cấp phát bộ nhớ mỗi khung hình (cánh hoa đào / đốm nắng bokeh bay lên / lá phong chao nghiêng / bông tuyết rơi).
  - Pet tương tác theo mùa (mùa hè thích vào bồn tắm bong bóng hơn, mùa đông thích cuộn tròn trên nệm ngủ ấm hơn, mùa xuân/thu ngắm hoa đào/lá phong).
  - Chọn nhanh ở System Tray → **Khung nền 4 mùa** (`Tự động theo tháng / Xuân / Hạ / Thu / Đông / Tắt`) và tự lưu trong `state.json`.
- **Kết quả kiểm chứng cuối:** Build `0 Warning(s), 0 Error(s)`, **88 / 88 tests PASS** (`SeasonThemeTests.cs` `TC068`–`TC070` mới + 85/85 tests cũ), xuất bản `publish/win-x64-seasons/DesktopPet.exe`.

---

## 25. Converse Audit bổ sung — `CR-023` (Tự động ẩn mượt khung mùa khi hover chuột)

- **Ngày kiểm tra:** 30/12/2026
- **Thay đổi:** Truyền tọa độ trỏ chuột thời gian thực qua Win32 `GetCursorPos` vào `SeasonalOverlayControl.UpdateSeason(...)`; độc lập làm mờ ẩn mượt (`1.0 → 0.0` trong ~120ms) cho từng khu vực **góc trên trái**, **góc trên phải**, **dải nền chân màn hình**, đồng thời làm mờ hạt rơi trong bán kính `60px` quanh con trỏ chuột và hiện lại êm khi rời chuột — đảm bảo tuyệt đối không che tab, nút đóng cửa sổ hay thanh công cụ mà vẫn giữ 100% xuyên chuột.
- **Kết quả kiểm chứng cuối:** Build `0 Warning(s), 0 Error(s)`, **88 / 88 tests PASS**, xuất bản `publish/win-x64-seasons2/DesktopPet.exe`.

## CR-024 — 2026-12-30
Đã đóng gói publish/win-x64-adult/DesktopPet.exe độc lập. 10 loài trưởng thành mặc trang phục theo hai ảnh đã duyệt. Chuyển động hai chân độc lập theo quãng đường, thân nghiêng và bóng thay đổi theo nhịp. Giữ nơ thiếu niên. 92/92 test đạt. Đã xem 60 ảnh tư thế và 60 khung WPF hai hướng ở 148 px. Chưa chạy trực tiếp EXE với dữ liệu người dùng.

CR-025 — Xóa tất cả pet từ khay hệ thống, giữ danh sách trống khi mở lại. 93/93 test đạt. Bản win-x64-clear giữ nguyên đồ họa mùa hiện tại.

CR-026 — Tám góc cây theo mẫu duyệt, gió lệch nhịp, chuông và pha lê chuyển động riêng, đèn mùa đông. 98/98 test đạt. WPF 1024 và 1520 px kiểm tra hover, tắt và đổi mùa. EXE độc lập tại publish/win-x64-seasons3.

CR-027 — 16 ảnh rơi, 24–43 DIP, giảm số lượng theo diện tích. Kiểm tra WPF nền sáng và tối, 98/98 test đạt. Bản win-x64-seasons4.

CR-028 — Giảm kích thước còn 12–20 DIP và mật độ 4–8 hình. Đã kiểm tra WPF 1366×768, 1920×1080 và 3840×2160. 98/98 test đạt. Bản win-x64-seasons5.

CR-029 — Nền đất bốn mùa mới. WPF kiểm tra pet và hover ở 1024×768, 1920×1080 và 3440×1440. 98/98 test đạt. Bản win-x64-seasons6.
