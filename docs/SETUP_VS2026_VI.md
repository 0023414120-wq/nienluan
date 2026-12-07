# Hướng dẫn: tạo môi trường web và database trong Visual Studio Community 2026

Hướng dẫn này chuẩn bị mã nguồn trên Windows trong Visual Studio; về sau có thể chạy ứng dụng trên Ubuntu 1 và PostgreSQL trên Ubuntu 2 như sơ đồ lab. Mã nguồn hiện tại là **bản an toàn**: truy vấn dùng tham số, không có endpoint cố ý dễ bị khai thác.

## 1. Kiến trúc mục tiêu

```text
Kali (tester) ─────┐
                   ├── DMZ-LAB ── Ubuntu 1: ASP.NET Core Web App
Ubuntu 3 (user) ──┘                              │
                                                 └── DB-LAN ── Ubuntu 2: PostgreSQL
```

Ví dụ địa chỉ tĩnh (đổi nếu trùng mạng hiện có):

| Máy | Mạng | IP ví dụ |
|---|---|---|
| Kali | DMZ-LAB | `10.10.10.10/24` |
| Ubuntu 1, card DMZ | DMZ-LAB | `10.10.10.20/24` |
| Ubuntu 3, người dùng | DMZ-LAB | `10.10.10.30/24` |
| Ubuntu 1, card DB | DB-LAN | `10.10.20.10/24` |
| Ubuntu 2, PostgreSQL | DB-LAN | `10.10.20.20/24` |

Ubuntu 1 có hai card mạng. Kali và Ubuntu 3 không nối vào DB-LAN; Ubuntu 2 không nối vào DMZ-LAB. Không bật IP forwarding trên Ubuntu 1. Chỉ dùng Internal Network/Host-only giữa các máy lab, không dùng Bridged và không chuyển tiếp cổng từ Internet.

## 2. Cài workload trong Visual Studio

1. Cài Visual Studio Community 2026 và chọn workload **ASP.NET and web development**.
2. Cài .NET 10 SDK nếu chưa được cài cùng Visual Studio.
3. Clone repository `https://github.com/0023414120-wq/nienluan.git` hoặc tải về và giải nén.
4. Trong Visual Studio chọn **File → Open → Project/Solution**, mở `src/WebLab/WebLab.csproj`.
5. Chờ NuGet restore hoàn tất. Mở `Program.cs` để xem API, hoặc `wwwroot/index.html` để xem giao diện.

> Nếu Visual Studio báo thiếu .NET 10 SDK, cài SDK qua Visual Studio Installer hoặc trang tải .NET chính thức rồi mở lại Visual Studio.

## 3. Tạo database trên Ubuntu 2

Phần này dành cho Ubuntu 2 trong DB-LAN. Thay IP và mật khẩu mẫu bằng giá trị lab của bạn; không commit mật khẩu thật lên Git.

Cài PostgreSQL:

```bash
sudo apt update
sudo apt install -y postgresql
sudo systemctl enable --now postgresql
```

Tạo role và database (thay `CHANGE_THIS_TO_A_UNIQUE_LAB_PASSWORD` bằng mật khẩu riêng):

```bash
sudo -u postgres psql
```

Trong `psql`:

```sql
CREATE ROLE lab_owner NOLOGIN;
CREATE ROLE lab_app LOGIN PASSWORD 'CHANGE_THIS_TO_A_UNIQUE_LAB_PASSWORD';
CREATE DATABASE nienluan_lab OWNER lab_owner;
\q
```

Chép `database/02-init.sql` lên Ubuntu 2 rồi khởi tạo bảng và dữ liệu giả:

```bash
sudo -u postgres psql -d nienluan_lab -f /path/to/02-init.sql
```

Script tạo bảng `products`, thêm các sản phẩm giả và cấp cho `lab_app` quyền đọc bảng. Ứng dụng mẫu chỉ cần đọc dữ liệu.

### Chỉ cho phép kết nối từ Ubuntu 1

1. Tìm cấu hình PostgreSQL:

   ```bash
   sudo -u postgres psql -tAc 'SHOW config_file'
   sudo -u postgres psql -tAc 'SHOW hba_file'
   ```

2. Trong `postgresql.conf`, đặt `listen_addresses` thành IP DB-LAN của Ubuntu 2, ví dụ:

   ```conf
   listen_addresses = '10.10.20.20'
   ```

3. Thêm vào cuối `pg_hba.conf` quy tắc giới hạn đúng IP Ubuntu 1 trên DB-LAN:

   ```conf
   host    nienluan_lab    lab_app    10.10.20.10/32    scram-sha-256
   ```

4. Khởi động lại PostgreSQL và chỉ mở cổng database trong DB-LAN từ Ubuntu 1. Nếu UFW được bật:

   ```bash
   sudo ufw allow from 10.10.20.10 to 10.10.20.20 port 5432 proto tcp
   sudo systemctl restart postgresql
   ```

Không cho phép Kali hoặc Ubuntu 3 kết nối cổng 5432. Đảm bảo Ubuntu 2 chỉ gắn vào DB-LAN và không có port forwarding.

## 4. Chạy ứng dụng từ Visual Studio để kiểm tra ban đầu

Visual Studio trên máy Windows của bạn cần kết nối mạng tới PostgreSQL. Để không nới lỏng DB-LAN cho máy ngoài lab, có hai lựa chọn:

- **Khuyến nghị:** chạy app trên Ubuntu 1 sau khi publish/copy mã nguồn; DB chỉ cho phép IP Ubuntu 1 như cấu hình trên.
- **Phát triển tạm trên Windows:** chỉ thực hiện nếu Windows host có kết nối tới mạng lab được kiểm soát. Thêm quy tắc `pg_hba.conf`/firewall tạm thời cho đúng IP host, không mở cả subnet hoặc mọi địa chỉ; gỡ quy tắc đó sau khi phát triển.

Trong Visual Studio, mở **Project → WebLab Properties → Debug** và thêm environment variables vào profile chạy:

```text
LAB_DB_HOST=10.10.20.20
LAB_DB_PORT=5432
LAB_DB_NAME=nienluan_lab
LAB_DB_USER=lab_app
LAB_DB_PASSWORD=<mật-khẩu-lab-của-bạn>
```

Không ghi mật khẩu thật vào `appsettings.json`, source code, ảnh chụp hoặc Git. Bấm **F5** để chạy. Ứng dụng mở trang web; kiểm tra:

- `http://localhost:5080/` — giao diện tra cứu.
- `http://localhost:5080/api/health/db` — trạng thái kết nối DB.
- `http://localhost:5080/api/products` — danh sách dữ liệu giả.

Visual Studio có thể chọn profile HTTPS thay vì HTTP; dùng địa chỉ hiển thị trong cửa sổ trình duyệt/Output nếu khác cổng.

## 5. Chạy ứng dụng trên Ubuntu 1

Cài .NET 10 ASP.NET Core Runtime trên Ubuntu 1, đưa thư mục `src/WebLab` lên máy, rồi tại thư mục project:

```bash
dotnet restore
dotnet publish -c Release -o ./publish
```

Đặt các biến môi trường (mật khẩu được nhập riêng trong máy lab, không đưa vào repository):

```bash
export ASPNETCORE_URLS='http://0.0.0.0:8080'
export LAB_DB_HOST='10.10.20.20'
export LAB_DB_PORT='5432'
export LAB_DB_NAME='nienluan_lab'
export LAB_DB_USER='lab_app'
export LAB_DB_PASSWORD='<mật-khẩu-lab>'
dotnet ./publish/WebLab.dll
```

Từ Kali hoặc Ubuntu 3, mở `http://10.10.10.20:8080/`. Trên Ubuntu 1 chỉ cho phép cổng ứng dụng cần dùng từ DMZ-LAB. HTTP trong lab không mã hóa; không gửi thông tin đăng nhập hoặc dữ liệu nhạy cảm.

## 6. Nội dung để trình bày trong đồ án

- Sơ đồ hai mạng và các vai trò Kali, người dùng, app, database.
- Ảnh trang ứng dụng và dữ liệu giả.
- Kiểm tra health endpoint và log kết nối DB.
- Giải thích `WHERE id = $1` và parameter binding trong `Program.cs`.
- Chứng minh database chỉ nhận kết nối từ Ubuntu 1.
- Ghi rõ đây là bản đã phòng chống; nếu xây dựng biến thể có lỗi cho mục đích so sánh, chỉ chạy cô lập trong lab, không nối tới dữ liệu thật hoặc mạng ngoài.

## Khắc phục nhanh

- **Không kết nối được DB:** kiểm tra IP của hai card Ubuntu 1, `listen_addresses`, `pg_hba.conf`, UFW, PostgreSQL đang chạy và biến `LAB_DB_*`.
- **`password authentication failed`:** kiểm tra role/mật khẩu, đúng database/user và quy tắc `scram-sha-256`.
- **Trang web không mở từ Kali/user:** kiểm tra app đang lắng nghe `0.0.0.0:8080`, địa chỉ DMZ Ubuntu 1, firewall và VM có cùng `DMZ-LAB`.
- **NuGet restore lỗi:** kiểm tra kết nối Internet của máy phát triển và phiên bản .NET SDK.
