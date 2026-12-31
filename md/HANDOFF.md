# DesktopPet · Bàn giao phiên làm việc 31/12/2026

## Bắt đầu phiên mới

> Đọc @md/HANDOFF.md trước. Kiểm tra Git và phiên bản LAN hiện có, sau đó tiếp tục theo yêu cầu mới của tôi. Giữ nguyên các thay đổi chưa commit của tôi. Nếu trạng thái thực tế đã khác, báo rõ điểm khác trước khi dựa vào tài liệu này.

**Đã hoàn thành yêu cầu trước.** Bản LAN 1.0.12 đã được đóng gói, ký feed và xuất vào thư mục IIS. Commit [e873204](https://github.com/lekhoi0702/DesktopPet/commit/e873204) đã được push lên `origin/main` từ `4fd86c9`. Cây làm việc sạch trước khi thêm tài liệu này. Chưa có yêu cầu tính năng tiếp theo. Không cần phát hành lại, push lại hay tạo bản 1.0.13 chỉ vì mở phiên mới.

Máy làm việc dùng Windows PowerShell, thư mục `D:\source\github\DesktopPet`, repo `https://github.com/lekhoi0702/DesktopPet.git`. Người dùng trao đổi bằng tiếng Việt. Chạy các lệnh dưới đây từ gốc repo.

```powershell
git status -sb
git log -3 --oneline
git remote -v
if (Test-Path publish/DesktopPet-Web/info.json) {
    (Get-Content publish/DesktopPet-Web/info.json -Raw -Encoding UTF8 | ConvertFrom-Json).history[0]
}
```

## Những việc còn cần xác minh

Đây là các bước QA đề xuất. Phiên trước đã hoàn thành phần code, kiểm thử tự động, đóng gói và push. Chưa có kết quả xác nhận các bước sau trên máy người dùng.

- [ ] **LAN thực tế.** Từ máy khác cùng mạng, mở [trang IIS](http://10.0.111.118:8080/), đối chiếu phiên bản, feed, gói tải và mã SHA-256 theo phần phát hành bên dưới. Thử nâng cấp máy thử nghiệm từ 1.0.11 qua khay hệ thống → **Cập nhật phiên bản**. Kiểm tra app khởi động lại ở 1.0.12, giữ pet, trang phục và dữ liệu đã lưu.
- [ ] **C19 trên WPF.** Cho Pepe và Hazen trưởng thành đứng gần nhau trên sàn. Nhấp phải một bé → Tương tác đôi với Hazen/Pepe → Đại chiến desktop (C19). Thử cả hai thứ tự trái/phải. Quan sát tay đỡ, cú né thấp, đá bay, đối quyền, bật lùi, làm hòa và vị trí tia lửa. Kéo một bé giữa đòn để kiểm tra hiệu ứng biến mất và bé kia trở lại hành vi bình thường.
- [ ] **Các cảnh khác.** Gọi C13–C18 từ menu. Kiểm tra các cảnh tự nhiên C01–C12, nhất là chạm tay C02, chuyển đạo cụ C07–C09, đỡ bạn C10, kéo lên mép C11 và ngủ C12. Thử di chuyển, thu nhỏ và đóng cửa sổ khi đang diễn.
- [ ] **Va chạm và desktop.** Thử hai pet chạy đối đầu, sát tường, thêm pet thứ ba chắn chỗ đáp, nhảy trên mép cửa sổ và đóng cửa sổ giữa cú nhảy. Kiểm tra bấm xuyên xuống ứng dụng dưới overlay, Snap, Alt+Tab, nhiều màn hình, DPI khác nhau và thời gian khung hình p95. Đây là các điểm còn thiếu kiểm chứng trực tiếp trong hồ sơ tương tác cửa sổ.
- [ ] **Nếu tiếp tục phát triển**, cập nhật đặc tả và ca kiểm thử cho thay đổi mới. Đặc tả 003 chủ yếu mô tả C01–C12. Đối chiếu thêm code và test khi sửa va chạm hoặc C13–C19. Ghi kết quả QA, lỗi tái hiện được và mốc phát hành mới vào cuối file này.

## Lịch sử công việc

| Mốc | Đã làm |
|---|---|
| Nền tảng | App WPF chạy trên desktop, nhiều loài và độ tuổi, chăm sóc, nhà, đồ chơi, trang phục, nền theo mùa, lưu dữ liệu. Bản 1.0.0 dùng Velopack qua GitHub Releases. |
| Tương tác cửa sổ | Pet nhận diện bệ, ngồi, leo, trượt, giữ thăng bằng, né con trỏ và rơi khi mất bệ. Tương tác luôn bật. Hồ sơ 002 ghi nhận 194 test và 90 khung WPF của 15 loài. |
| LAN 1.0.2–1.0.5 | Thêm cập nhật nội bộ có xác minh chữ ký, 81 tư thế Pepe, tăng hoạt động đi, nhảy, leo và phóng lưỡi về phía con trỏ. |
| 1.0.6–1.0.9 | Vật lý ném parabol, dính và trượt tường, nảy sàn, 9 tư thế va tường Pepe, căn ngồi và leo, chỉnh vấp té, cười, bật ngược. Từ 1.0.8 có cập nhật một lần bấm ở khay hệ thống. |
| 1.0.10 | Hazen V3 có 90 khung và dáng đi V2 12 khung, leo, nhảy, vấp, biểu cảm và tương tác. |
| 1.0.11 | Hoàn thiện bộ V2, tích hợp 12 cảnh, 68 PNG gồm đạo cụ. Thêm nhảy né và va bật ngược cho các loài. Bỏ mô tả mặc định trong Tủ đồ. Test tăng từ 262 lên 268. Đã tạo delta từ 1.0.10. |
| 1.0.12 | Thêm 68 PNG V3, 7 cảnh, menu gọi cảnh, nội suy và hiệu ứng đối kháng. 273/273 test Release đạt, build App Release 0 lỗi và 0 cảnh báo. Đã tạo delta từ 1.0.11. |

Các con số kiểm thử là kết quả ở từng mốc. Khi viết bàn giao chỉ kiểm tra lại trạng thái Git, tài liệu, mã nguồn và bộ cài cục bộ. Các ghi chú “chưa phát hành” trong hồ sơ cũ phản ánh thời điểm viết.

## Bản đồ mã nguồn

Solution `DesktopPet.sln` dùng .NET 10, WPF `net10.0-windows`, gói phát hành win-x64 self-contained. Các đường dẫn dưới đây tính từ gốc repo.

| Nơi đọc | Trách nhiệm |
|---|---|
| [Quy trình SDD](SDD-RULES.md), [001](../.sdd/specs/001-desktop-pet/status.md), [002](../.sdd/specs/002-window-interactions/status.md), [003](../.sdd/specs/003-pepe-hazen/spec.md) | Quy trình, lịch sử nền tảng, cửa sổ, đặc tả tương tác đôi. Xem thêm [tủ đồ](wardrobe/spec.md). |
| [RuntimeModels.cs](../src/DesktopPet.Core/Models/RuntimeModels.cs) | Trạng thái pet, mã cảnh, sprite, đạo cụ, hiệu ứng. Dùng tên enum vì `BriefWave` chiếm giá trị 13, `C13FistBumpTooHard` là 14 và `C19DesktopDuel` là 20. |
| [DesktopWorldEngine.cs](../src/DesktopPet.Core/Services/DesktopWorldEngine.cs) | Vòng Step, đồng bộ pet, xử lý cặp và ngắt hành vi. |
| [PepeHazenPairPlay.cs](../src/DesktopPet.Core/Services/PepeHazenPairPlay.cs) | Chọn cặp, điều kiện, các nhịp diễn, tọa độ, đạo cụ, hiệu ứng và kết thúc cảnh. |
| [PetCollisionPlay.cs](../src/DesktopPet.Core/Services/PetCollisionPlay.cs) | Thứ tự hai thân, khoảng cách, chọn nhảy né hoặc va bật, kiểm tra chỗ đáp. |
| `src/DesktopPet.Core/Services/` | `PepeMotion.cs`, `HazenMotion.cs` xử lý dáng riêng. `ThrowPhysics.cs` xử lý ném. `Playtime.cs` phối hợp đồ chơi và hành vi. |
| `src/DesktopPet.App/Rendering/` | `PepeMotionSpriteLoader.cs`, `HazenMotionSpriteLoader.cs` nạp và lật ảnh. `StudioSpriteLoader.cs` nạp đạo cụ. `PetVisualControl.xaml.cs` hiển thị dáng và cắt mép. [PairImpactLayer.cs](../src/DesktopPet.App/Rendering/PairImpactLayer.cs) vẽ hiệu ứng. |
| `src/DesktopPet.App/Windows/DesktopOverlayWindow.xaml` và `.xaml.cs`, `Services/DesktopAppController.cs` trong App | Overlay, menu, truyền trạng thái hiệu ứng, hành động chăm sóc và ngắt cảnh. |
| `src/DesktopPet.Web/`, `src/DesktopPet.App/Services/LanSource.cs` | Website tĩnh và nguồn cập nhật LAN. Xem [IIS](iis-lan.md) và [quy trình cập nhật](updates.md). |

## Những hành vi cần giữ

**Cặp Pepe và Hazen.** Trên sàn, khoảng cách tâm tối đa 72 px, hồi 30 giây, cộng 3 Vui một lần khi bắt đầu, tối đa 100. Một pet chỉ có một bạn diễn. Chọn theo tính khí luân phiên, tránh lặp cảnh vừa diễn. Sơ sinh và Cao tuổi chỉ dùng C01, C03, C08, C09, C12. Bước vào vị trí tối đa 0,6 giây. Kéo, vuốt, cho ăn, chữa bệnh, vào nhà, tắm, ngủ, chơi bóng, laser, lên đồ chơi hoặc mất bệ có thể ngắt cảnh. Dọn đạo cụ và hiệu ứng, bé còn lại liếc theo tối đa 0,4 giây khi có bệ hoặc rơi khi mất bệ.

| Cảnh | Nội dung và điểm cần giữ |
|---|---|
| C01–C03 | Vẫy chào hụt hai lần, đập tay cao thấp, nhịn cười. C02 chạm từ 1,60 đến 1,72 giây, lệch dưới 2 px. |
| C04–C06 | Ú òa ngược, nhảy lệch nhịp, chọc rồi chạy. C06 tránh xuyên thân. |
| C07–C09 | Lăn bóng qua chân, chia chiếc bánh cuối, ngồi suy cùng nhau. Theo dõi quyền cầm bóng, bánh và khăn để tránh vẽ trùng. |
| C10–C12 | Đỡ Hazen sau khi vấp hoặc chạm sàn, kéo Hazen lên góc cửa sổ khi Pepe đứng cạnh, ngáp lây rồi ngủ tựa vai. C11 bám theo cửa sổ và giữ thanh tiêu đề bấm được. |
| C13–C15 | Cụng tay quá mạnh rồi đau tay, thì thầm làm Hazen sốc, nhảy disco đồng bộ. |
| C16–C18 | Pepe tặng hoa, hắt hơi khiến Hazen bật ngửa, chụp ảnh dìm. |
| C19 | Đại chiến desktop gồm 16 dáng mỗi bé, 22 nhịp trong 6,62 giây. Lườm, thủ thế, đấm và đỡ, né thấp, phản công, đá bay, đối quyền, choáng rồi làm hòa. |

**Hiệu ứng.** C13–C19 dùng bảng `PairTimelineBeat` trong Core, tỷ lệ khoảng cách `(sizeP + sizeH) / 512`. Nội suy lúc nhảy và bật lùi, giữ tư thế chạm đòn. C19 giữ nhịp đối quyền 210 ms và rung thân. `ActivePairEffects` chuyển sang lớp vẽ cho bấm xuyên, ZIndex 850. Có `BlockShockwave` (KENG!, RẦM!), `HitBurst` (BỐP!), `ClashExplosion` (ẦM!!), `DustPuff`, `WindGust`, `FistSpark`, `CameraFlash`. Kiểm tra dọn sạch khi hết cảnh hoặc bị ngắt.

**Va chạm chung.** Yêu cầu người dùng là hai pet trên sàn hoặc cùng mép cửa sổ phải nhảy qua đầu nhau hoặc va bật lại. Giữ thứ tự trái phải trước bước di chuyển để tránh lọt xuyên ở tốc độ cao. Nửa thân bằng 0,28 kích thước pet, khoảng chạm Pepe–Hazen trưởng thành khoảng 65,5 px. Quyết định một lần mỗi lượt tiếp cận. Kiểm tra mép và pet thứ ba trước khi nhảy. Khi không thể nhảy, cho bật ngược, nghiêng thân, lóe tia và phản ứng. Pepe và Hazen dùng Jump 2–8, Mood 5 và Walk 9. Giữ ngoại lệ cho pet bay, xếp tháp, cưỡi đồ chơi và cặp đang diễn.

## Tài nguyên hình ảnh

- Bản ứng dụng nằm trong `src/DesktopPet.App/Assets/Sprites/`. Hai thư mục `pepe/interact/` và `hazen/interact/` lần lượt có 67 và 64 PNG trong suốt 256×256. `interact_props/` có 5 PNG 128×128 gồm ball, cookie_whole, cookie_half_big, cookie_half_small, hanky. Bóng của máy bắn bóng nằm riêng ở `props/ball.png`.
- Tổng 136 ảnh. V2 gồm 33 Pepe, 30 Hazen, 5 đạo cụ. V3 thêm 34 ảnh mỗi bé, trong đó 6 cảnh ngắn dùng 3 dáng mỗi bé mỗi cảnh và C19 dùng 16 dáng mỗi bé.
- Tài nguyên thiết kế cục bộ nằm trong [V2](../output/Pepe-Hazen-interact-v2/preview.html) và [V3](../output/Pepe-Hazen-interact-v3/preview.html), có ZIP cùng tên. V3 có [bảng đối kháng](../output/Pepe-Hazen-interact-v3/duel.png), [bảng cảnh](../output/Pepe-Hazen-interact-v3/pairs.png), [timeline](../output/Pepe-Hazen-interact-v3/timeline.json), README và prompts. Preview hỗ trợ tua, đổi bên, đổi nền và giảm tốc. Hiệu ứng WPF cần xem trong app. Khi chỉnh nhịp phải sửa bảng trong Core, sửa riêng JSON sẽ không đổi app.
- Git bỏ qua `output/`, `Releases/` và `publish/`. Clone mới vẫn có PNG dùng trong app và mã nguồn, có thể thiếu preview, ZIP, lịch sử đóng gói và dữ liệu LAN. Giữ bản gốc trên máy này.

## Kiểm thử và build

```powershell
dotnet test tests/DesktopPet.Tests -c Release
dotnet build src/DesktopPet.App -c Release
```

Khi đã restore có thể thêm `--no-restore`. Nếu app đang chạy khóa DLL, build kiểm tra bằng `dotnet build src/DesktopPet.App -c Release -o "output/build-check"`. Bản build kiểm tra không thay thế app đang chạy.

Đọc [PepeHazenPairPlayTests.cs](../tests/DesktopPet.Tests/PepeHazenPairPlayTests.cs) và [PetCollisionTests.cs](../tests/DesktopPet.Tests/PetCollisionTests.cs) trước khi sửa. Giữ các ca 72/73 px, 30 giây, hai hướng, 30/60/120 FPS, khớp tay, số ảnh, hiệu ứng, ngắt cảnh, chỗ đáp và mất cửa sổ. Các bộ liên quan gồm `WindowPlayTests.cs`, `PepeMotionTests.cs`, `HazenAndRicochetTests.cs` và `ThrowPhysicsTests.cs`.

## Phát hành LAN và Git

**Mốc 1.0.12 trên đĩa.** Site ở `publish\DesktopPet-Web`. File `info.json` ghi 289 MB. Đã đối chiếu lại SHA-256 của `DesktopPet-Setup.exe` khi bàn giao.

```text
959726FA488D457FF5DB77F1520CA03EA4C0B64984847B68B4CB3438FAB09C3F
```

Trong `updates/` có `DesktopPet.Windows-1.0.12-full.nupkg` (295.750.235 byte), `DesktopPet.Windows-1.0.12-delta.nupkg` (5.295.399 byte) và `feed.signed` (1.179 byte). Delta từ 1.0.11 có 68 tệp mới và 6 tệp được vá. Mã băm 1.0.2 trong hướng dẫn IIS chỉ dùng cho bản cũ.

Kiểm tra trên máy LAN sau khi tải bộ cài, kỳ vọng hai yêu cầu HEAD trả HTTP 200 và mã băm trùng bản tương ứng.

```powershell
curl.exe -fsS http://10.0.111.118:8080/info.json
curl.exe -fsSI http://10.0.111.118:8080/updates/feed.signed
curl.exe -fsSI http://10.0.111.118:8080/updates/DesktopPet.Windows-1.0.12-delta.nupkg
Get-FileHash "$HOME\Downloads\DesktopPet-Setup.exe" -Algorithm SHA256
```

**Chỉ khi có yêu cầu phát hành tiếp theo** hãy chọn số phiên bản mới sau khi kiểm tra `publish\lan-data`. Ví dụ nếu bản gần nhất vẫn là 1.0.12, thay phần ghi chú bằng nội dung thực tế trước khi chạy.

```powershell
.\release-lan.ps1 -Version 1.0.13 -Notes 'Mô tả thay đổi thực tế'
```

1. Dùng máy và tài khoản Windows đang giữ khóa riêng không xuất được `DesktopPet.LAN.Release.v1`. Bảo toàn `publish\lan-data` và hồ sơ Windows. Nếu thiếu dữ liệu hoặc sai khóa, kiểm tra lại đúng máy và tài khoản trước khi phát hành. Script dùng gói full gần nhất làm nền delta.
2. [release-lan.ps1](../release-lan.ps1) gọi [release.ps1](../release.ps1) để test và đóng gói Velopack, ký feed RSA/SHA-256 rồi gọi [publish-web.ps1](../publish-web.ps1). Nếu chỉ sửa trang tĩnh hoặc cần xuất lại site từ gói có sẵn, chạy riêng `.\publish-web.ps1`.
3. IIS chỉ trỏ tới `publish\DesktopPet-Web`. Nếu IIS ở máy khác, đồng bộ thư mục site và chép `updates/feed.signed` sau cùng. Giữ `lan-data` ngoài web. Khi phân phối bộ cài lần đầu, gửi mã băm qua kênh tin cậy riêng. Xác minh lại từ máy khác trước khi kết luận client đã nhận bản mới.
4. Khi người dùng yêu cầu commit và push, kiểm tra `git status -sb`, `git diff`, chọn tệp liên quan, kiểm tra `git diff --cached --stat`, commit rồi `git push origin main`. Xác minh lại log và trạng thái. Push mã nguồn và tạo GitHub Release là hai thao tác riêng. Phiên trước chỉ push mã nguồn và phát hành LAN.
