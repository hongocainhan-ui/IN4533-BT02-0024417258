-- sql/01-schema.sql
-- Tạo lược đồ CSDL EduHub mini: members, courses, registrations.
-- Chạy được nhiều lần: xoá bảng cũ (theo thứ tự phụ thuộc) rồi tạo lại.

DROP TABLE IF EXISTS registrations;
DROP TABLE IF EXISTS courses;
DROP TABLE IF EXISTS members;

-- Thành viên
CREATE TABLE members (
    id        INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    full_name VARCHAR(100) NOT NULL,
    email     VARCHAR(150) NOT NULL UNIQUE
);

-- Khoá học
CREATE TABLE courses (
    id       INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    title    VARCHAR(200) NOT NULL,
    capacity INT          NOT NULL CHECK (capacity > 0)
);

-- Phiếu đăng ký: mỗi thành viên chỉ đăng ký một khoá học một lần
CREATE TABLE registrations (
    id         INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    member_id  INT         NOT NULL REFERENCES members (id) ON DELETE CASCADE,
    course_id  INT         NOT NULL REFERENCES courses (id) ON DELETE CASCADE,
    status     VARCHAR(20) NOT NULL DEFAULT 'pending'
               CONSTRAINT registrations_status_check
               CHECK (status IN ('pending', 'confirmed', 'cancelled')),
    created_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    CONSTRAINT registrations_member_course_key UNIQUE (member_id, course_id)
);

-- Chỉ mục phục vụ truy vấn "danh sách đăng ký của một khoá học"
CREATE INDEX idx_registrations_course_id ON registrations (course_id);
