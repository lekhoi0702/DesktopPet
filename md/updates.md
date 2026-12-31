# Phát hành DesktopPet cho Windows x64

DesktopPet lấy bản ổn định từ [GitHub Releases](https://github.com/lekhoi0702/DesktopPet/releases). Địa chỉ nằm trong `RepositoryUrl` của dự án WPF. Ứng dụng đọc repo công khai mà không cần token.

## Chuyển từ EXE cũ

Thoát DesktopPet ở khay hệ thống rồi chạy `DesktopPet.Windows-win-Setup.exe` một lần. Mở ứng dụng bằng shortcut mới. Bản cài dùng mã `DesktopPet.Windows` để tách khỏi dữ liệu ở `%LOCALAPPDATA%\DesktopPet\state.json`. Nếu đã bật khởi động cùng Windows, bản cài sẽ cập nhật đường dẫn khi chạy.

Ứng dụng kiểm tra khi mở. Khi có thông báo, nhấp phải biểu tượng khay, chọn **Cập nhật lên…** và xác nhận. Có thể kiểm tra thủ công và mở lịch sử phát hành tại đây. Ứng dụng hoãn khởi động lại nếu lưu dữ liệu thất bại.

## Phát hành qua GitHub Actions

1. Đưa mã nguồn, ảnh trong `src`, bộ kiểm thử, `dotnet-tools.json`, `release.ps1` và workflow lên nhánh `main`. Không đưa thư mục đầu ra lên Git.
2. Chọn **Actions → Release DesktopPet → Run workflow** trên `main`. Nhập phiên bản dạng `1.0.0`. Chỉ đánh dấu **No prior Velopack release exists** lần đầu.
3. Workflow chạy kiểm thử, tạo bản cài và đăng bản ổn định bằng `GITHUB_TOKEN`. Các lần sau tăng phiên bản và bỏ chọn ô trên để tải gói trước làm cơ sở tạo delta.
4. Kiểm tra bản phát hành có Setup, gói full và `releases.win.json`. Từ bản thứ hai có thêm gói delta. Giữ các release cũ và không thay nội dung của một phiên bản đã phát hành. Khi không dùng được delta, ứng dụng có thể tải gói đầy đủ.

## Đóng gói trên máy

Dùng PowerShell trên Windows với .NET 10 SDK. Các lệnh dưới đây chỉ tạo tệp trong `Releases`. Thư mục mỗi lần chạy có hậu tố riêng để tránh trộn gói.

```powershell
.\release.ps1 -Version 1.0.0 -FirstRelease
# Sau khi 1.0.0 đã có trên GitHub
.\release.ps1 -Version 1.0.1
```

Để thử trước khi đăng, thêm `-PreviousPackage` kèm đường dẫn tới gói `DesktopPet.Windows-1.0.0-full.nupkg` khi tạo 1.0.1. Muốn đăng trực tiếp từ máy, dùng `-Publish` với biến môi trường `VPK_TOKEN` có quyền ghi nội dung repo. Không lưu token trong mã nguồn. Bản cài hiện chưa ký Authenticode.
