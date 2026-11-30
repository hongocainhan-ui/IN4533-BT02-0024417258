-- sql/02-seed.sql
-- Dữ liệu mẫu: 5 thành viên, 4 khoá học, 7 phiếu đăng ký.
-- - Có đủ ba trạng thái pending / confirmed / cancelled.
-- - Thành viên id 5 (Võ Thị Em) chưa đăng ký khoá nào.
-- - Khoá học id 4 (Docker cơ bản) chưa có phiếu nào.

INSERT INTO members (full_name, email) VALUES
    ('Nguyễn Văn An',   'an.nguyen@example.com'),
    ('Trần Thị Bình',   'binh.tran@example.com'),
    ('Lê Hoàng Cường',  'cuong.le@example.com'),
    ('Phạm Minh Dũng',  'dung.pham@example.com'),
    ('Võ Thị Em',       'em.vo@example.com');

INSERT INTO courses (title, capacity) VALUES
    ('Lập trình C# căn bản',     30),
    ('ASP.NET Core Web API',     25),
    ('PostgreSQL cho lập trình viên', 20),
    ('Docker cơ bản',            15);

INSERT INTO registrations (member_id, course_id, status) VALUES
    (1, 1, 'confirmed'),
    (1, 2, 'pending'),
    (2, 1, 'confirmed'),
    (2, 3, 'cancelled'),
    (3, 2, 'confirmed'),
    (4, 3, 'pending'),
    (4, 1, 'cancelled');
