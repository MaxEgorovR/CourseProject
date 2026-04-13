using CourseProject.Models;
using CourseProject.Models.DB;
using CourseProject.Models.Requests;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq.Expressions;
using System.Net;
using System.Net.Mail;
using System.Text.Json;

SQLitePCL.Batteries.Init();

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors();
builder.Services.AddDbContext<AppDbContext>(options =>
options.UseSqlite("Data Source=app.db"));
var app = builder.Build();

// Настраиваем CORS: разрешаем любые адреса, методы и заголовки
app.UseCors(policy => policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

// Стандартный маршрут для проверки
app.MapGet("/", () => "Hello World!");

app.MapPost("/register", async (CourseProject.Models.Requests.RegisterRequest req, AppDbContext db) =>
{
    string result;
    User user = await db.Users.FirstOrDefaultAsync(u => u.Username == req.Username);

    if (user == null)
    {
        // Новый пользователь
        user = new User
        {
            Username = req.Username,
            Email = req.Email,
            Password = HashPassword(req.Password)
        };
        await db.Users.AddAsync(user);
        await db.SaveChangesAsync();
        result = "Регистрация успешна";
    }
    else
    {
        // Существующий – проверяем пароль
        if (user.Password != HashPassword(req.Password))
        {
            return Results.Unauthorized();
        }
        result = "Вход выполнен";
    }

    return Results.Ok(new { userId = user.Id, username = user.Username, result = result });
});

app.MapPost("/application", async (HttpRequest request, ILogger<Program> logger, IConfiguration config, AppDbContext db) =>
{
    // 1. Чтение данных формы
    var form = await request.ReadFromJsonAsync<ApplicationForm>();
    if (form == null || string.IsNullOrWhiteSpace(form.Name) || string.IsNullOrWhiteSpace(form.Phone))
    {
        return Results.BadRequest(new { success = false, message = "Имя и телефон обязательны для заполнения" });
    }

    // 2. Логирование
    logger.LogInformation("Получена заявка: {Name}, {Phone}, {Email}, {Comment}, UserId={UserId}",
        form.Name, form.Phone, form.Email, form.Comment, form.UserId);

    // 3. Сохранение в файл
    var logLine = JsonSerializer.Serialize(new
    {
        Data = form,
        Timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ")
    }) + Environment.NewLine;
    await File.AppendAllTextAsync("application.log", logLine);

    // 4. Сохранение в БД
    form.Status = "Новая";
    await db.Applications.AddAsync(form);
    await db.SaveChangesAsync();
    logger.LogInformation("Заявка сохранена в БД с Id={Id}", form.Id);

    // 5. Отправка письма на email из формы (если указан)
    if (!string.IsNullOrEmpty(form.Email))
    {
        try
        {
            var smtpSettings = config.GetSection("SmtpSettings").Get<SmtpSettings>();
            if (smtpSettings != null && !string.IsNullOrEmpty(smtpSettings.Host))
            {
                await SendEmailUsingSmtpClient(form, smtpSettings, logger);
            }
            else
            {
                logger.LogWarning("SMTP настройки не заданы");
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Не удалось отправить письмо на {Email}", form.Email);
        }
    }

    return Results.Created("/application", new { success = true, message = "Заявка принята", data = form });
});

// Функция отправки письма через встроенный SmtpClient
async Task SendEmailUsingSmtpClient(ApplicationForm form, SmtpSettings settings, ILogger logger)
{
    string subject = $"Новая заявка от {form.Name}";
    string body = $@"
        <h2>Уважаемый(ая) {form.Name}!</h2>
        <p>Спасибо за вашу заявку. Мы получили следующие данные:</p>
        <ul>
            <li><strong>Имя:</strong> {form.Name}</li>
            <li><strong>Телефон:</strong> {form.Phone}</li>
            <li><strong>Email:</strong> {form.Email}</li>
            <li><strong>Комментарий:</strong> {form.Comment}</li>
        </ul>
        <p>Наш менеджер свяжется с вами в ближайшее время.</p>
        <hr/>
        <small>Это автоматическое сообщение, пожалуйста, не отвечайте на него.</small>
    ";

    using var smtp = new SmtpClient(settings.Host, settings.Port);
    smtp.EnableSsl = settings.EnableSsl;
    smtp.Credentials = new NetworkCredential(settings.UserName, settings.Password);

    using var mail = new MailMessage
    {
        From = new MailAddress(settings.From),
        Subject = subject,
        Body = body,
        IsBodyHtml = true
    };
    mail.To.Add(form.Email);

    await smtp.SendMailAsync(mail);
    logger.LogInformation("Письмо успешно отправлено на {Email}", form.Email);
}

// ======== НОВЫЙ МАРШРУТ: КАЛЬКУЛЯТОР ========
app.MapPost("/calculate", async (CalcRequest req, AppDbContext db) =>
{
    double result = 0;
    string history = "";
    try
    {
        Calculator calc = new CourseProject.Models.Calculator();
        result = calc.Calc(req.Num1, req.Num2, Char.Parse(req.Operation));

        if (req.UserId != -1)
        {
            var calcHis = new CalcHistory();
            calcHis.UserId = req.UserId;
            calcHis.Expression = $"{req.Num1} {req.Operation} {req.Num2}";
            calcHis.Result = result;

            history = await GetHistory(calcHis, req, db);
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine(ex.Message);
    }

    return Results.Ok(new { result = result, history = history });
});

// Получение данных пользователя
app.MapGet("/user/{id}", async (int id, AppDbContext db) =>
{
    var user = await db.Users.FindAsync(id);
    if (user == null) return Results.NotFound();
    return Results.Ok(new { user.Id, user.Username, user.Email, user.Avatar });
});

// Обновление данных пользователя
app.MapPut("/user/{id}", async (int id, UserUpdateRequest update, AppDbContext db) =>
{
    var user = await db.Users.FindAsync(id);
    if (user == null) return Results.NotFound();

    if (!string.IsNullOrWhiteSpace(update.Username))
        user.Username = update.Username;

    if (!string.IsNullOrWhiteSpace(update.Password))
        user.Password = HashPassword(update.Password);

    if (!string.IsNullOrWhiteSpace(update.Email))
        user.Email = update.Email;

    if (!string.IsNullOrWhiteSpace(update.Avatar))
        user.Avatar = update.Avatar;

    await db.SaveChangesAsync();
    return Results.Ok(new { user.Id, user.Username, user.Email, user.Avatar });
});

// Загрузка аватарки
app.MapPost("/user/{id}/avatar", async (int id, HttpRequest request, AppDbContext db) =>
{
    try
    {
        var user = await db.Users.FindAsync(id);
        if (user == null) return Results.NotFound("Пользователь не найден");

        if (!request.HasFormContentType)
            return Results.BadRequest("Неверный тип контента. Ожидается multipart/form-data.");

        var form = await request.ReadFormAsync();
        var file = form.Files["avatar"];
        if (file == null || file.Length == 0)
            return Results.BadRequest("Файл не загружен");

        const long maxFileSize = 5 * 1024 * 1024;
        if (file.Length > maxFileSize)
            return Results.BadRequest("Файл слишком большой. Максимальный размер 5 МБ.");

        var allowedTypes = new[] { "image/jpeg", "image/png", "image/gif", "image/webp" };
        if (!allowedTypes.Contains(file.ContentType.ToLowerInvariant()))
            return Results.BadRequest("Недопустимый тип файла. Поддерживаются JPEG, PNG, GIF, WEBP.");

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms);
        var base64 = Convert.ToBase64String(ms.ToArray());
        user.Avatar = $"data:{file.ContentType};base64,{base64}";
        await db.SaveChangesAsync();

        return Results.Ok(new { success = true });
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Ошибка загрузки аватарки: {ex.Message}");
        Console.WriteLine(ex.StackTrace);
        return Results.Problem("Внутренняя ошибка сервера");
    }
});

// Получение истории вычислений пользователя
app.MapGet("/user/{id}/history", async (int id, AppDbContext db) =>
{
    var history = await db.Histories
        .Where(h => h.UserId == id)
        .OrderByDescending(h => h.Id)
        .ToListAsync();
    return Results.Ok(history);
});

// Получить все заявки пользователя
app.MapGet("/user/{userId}/applications", async (int userId, AppDbContext db) =>
{
    var applications = await db.Applications
        .Where(a => a.UserId == userId)
        .OrderByDescending(a => a.Id)
        .ToListAsync();
    return Results.Ok(applications);
});

// Получить ВСЕ заявки (для админа) - теперь с проверкой userId
app.MapGet("/admin/applications", async (int userId, AppDbContext db) =>
{
    // Проверка прав администратора
    var admin = await db.Users.FindAsync(userId);
    if (admin == null || admin.Email != "maxon.edition31@gmail.com")
        return Results.Forbid();

    var applications = await db.Applications
        .OrderByDescending(a => a.Id)
        .ToListAsync();
    return Results.Ok(applications);
});

// Получить заявку по ID (для админа) - тоже с проверкой
app.MapGet("/admin/application/{id}", async (int id, int userId, AppDbContext db) =>
{
    var admin = await db.Users.FindAsync(userId);
    if (admin == null || admin.Email != "maxon.edition31@gmail.com")
        return Results.Forbid();

    var app = await db.Applications.FindAsync(id);
    return app == null ? Results.NotFound() : Results.Ok(app);
});

// Обновить статус заявки (для админа) - с проверкой
app.MapPut("/admin/application/{id}/status", async (int id, string newStatus, int userId, AppDbContext db) =>
{
    var admin = await db.Users.FindAsync(userId);
    if (admin == null || admin.Email != "maxon.edition31@gmail.com")
        return Results.Forbid();

    var app = await db.Applications.FindAsync(id);
    if (app == null) return Results.NotFound();
    app.Status = newStatus;
    await db.SaveChangesAsync();
    return Results.Ok(new { id, status = newStatus });
});

// Запуск сервера
app.Run();

// Вспомогательная функция хэширования
static string HashPassword(string password)
{
    using var sha256 = System.Security.Cryptography.SHA256.Create();
    var bytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(password));
    return Convert.ToBase64String(bytes);
}

async Task<string> GetHistory(CalcHistory calcHis, CalcRequest req, AppDbContext db)
{
    string history = "";
    User us = await db.Users.FirstOrDefaultAsync(u => u.Id == req.UserId);

    if (us != null)
    {
        await db.Histories.AddAsync(calcHis);
        await db.SaveChangesAsync();
        var tmp = db.Histories.Where(ch => ch.UserId == calcHis.UserId).ToList();

        foreach (var elem in tmp)
        {
            history += elem.Expression + " = " + elem.Result + "    ";
        }
    }

    return history;
}

// ==========================================
// Модель данных (Класс) для калькулятора
// ==========================================
// C# автоматически сопоставит JSON от JS с этими свойствами.
// Свойства обязательно должны быть с большой буквы (C# сам поймет, если в JS были с маленькой).

class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
    public DbSet<User> Users { get; set; }
    public DbSet<CalcHistory> Histories { get; set; }
    public DbSet<ApplicationForm> Applications { get; set; }
}