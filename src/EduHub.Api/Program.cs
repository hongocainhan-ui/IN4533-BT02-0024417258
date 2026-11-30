// EduHub mini – ASP.NET Core Minimal API kết nối PostgreSQL bằng Npgsql.
// Chuỗi kết nối đọc từ cấu hình "ConnectionStrings:EduHub" (user-secrets hoặc biến môi trường),
// KHÔNG ghi mật khẩu trong mã nguồn. Mọi câu SQL đều dùng tham số, không nối chuỗi.

using Npgsql;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("EduHub")
    ?? throw new InvalidOperationException(
        "Chưa cấu hình ConnectionStrings:EduHub. Xem README.md, mục 'Cấu hình chuỗi kết nối'.");

builder.Services.AddSingleton(NpgsqlDataSource.Create(connectionString));
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

const string ProblemBase = "https://eduhub.example.com/problems/";

// ---------------------------------------------------------------------------
// 1. GET /api/v1/courses/{courseId}/registrations – danh sách đăng ký của khoá học
// ---------------------------------------------------------------------------
app.MapGet("/api/v1/courses/{courseId:int}/registrations",
    async (int courseId, NpgsqlDataSource db, HttpContext http) =>
{
    await using var conn = await db.OpenConnectionAsync();

    if (!await CourseExistsAsync(conn, courseId))
        return NotFound("course-not-found", "Không tìm thấy khoá học",
            $"Khoá học có id {courseId} không tồn tại.", http);

    const string sql = """
        SELECT r.id, r.member_id, m.full_name, r.course_id, r.status, r.created_at
        FROM registrations r
        JOIN members m ON m.id = r.member_id
        WHERE r.course_id = @courseId
        ORDER BY r.id
        """;
    await using var cmd = new NpgsqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("courseId", courseId);

    var list = new List<RegistrationDto>();
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        list.Add(new RegistrationDto(
            Id: reader.GetInt32(0),
            MemberId: reader.GetInt32(1),
            MemberName: reader.GetString(2),
            CourseId: reader.GetInt32(3),
            Status: reader.GetString(4),
            CreatedAt: reader.GetFieldValue<DateTimeOffset>(5)));
    }

    return Results.Ok(list);
});

// ---------------------------------------------------------------------------
// 2. POST /api/v1/courses/{courseId}/registrations – tạo đăng ký
// ---------------------------------------------------------------------------
app.MapPost("/api/v1/courses/{courseId:int}/registrations",
    async (int courseId, CreateRegistrationRequest? body, NpgsqlDataSource db, HttpContext http) =>
{
    if (body?.MemberId is not > 0)
        return Results.Problem(
            type: ProblemBase + "invalid-request",
            title: "Dữ liệu không hợp lệ",
            detail: "Trường memberId là bắt buộc và phải là số nguyên dương.",
            statusCode: StatusCodes.Status400BadRequest,
            instance: http.Request.Path);

    var memberId = body.MemberId.Value;
    await using var conn = await db.OpenConnectionAsync();

    if (!await CourseExistsAsync(conn, courseId))
        return NotFound("course-not-found", "Không tìm thấy khoá học",
            $"Khoá học có id {courseId} không tồn tại.", http);

    await using (var check = new NpgsqlCommand("SELECT 1 FROM members WHERE id = @id", conn))
    {
        check.Parameters.AddWithValue("id", memberId);
        if (await check.ExecuteScalarAsync() is null)
            return NotFound("member-not-found", "Không tìm thấy thành viên",
                $"Thành viên có id {memberId} không tồn tại.", http);
    }

    const string sql = """
        INSERT INTO registrations (member_id, course_id)
        VALUES (@memberId, @courseId)
        RETURNING id, status, created_at
        """;
    await using var cmd = new NpgsqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("memberId", memberId);
    cmd.Parameters.AddWithValue("courseId", courseId);

    try
    {
        await using var reader = await cmd.ExecuteReaderAsync();
        await reader.ReadAsync();
        var id = reader.GetInt32(0);
        var created = new
        {
            id,
            memberId,
            courseId,
            status = reader.GetString(1),
            createdAt = reader.GetFieldValue<DateTimeOffset>(2)
        };
        return Results.Created($"/api/v1/registrations/{id}", created);
    }
    catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
    {
        // Vi phạm UNIQUE (member_id, course_id) → trùng đăng ký
        return Results.Problem(
            type: ProblemBase + "duplicate-registration",
            title: "Thành viên đã đăng ký khoá học này",
            detail: $"Thành viên có id {memberId} đã có phiếu đăng ký cho khoá học có id {courseId}.",
            statusCode: StatusCodes.Status409Conflict,
            instance: http.Request.Path);
    }
});

// ---------------------------------------------------------------------------
// 3 + 4. PATCH /api/v1/registrations/{id} – xác nhận hoặc huỷ đăng ký
// ---------------------------------------------------------------------------
app.MapPatch("/api/v1/registrations/{id:int}",
    async (int id, UpdateStatusRequest? body, NpgsqlDataSource db, HttpContext http) =>
{
    var newStatus = body?.Status;
    if (newStatus is not ("confirmed" or "cancelled"))
        return Results.Problem(
            type: ProblemBase + "invalid-request",
            title: "Dữ liệu không hợp lệ",
            detail: "Trường status chỉ nhận 'confirmed' hoặc 'cancelled'.",
            statusCode: StatusCodes.Status400BadRequest,
            instance: http.Request.Path);

    await using var conn = await db.OpenConnectionAsync();

    string? current;
    await using (var get = new NpgsqlCommand("SELECT status FROM registrations WHERE id = @id", conn))
    {
        get.Parameters.AddWithValue("id", id);
        current = (string?)await get.ExecuteScalarAsync();
    }

    if (current is null)
        return NotFound("registration-not-found", "Không tìm thấy phiếu đăng ký",
            $"Phiếu đăng ký có id {id} không tồn tại.", http);

    if (current == "cancelled")
        return Results.Problem(
            type: ProblemBase + "registration-cancelled",
            title: "Phiếu đăng ký đã bị huỷ",
            detail: $"Phiếu đăng ký có id {id} đã bị huỷ, không thể chuyển sang '{newStatus}'.",
            statusCode: StatusCodes.Status409Conflict,
            instance: http.Request.Path);

    const string sql = """
        UPDATE registrations SET status = @status
        WHERE id = @id
        RETURNING id, member_id, course_id, status, created_at
        """;
    await using var cmd = new NpgsqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("status", newStatus);
    cmd.Parameters.AddWithValue("id", id);

    await using var reader = await cmd.ExecuteReaderAsync();
    await reader.ReadAsync();
    return Results.Ok(new
    {
        id = reader.GetInt32(0),
        memberId = reader.GetInt32(1),
        courseId = reader.GetInt32(2),
        status = reader.GetString(3),
        createdAt = reader.GetFieldValue<DateTimeOffset>(4)
    });
});

app.Run();

// ---------------------------------------------------------------------------
// Hàm phụ trợ
// ---------------------------------------------------------------------------
static async Task<bool> CourseExistsAsync(NpgsqlConnection conn, int courseId)
{
    await using var cmd = new NpgsqlCommand("SELECT 1 FROM courses WHERE id = @id", conn);
    cmd.Parameters.AddWithValue("id", courseId);
    return await cmd.ExecuteScalarAsync() is not null;
}

static IResult NotFound(string type, string title, string detail, HttpContext http) =>
    Results.Problem(
        type: "https://eduhub.example.com/problems/" + type,
        title: title,
        detail: detail,
        statusCode: StatusCodes.Status404NotFound,
        instance: http.Request.Path);

// ---------------------------------------------------------------------------
// Kiểu dữ liệu request / response
// ---------------------------------------------------------------------------
record CreateRegistrationRequest(int? MemberId);
record UpdateStatusRequest(string? Status);
record RegistrationDto(int Id, int MemberId, string MemberName, int CourseId, string Status, DateTimeOffset CreatedAt);
