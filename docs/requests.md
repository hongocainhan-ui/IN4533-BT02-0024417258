# Kiểm thử API bằng curl

- API chạy tại `http://localhost:5000` (xem cách chạy trong `README.md`).
- Dữ liệu ban đầu là dữ liệu từ `sql/02-seed.sql` (chạy lại `01-schema.sql` rồi `02-seed.sql` để đưa CSDL về trạng thái ban đầu).
- Tham số `-i` để in kèm dòng trạng thái và header của response.
- Trên Windows PowerShell 5.1, gọi `curl.exe` thay vì `curl` (vì `curl` là alias của `Invoke-WebRequest`), và dùng `--data-raw` với JSON đặt trong dấu nháy đơn như bên dưới.

## 1. Xem danh sách đăng ký của một khoá học

```bash
curl -i http://localhost:5000/api/v1/courses/1/registrations
```

Mã trạng thái dự kiến: **200 OK** – mảng JSON gồm 3 phiếu của khoá 1.

```bash
curl -i http://localhost:5000/api/v1/courses/999/registrations
```

Mã trạng thái dự kiến: **404 Not Found** – khoá học không tồn tại (`application/problem+json`).

## 2. Tạo đăng ký

```bash
curl -i -X POST http://localhost:5000/api/v1/courses/2/registrations \
     -H "Content-Type: application/json" \
     --data-raw '{"memberId": 5}'
```

Mã trạng thái dự kiến: **201 Created** – header `Location: /api/v1/registrations/8`, body là phiếu mới với `status = "pending"`.

Gửi lại đúng lệnh trên lần thứ hai:

Mã trạng thái dự kiến: **409 Conflict** – thành viên 5 đã đăng ký khoá 2 (`application/problem+json`).

## 3. Xác nhận đăng ký

```bash
curl -i -X PATCH http://localhost:5000/api/v1/registrations/8 \
     -H "Content-Type: application/json" \
     --data-raw '{"status": "confirmed"}'
```

Mã trạng thái dự kiến: **200 OK** – phiếu 8 chuyển sang `confirmed`.

## 4. Huỷ đăng ký

```bash
curl -i -X PATCH http://localhost:5000/api/v1/registrations/8 \
     -H "Content-Type: application/json" \
     --data-raw '{"status": "cancelled"}'
```

Mã trạng thái dự kiến: **200 OK** – phiếu 8 chuyển sang `cancelled`.

Gửi lại lệnh xác nhận (mục 3) sau khi đã huỷ:

Mã trạng thái dự kiến: **409 Conflict** – không thể xác nhận phiếu đã huỷ.

## Tóm tắt

| # | Lệnh | Mã dự kiến |
|---|---|---|
| 1 | `GET /api/v1/courses/1/registrations` | 200 |
| 1b | `GET /api/v1/courses/999/registrations` | 404 |
| 2 | `POST /api/v1/courses/2/registrations` `{"memberId":5}` | 201 (lần 1), 409 (lần 2) |
| 3 | `PATCH /api/v1/registrations/8` `{"status":"confirmed"}` | 200 |
| 4 | `PATCH /api/v1/registrations/8` `{"status":"cancelled"}` | 200 |
