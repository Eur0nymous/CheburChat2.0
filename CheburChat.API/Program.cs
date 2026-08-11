using CheburChat.Application.Interfaces;
using CheburChat.Application.Services;
using CheburChat.Application.Validators;
using CheburChat.Persistence;
using CheburChat.Donain;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Добавляем DbContext с SQLite
builder.Services.AddDbContext<ChChatDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Регистрируем интерфейс
builder.Services.AddScoped<IChChatDbContext, ChChatDbContext>();

// Регистрируем валидаторы
builder.Services.AddValidatorsFromAssemblyContaining<UserValidator>();

// Регистрируем сервисы
builder.Services.AddScoped<UserService>();

// ===== SWAGGER =====
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "CheburChat API",
        Version = "v1",
        Description = "API для чат-приложения CheburChat"
    });
});

var app = builder.Build();

// ===== SWAGGER UI =====
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "CheburChat API v1");
    });
}

// Инициализация БД
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ChChatDbContext>();
    DbInit.Init(context);
}

// ===== ЭНДПОИНТЫ =====

// GET: /
app.MapGet("/", () => "Hello World!");

// POST: /users - создать пользователя
app.MapPost("/users", async (UserService userService, User user) =>
{
    try
    {
        var createdUser = await userService.AddUserAsync(user);
        return Results.Created($"/users/{createdUser.Id}", createdUser);
    }
    catch (ValidationException ex)
    {
        return Results.BadRequest(ex.Errors.Select(e => e.ErrorMessage));
    }
    catch (InvalidOperationException ex)
    {
        return Results.Conflict(ex.Message);
    }
});

// GET: /users - получить всех пользователей
app.MapGet("/users", async (UserService userService) =>
{
    var users = await userService.GetAllUsersAsync();
    return Results.Ok(users);
});

// GET: /users/{id} - получить пользователя по ID
app.MapGet("/users/{id}", async (UserService userService, Guid id) =>
{
    var user = await userService.GetUserByIdAsync(id);
    return user is not null ? Results.Ok(user) : Results.NotFound();
});

// PUT: /users - обновить пользователя
app.MapPut("/users", async (UserService userService, User user) =>
{
    try
    {
        var updatedUser = await userService.UpdateUserAsync(user);
        return Results.Ok(updatedUser);
    }
    catch (ValidationException ex)
    {
        return Results.BadRequest(ex.Errors.Select(e => e.ErrorMessage));
    }
    catch (ArgumentException ex)
    {
        return Results.NotFound(ex.Message);
    }
});

// DELETE: /users/{id} - удалить пользователя
app.MapDelete("/users/{id}", async (UserService userService, Guid id) =>
{
    try
    {
        await userService.DeleteUserAsync(id);
        return Results.NoContent();
    }
    catch (ArgumentException ex)
    {
        return Results.NotFound(ex.Message);
    }
});

app.Run();