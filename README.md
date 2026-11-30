# IN4533 – Bài tập 02: EduHub mini (PostgreSQL + REST API)

- **Họ tên:** Ho Ngoc Ai Nhan
- **MSSV:** 0024417258
- **Học phần:** Lập trình Back End – IN4533

## Cấu trúc thư mục

```
sql/01-schema.sql     Tạo 3 bảng members, courses, registrations
sql/02-seed.sql       Dữ liệu mẫu (5 thành viên, 4 khoá học, 7 phiếu)
sql/03-queries.sql    3 truy vấn (a), (b), (c)
docs/api.md           Bảng thiết kế REST API + JSON mẫu (RFC 9457)
docs/api.pdf          Bản PDF của docs/api.md
docs/requests.md      Các lệnh curl kiểm thử và mã trạng thái dự kiến
docs/images/          Ảnh chụp màn hình
src/EduHub.Api/       Mã nguồn ASP.NET Core Minimal API
```

## 1. Cài đặt PostgreSQL

- Cài **trực tiếp** PostgreSQL 18 trên Windows bằng bộ cài từ trang chủ PostgreSQL (kèm pgAdmin 4), dịch vụ `postgresql-x64-18`, cổng mặc định `5432`.
- Kết nối bằng **pgAdmin 4** với user `postgres`, tạo database `eduhub`.
- Ảnh kết nối thành công: `docs/images/01-ket-noi.png`.

## 2. Tạo CSDL và chạy truy vấn

Chạy lần lượt 3 tệp trên database `eduhub` (bằng Query Tool của pgAdmin hoặc psql):

```powershell
& "C:\Program Files\PostgreSQL\18\bin\psql.exe" -U postgres -h localhost -d eduhub -f sql/01-schema.sql
& "C:\Program Files\PostgreSQL\18\bin\psql.exe" -U postgres -h localhost -d eduhub -f sql/02-seed.sql
& "C:\Program Files\PostgreSQL\18\bin\psql.exe" -U postgres -h localhost -d eduhub -f sql/03-queries.sql
```

`01-schema.sql` xoá và tạo lại bảng, nên có thể chạy lại từ đầu bất cứ lúc nào để đưa dữ liệu về trạng thái ban đầu.

**Vì sao truy vấn (b) dùng `LEFT JOIN`?** `JOIN` chỉ giữ các khoá có ít nhất một phiếu, nên khoá chưa có phiếu (Docker cơ bản) sẽ bị mất. `LEFT JOIN` giữ mọi khoá học; khi đó `COUNT(r.id)` bỏ qua giá trị NULL nên khoá không có phiếu được đếm là 0 (`COUNT(*)` sẽ đếm sai thành 1).

## 3. Chạy Minimal API

Yêu cầu: .NET SDK 10.

### Cấu hình chuỗi kết nối (không đưa mật khẩu lên GitHub)

API dùng một tài khoản PostgreSQL riêng `eduhub_app`, chỉ có quyền `SELECT/INSERT/UPDATE/DELETE` trên 3 bảng (không dùng tài khoản quản trị `postgres`). Tài khoản này được tạo bằng một tệp SQL cục bộ không đưa lên GitHub:

```sql
CREATE ROLE eduhub_app LOGIN PASSWORD '<mat-khau>';
GRANT CONNECT ON DATABASE eduhub TO eduhub_app;
GRANT USAGE ON SCHEMA public TO eduhub_app;
GRANT SELECT, INSERT, UPDATE, DELETE ON members, courses, registrations TO eduhub_app;
GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO eduhub_app;
```

Lưu ý: chạy lại `01-schema.sql` sẽ tạo lại bảng nên phải chạy lại các lệnh `GRANT` ở trên.

Chuỗi kết nối được lưu bằng **user-secrets** (nằm ngoài thư mục dự án), mã nguồn chỉ đọc khoá `ConnectionStrings:EduHub`:

```powershell
cd src/EduHub.Api
dotnet user-secrets set "ConnectionStrings:EduHub" "Host=localhost;Port=5432;Database=eduhub;Username=eduhub_app;Password=<mat-khau>"
```

Hoặc dùng biến môi trường `ConnectionStrings__EduHub`.

### Chạy

```powershell
cd src/EduHub.Api
dotnet run
```

API lắng nghe tại `http://localhost:5000`.

### Các endpoint đã cài đặt

| Method | URI | Mô tả |
|---|---|---|
| `GET` | `/api/v1/courses/{courseId}/registrations` | Danh sách đăng ký của khoá học (200 / 404) |
| `POST` | `/api/v1/courses/{courseId}/registrations` | Tạo đăng ký (201 / 400 / 404 / 409) |
| `PATCH` | `/api/v1/registrations/{id}` | Xác nhận hoặc huỷ đăng ký (200 / 400 / 404 / 409) |

- Mọi câu SQL dùng tham số (`@courseId`, `@memberId`...), không nối chuỗi.
- Lỗi trả về theo Problem Details – RFC 9457 (`application/problem+json`); trùng đăng ký được phát hiện qua mã lỗi PostgreSQL `23505` (vi phạm `UNIQUE`) và trả `409 Conflict`.

Lệnh kiểm thử: xem `docs/requests.md`. Ảnh kết quả gọi thử: `docs/images/`.
