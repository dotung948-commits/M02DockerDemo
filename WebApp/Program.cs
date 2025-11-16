using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using WebApp.Data;
using WebApp.Models;

var builder = WebApplication.CreateBuilder(args);

// ====== Đăng ký DbContext dùng SQL Server ======
builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
});

// ====== Đăng ký Swagger (OpenAPI 3) ======
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "WebApp API",
        Version = "v1",
        Description = "Task Manager demo cho môi trường dev bằng Docker"
    });
});

var app = builder.Build();

// ====== Tự tạo DB & seed dữ liệu mẫu ======
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();

    if (!db.Tasks.Any())
    {
        db.Tasks.AddRange(
            new TaskItem { Title = "Học Docker", IsDone = false },
            new TaskItem { Title = "Làm môi trường dev ASP.NET Core + SQL", IsDone = false },
            new TaskItem { Title = "Hoàn thành demo M02", IsDone = false }
        );
        db.SaveChanges();
    }
}

// ====== Pipeline ======
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "WebApp v1");
    });
}

app.UseHttpsRedirection();

// phục vụ frontend từ wwwroot/index.html
app.UseDefaultFiles();
app.UseStaticFiles();

// ====== API test ======
app.MapGet("/hello", () => new { message = "API ASP.NET Core đang chạy trong Docker!" });

// ====== CRUD /tasks ======

// READ ALL
app.MapGet("/tasks", async (AppDbContext db) =>
    Results.Ok(await db.Tasks.OrderBy(t => t.Id).ToListAsync()));

// READ ONE
app.MapGet("/tasks/{id:int}", async (int id, AppDbContext db) =>
{
    var task = await db.Tasks.FindAsync(id);
    return task is null ? Results.NotFound() : Results.Ok(task);
});

// CREATE
app.MapPost("/tasks", async (TaskItem task, AppDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(task.Title))
        return Results.BadRequest("Title is required");

    db.Tasks.Add(task);
    await db.SaveChangesAsync();
    return Results.Created($"/tasks/{task.Id}", task);
});

// UPDATE
app.MapPut("/tasks/{id:int}", async (int id, TaskItem input, AppDbContext db) =>
{
    var task = await db.Tasks.FindAsync(id);
    if (task is null) return Results.NotFound();

    task.Title = input.Title;
    task.IsDone = input.IsDone;

    await db.SaveChangesAsync();
    return Results.Ok(task);
});

// DELETE
app.MapDelete("/tasks/{id:int}", async (int id, AppDbContext db) =>
{
    var task = await db.Tasks.FindAsync(id);
    if (task is null) return Results.NotFound();

    db.Tasks.Remove(task);
    await db.SaveChangesAsync();
    return Results.NoContent();
});

app.Run();
