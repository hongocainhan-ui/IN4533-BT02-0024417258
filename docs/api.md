# Thiết kế REST API – Registrations (EduHub mini)

- Base URL: `http://localhost:5000/api/v1`
- Định dạng dữ liệu: JSON (`application/json`); lỗi trả về theo Problem Details – RFC 9457 (`application/problem+json`).
- URI dùng danh từ số nhiều, không chứa động từ. Việc **xác nhận** và **huỷ** là thay đổi trạng thái của tài nguyên `registrations`, nên dùng `PATCH` với trường `status`.

## 2.1. Bảng thiết kế

| # | Chức năng | Method | URI | Mã thành công | Mã lỗi có thể gặp |
|---|---|---|---|---|---|
| 1 | Xem danh sách đăng ký của một khoá học | `GET` | `/api/v1/courses/{courseId}/registrations` | `200 OK` | `404 Not Found` (khoá học không tồn tại) |
| 2 | Tạo đăng ký | `POST` | `/api/v1/courses/{courseId}/registrations` | `201 Created` (kèm header `Location`) | `400 Bad Request` (thiếu/sai `memberId`), `404 Not Found` (khoá học hoặc thành viên không tồn tại), `409 Conflict` (thành viên đã đăng ký khoá này) |
| 3 | Xác nhận đăng ký | `PATCH` | `/api/v1/registrations/{id}` – body `{ "status": "confirmed" }` | `200 OK` | `400 Bad Request` (status không hợp lệ), `404 Not Found` (phiếu không tồn tại), `409 Conflict` (phiếu đã bị huỷ) |
| 4 | Huỷ đăng ký | `PATCH` | `/api/v1/registrations/{id}` – body `{ "status": "cancelled" }` | `200 OK` | `400 Bad Request` (status không hợp lệ), `404 Not Found` (phiếu không tồn tại), `409 Conflict` (phiếu đã huỷ trước đó) |

Ghi chú:
- Huỷ dùng `PATCH` (huỷ mềm) thay vì `DELETE` để giữ lại lịch sử phiếu với trạng thái `cancelled`, đúng với bối cảnh đề bài.
- Lỗi máy chủ ngoài dự kiến ở mọi endpoint trả `500 Internal Server Error`.

## 2.2. JSON mẫu – chức năng tạo đăng ký

### Request

```http
POST /api/v1/courses/2/registrations HTTP/1.1
Host: localhost:5000
Content-Type: application/json

{ "memberId": 5 }
```

Theo dữ liệu mẫu, thành viên 5 (Võ Thị Em) chưa đăng ký khoá nào, nên lần gửi đầu tiên tạo phiếu mới.

### Response thành công – 201 Created

```http
HTTP/1.1 201 Created
Content-Type: application/json
Location: /api/v1/registrations/8

{
  "id": 8,
  "memberId": 5,
  "courseId": 2,
  "status": "pending",
  "createdAt": "2026-11-29T22:10:00+07:00"
}
```

### Response lỗi – 409 Conflict (trùng đăng ký)

Gửi lại đúng request trên lần thứ hai → vi phạm ràng buộc `UNIQUE (member_id, course_id)`:

```http
HTTP/1.1 409 Conflict
Content-Type: application/problem+json

{
  "type": "https://eduhub.example.com/problems/duplicate-registration",
  "title": "Thành viên đã đăng ký khoá học này",
  "status": 409,
  "detail": "Thành viên có id 5 đã có phiếu đăng ký cho khoá học có id 2.",
  "instance": "/api/v1/courses/2/registrations"
}
```

Các trường theo RFC 9457:
- `type`: URI định danh loại lỗi (dùng chung cho mọi lỗi trùng đăng ký).
- `title`: tóm tắt ngắn, không đổi giữa các lần xảy ra.
- `status`: mã HTTP, trùng với mã trên dòng trạng thái.
- `detail`: mô tả cụ thể cho lần lỗi này.
- `instance`: URI của request gây lỗi.
