# DesktopPet trên IIS

## Đưa trang lên mạng nội bộ

1. Trong Windows Features, bật Internet Information Services, IIS Management Console, Static Content và Default Document. Trang dùng HTML, CSS và JavaScript tĩnh.
2. Trong IIS Manager, chọn **Sites → Add Website…**. Đặt tên `DesktopPet`, trỏ Physical path đến `D:\source\github\DesktopPet\publish\DesktopPet-Web`. Chỉ đưa thư mục này lên IIS. Giữ `lan-data`, mã nguồn và các thư mục thử nghiệm bên ngoài website.
3. Chọn HTTP, IP `10.0.111.118`, port `8080`, để trống Host name. Giữ nguyên địa chỉ này vì bản LAN đã đóng gói sử dụng nó để tải cập nhật. Đặt Application Pool thành **No Managed Code**. Bật Anonymous Authentication với Application pool identity và cấp quyền Read & execute trên thư mục web cho `IIS AppPool\DesktopPet` nếu pool mang tên DesktopPet.
4. Nếu cần, tạo quy tắc Windows Firewall cho TCP 8080 đến IP này. Trong Scope chỉ cho phép địa chỉ nguồn thuộc mạng nội bộ được duyệt, ví dụ `10.0.111.0/24`. Giới hạn tương tự với mạng có định tuyến. Không chuyển tiếp cổng ra Internet.
5. Trên một máy khác cùng LAN, mở [DesktopPet](http://10.0.111.118:8080/), tải bộ cài và kiểm tra các lệnh sau trong PowerShell.

```powershell
curl.exe -fsSI http://10.0.111.118:8080/updates/feed.signed
curl.exe -fsSI http://10.0.111.118:8080/updates/DesktopPet.Windows-1.0.2-delta.nupkg
Get-FileHash "$HOME\Downloads\DesktopPet-Setup.exe" -Algorithm SHA256
```

Hai yêu cầu đầu cần trả HTTP 200. Nếu IIS báo 404.3, kiểm tra Static Content và các MIME type trong web.config. Nếu báo 403.14, kiểm tra Default Document và đường dẫn site.

## Cài và cập nhật

Chỉ cần chạy bộ cài LAN một lần trên máy mới hoặc khi chuyển từ bản GitHub. Nếu đã cài bản LAN, nhấp chuột phải vào biểu tượng DesktopPet ở khay hệ thống và chọn **Cập nhật phiên bản**. App kiểm tra chữ ký, tải bản mới, lưu dữ liệu rồi tự khởi động lại. Nếu lưu thất bại, app hoãn cài đặt. Khi khởi động, app chỉ kiểm tra và thông báo nếu có phiên bản mới.

Trên bản LAN 1.0.2 đến 1.0.7, chọn **Kiểm tra cập nhật** hoặc **Cập nhật lên v…** rồi xác nhận một lần. Không cần tải lại bộ cài từ web.

Bộ cài đầu tiên chưa ký Authenticode. HTTP không xác thực máy chủ. Hãy gửi mã SHA-256 sau cho người cài qua kênh tin cậy riêng hoặc phân phối bộ cài ban đầu qua công cụ quản trị nội bộ. Không dựa riêng vào mã trên trang HTTP.

**DesktopPet-Setup.exe 1.0.2**

`50231FFEBE69C3B34F297E877D997D60E45419C3978A3803B70793CD31C5E245`

## Phát hành lần sau

Chạy Windows PowerShell từ thư mục dự án trên máy và tài khoản Windows đã tạo bản 1.0.2. Giữ nguyên `publish\lan-data` và hồ sơ Windows chứa khóa ký riêng không xuất được `DesktopPet.LAN.Release.v1`. Mất khóa sẽ cần phân phối lại bộ cài tin cậy với khóa mới.

```powershell
.\release-lan.ps1 -Version 1.0.3 -Notes 'Mô tả thay đổi của phiên bản mới'
```

Script chạy kiểm thử, tạo gói đầy đủ và delta, ký danh sách gói rồi cập nhật thư mục site. Nếu chỉ sửa giao diện hoặc muốn xuất lại thư mục web từ bản đã tạo, chạy `.\publish-web.ps1`. Khi IIS nằm trên máy khác, đồng bộ thư mục DesktopPet-Web sang máy chủ, chép `updates/feed.signed` sau cùng. Bản GitHub dùng quy trình riêng.
