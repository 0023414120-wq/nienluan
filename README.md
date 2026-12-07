# nienluan

Tài liệu và mã nguồn lab học tập về an toàn ứng dụng web, dùng dữ liệu giả và chỉ chạy trong mạng được phép.

## Bắt đầu

- [Hướng dẫn tạo môi trường web và database bằng Visual Studio Community 2026](docs/SETUP_VS2026_VI.md)
- [Kịch bản học tập SQL Injection và cách phòng chống](docs/SQL_INJECTION.md)
- Ứng dụng mẫu nằm trong `src/WebLab/`; ứng dụng mẫu dùng truy vấn tham số hóa và không cố ý chứa lỗ hổng SQL Injection.

Kiến trúc lab mục tiêu: Kali và máy Ubuntu người dùng truy cập Ubuntu chạy web app trong DMZ; web app kết nối tới Ubuntu database trong mạng DB riêng. Không công khai lab hoặc dùng dữ liệu thật.
