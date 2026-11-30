-- sql/03-queries.sql

-- (a) Họ tên thành viên và tên khoá học của các phiếu confirmed, sắp xếp theo họ tên
SELECT m.full_name, c.title
FROM registrations r
JOIN members m ON m.id = r.member_id
JOIN courses c ON c.id = r.course_id
WHERE r.status = 'confirmed'
ORDER BY m.full_name, c.title;

-- (b) Số phiếu đăng ký của từng khoá học, kể cả khoá chưa có phiếu nào
--     Dùng LEFT JOIN để giữ lại khoá không có phiếu (JOIN thường sẽ loại bỏ khoá đó);
--     COUNT(r.id) bỏ qua NULL nên khoá không có phiếu được đếm là 0 (COUNT(*) sẽ ra 1).
SELECT c.id, c.title, COUNT(r.id) AS so_dang_ky
FROM courses c
LEFT JOIN registrations r ON r.course_id = c.id
GROUP BY c.id, c.title
ORDER BY c.id;

-- (c) Các thành viên chưa đăng ký khoá nào
SELECT m.id, m.full_name, m.email
FROM members m
WHERE NOT EXISTS (
    SELECT 1 FROM registrations r WHERE r.member_id = m.id
)
ORDER BY m.id;
