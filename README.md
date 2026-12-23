# du-an-quan-ly-sieu-thi

Ứng dụng quản lý siêu thị mini viết bằng C# WinForms (.NET 10) và MySQL 8.0.

## Yêu cầu môi trường
- Windows 10/11
- .NET 10 SDK (`net10.0-windows`)
- MySQL Server 8.0 (cổng mặc định `3306`) và MySQL Workbench

### Cách chạy ứng dụng
1. Mở MySQL Workbench, chạy file `sieuthimini.sql` ở thư mục gốc để tạo CSDL `sieuthimini` và dữ liệu mẫu.
2. Copy file `dbconfig.example.json` thành `dbconfig.local.json`, rồi sửa giá trị `Pwd=...` thành mật khẩu MySQL trên máy (sửa `Port` nếu không dùng `3306`).
3. Mở Terminal tại thư mục gốc dự án và chạy:
   ```powershell
   dotnet run
   
### Tài khoản đăng nhập
Quản lý (NV01 / 001095000001)
Thu ngân(NV02 / 001202000002)
Thủ kho (NV03 / 001200000003)
