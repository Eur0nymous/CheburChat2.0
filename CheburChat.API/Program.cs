using System.Text;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using CheburChat.API.Hubs;
using CheburChat.Application.Interfaces;
using CheburChat.Application.Services;
using CheburChat.Application.Validators;
using CheburChat.Persistence;
using CheburChat.Donain;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using CheburChat.Application.DTOs;
using CheburChat.Application.DTOs.Post;

var builder = WebApplication.CreateBuilder(args);

// ============================================================
// ===== БАЗА ДАННЫХ =====
// ============================================================
builder.Services.AddDbContext<ChChatDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// ============================================================
// ===== INTERFACES & VALIDATORS =====
// ============================================================
builder.Services.AddScoped<IChChatDbContext, ChChatDbContext>();
builder.Services.AddValidatorsFromAssemblyContaining<UserValidator>();

// ============================================================
// ===== СЕРВИСЫ =====
// ============================================================
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<PostService>();
builder.Services.AddScoped<FriendService>();
builder.Services.AddScoped<MessageService>();
builder.Services.AddScoped<JwtService>();
builder.Services.AddScoped<FileService>();

// ============================================================
// ===== JWT АУТЕНТИФИКАЦИЯ =====
// ============================================================
var jwtSecret = builder.Configuration["Jwt:SecretKey"] ?? "cheburchat-super-secret-key-2024-very-long-and-secure!";
var key = Encoding.UTF8.GetBytes(jwtSecret);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateIssuer = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "CheburChat",
        ValidateAudience = true,
        ValidAudience = builder.Configuration["Jwt:Audience"] ?? "CheburChatUsers",
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero,
        NameClaimType = ClaimTypes.Name
    };

    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/chathub"))
            {
                context.Token = accessToken;
            }
            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorization();

// ============================================================
// ===== SIGNALR =====
// ============================================================
builder.Services.AddSignalR();

// ============================================================
// ===== SWAGGER =====
// ============================================================
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "CheburChat API",
        Version = "v1",
        Description = "API для чат-приложения CheburChat"
    });

    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Введите токен в формате: Bearer {ваш_токен}"
    });

    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// ============================================================
// ===== STATIC FILES =====
// ============================================================
app.UseStaticFiles();

// ============================================================
// ===== SWAGGER UI =====
// ============================================================
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "CheburChat API v1");
    });
}

// ============================================================
// ===== АУТЕНТИФИКАЦИЯ =====
// ============================================================
app.UseAuthentication();
app.UseAuthorization();

// ============================================================
// ===== DB INIT =====
// ============================================================
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ChChatDbContext>();
    DbInit.Init(context);
}

// ============================================================
// ===== AUTH ENDPOINTS =====
// ============================================================

app.MapPost("/auth/register", async (UserService userService, RegisterDto dto) =>
{
    try
    {
        var result = await userService.RegisterAsync(dto);
        return Results.Ok(result);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/auth/login", async (UserService userService, LoginDto dto) =>
{
    try
    {
        var result = await userService.LoginAsync(dto);
        return Results.Ok(result);
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Unauthorized();
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

// ============================================================
// ===== USER ENDPOINTS =====
// ============================================================

app.MapGet("/", () => "Hello World!");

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

app.MapGet("/users", async (UserService userService) =>
{
    var users = await userService.GetAllUsersAsync();
    return Results.Ok(users);
});

app.MapGet("/users/{id}", async (UserService userService, int id) =>
{
    var user = await userService.GetUserByIdAsync(id);
    return user is not null ? Results.Ok(user) : Results.NotFound();
});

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

app.MapDelete("/users/{id}", async (UserService userService, int id) =>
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

// ============================================================
// ===== PROFILE ENDPOINT (multipart/form-data) =====
// ============================================================

app.MapPost("/profile/update", async (UserService userService, HttpContext http) =>
{
    var username = http.User?.Identity?.Name ?? "Anonymous";
    if (string.IsNullOrEmpty(username))
        return Results.Unauthorized();

    var user = await userService.GetUserByUsernameAsync(username);
    if (user == null)
        return Results.NotFound("Пользователь не найден");

    var form = await http.Request.ReadFormAsync();
    var bio = form["bio"].ToString();
    var city = form["city"].ToString();
    var avatarFile = form.Files.FirstOrDefault(f => f.Name == "avatar");

    var fileService = http.RequestServices.GetRequiredService<FileService>();

    if (!string.IsNullOrEmpty(user.Avatar))
    {
        fileService.DeleteFile(user.Avatar);
    }

    string? avatarPath = null;
    if (avatarFile != null && fileService.IsValidImage(avatarFile))
    {
        avatarPath = await fileService.SaveFileAsync(avatarFile, "avatars");
    }

    user.Bio = bio ?? user.Bio;
    user.City = city ?? user.City;
    if (avatarPath != null)
        user.Avatar = avatarPath;

    await userService.UpdateUserAsync(user);

    return Results.Ok(new { message = "Профиль обновлён", avatar = user.Avatar });
}).RequireAuthorization();

// ============================================================
// ===== POST ENDPOINTS (multipart/form-data) =====
// ============================================================

app.MapPost("/posts", async (PostService postService, HttpContext http) =>
{
    var username = http.User?.Identity?.Name ?? "Anonymous";
    if (string.IsNullOrEmpty(username))
        return Results.Unauthorized();

    var form = await http.Request.ReadFormAsync();
    var content = form["content"].ToString();
    var imageFile = form.Files.FirstOrDefault(f => f.Name == "image");
    var videoFile = form.Files.FirstOrDefault(f => f.Name == "video");

    var fileService = http.RequestServices.GetRequiredService<FileService>();

    string? imagePath = null;
    string? videoPath = null;

    if (imageFile != null && fileService.IsValidImage(imageFile))
    {
        imagePath = await fileService.SaveFileAsync(imageFile, "images");
    }

    if (videoFile != null && fileService.IsValidVideo(videoFile))
    {
        videoPath = await fileService.SaveFileAsync(videoFile, "videos");
    }

    var dto = new CreatePostDto
    {
        Content = content ?? string.Empty,
        Image = imagePath,
        Video = videoPath
    };

    try
    {
        var result = await postService.CreatePostAsync(username, dto);
        return Results.Created($"/posts/{result.Id}", result);
    }
    catch (ValidationException ex)
    {
        return Results.BadRequest(ex.Errors.Select(e => e.ErrorMessage));
    }
}).RequireAuthorization();

app.MapGet("/posts", async (PostService postService, HttpContext http, string? sort = "recent") =>
{
    var username = http.User?.Identity?.Name ?? "Anonymous";
    var posts = await postService.GetAllPostsAsync(username, sort ?? "recent");
    return Results.Ok(posts);
});

app.MapGet("/posts/{id}", async (PostService postService, int id, HttpContext http) =>
{
    var username = http.User?.Identity?.Name ?? "Anonymous";
    var post = await postService.GetPostByIdAsync(id, username);
    return post is not null ? Results.Ok(post) : Results.NotFound();
});

app.MapPut("/posts/{id}", async (PostService postService, int id, HttpContext http, UpdatePostDto dto) =>
{
    var username = http.User?.Identity?.Name ?? "Anonymous";
    try
    {
        var result = await postService.UpdatePostAsync(id, username, dto);
        return result is not null ? Results.Ok(result) : Results.NotFound();
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Forbid();
    }
}).RequireAuthorization();

app.MapDelete("/posts/{id}", async (PostService postService, int id, HttpContext http) =>
{
    var username = http.User?.Identity?.Name ?? "Anonymous";
    try
    {
        var result = await postService.DeletePostAsync(id, username);
        return result ? Results.NoContent() : Results.NotFound();
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Forbid();
    }
}).RequireAuthorization();

app.MapPost("/posts/{id}/like", async (PostService postService, int id, HttpContext http) =>
{
    var username = http.User?.Identity?.Name ?? "Anonymous";
    var liked = await postService.ToggleLikeAsync(id, username);
    return Results.Ok(new { liked });
}).RequireAuthorization();

app.MapPost("/posts/{id}/react", async (PostService postService, int id, ReactionDto dto, HttpContext http) =>
{
    var username = http.User?.Identity?.Name ?? "Anonymous";
    var reactions = await postService.ToggleReactionAsync(id, username, dto.Emoji);
    return Results.Ok(new { reactions });
}).RequireAuthorization();

app.MapPost("/posts/{id}/comment", async (PostService postService, int id, HttpContext http, string content) =>
{
    var username = http.User?.Identity?.Name ?? "Anonymous";
    var comment = await postService.AddCommentAsync(id, username, content);
    return Results.Created($"/comments/{comment.Id}", comment);
}).RequireAuthorization();

app.MapDelete("/comments/{id}", async (PostService postService, int id, HttpContext http) =>
{
    var username = http.User?.Identity?.Name ?? "Anonymous";
    try
    {
        var result = await postService.DeleteCommentAsync(id, username);
        return result ? Results.NoContent() : Results.NotFound();
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Forbid();
    }
}).RequireAuthorization();

app.MapPut("/comments/{id}", async (PostService postService, int id, HttpContext http, string content) =>
{
    var username = http.User?.Identity?.Name ?? "Anonymous";
    var result = await postService.EditCommentAsync(id, username, content);
    return result is not null ? Results.Ok(result) : Results.NotFound();
}).RequireAuthorization();

// ============================================================
// ===== FRIEND ENDPOINTS =====
// ============================================================

app.MapPost("/friends/request", async (FriendService friendService, FriendRequestDto dto, HttpContext http) =>
{
    var username = http.User?.Identity?.Name ?? "Anonymous";
    try
    {
        await friendService.SendFriendRequestAsync(username, dto.Username);
        return Results.Ok(new { message = "Заявка отправлена" });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization();

app.MapPost("/friends/accept/{username}", async (FriendService friendService, string username, HttpContext http) =>
{
    var currentUser = http.User?.Identity?.Name ?? "Anonymous";
    try
    {
        await friendService.AcceptFriendRequestAsync(currentUser, username);
        return Results.Ok(new { message = "Заявка принята" });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization();

app.MapPost("/friends/decline/{username}", async (FriendService friendService, string username, HttpContext http) =>
{
    var currentUser = http.User?.Identity?.Name ?? "Anonymous";
    try
    {
        await friendService.DeclineFriendRequestAsync(currentUser, username);
        return Results.Ok(new { message = "Заявка отклонена" });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization();

app.MapDelete("/friends/{username}", async (FriendService friendService, string username, HttpContext http) =>
{
    var currentUser = http.User?.Identity?.Name ?? "Anonymous";
    try
    {
        await friendService.RemoveFriendAsync(currentUser, username);
        return Results.NoContent();
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization();

app.MapGet("/friends", async (FriendService friendService, HttpContext http) =>
{
    var username = http.User?.Identity?.Name ?? "Anonymous";
    if (string.IsNullOrEmpty(username))
        return Results.Ok(new List<FriendResponseDto>());

    var friends = await friendService.GetFriendsAsync(username);
    return Results.Ok(friends ?? new List<FriendResponseDto>());
}).RequireAuthorization();

app.MapGet("/friends/requests", async (FriendService friendService, HttpContext http) =>
{
    var username = http.User?.Identity?.Name ?? "Anonymous";
    if (string.IsNullOrEmpty(username))
        return Results.Ok(new List<FriendRequestDto>());

    var requests = await friendService.GetIncomingRequestsAsync(username);
    return Results.Ok(requests ?? new List<FriendRequestDto>());
}).RequireAuthorization();

// ============================================================
// ===== MESSAGE ENDPOINTS =====
// ============================================================

app.MapPost("/messages", async (MessageService messageService, SendMessageDto dto, HttpContext http) =>
{
    var username = http.User?.Identity?.Name ?? "Anonymous";
    try
    {
        var result = await messageService.SendMessageAsync(username, dto.Receiver, dto.Content, dto.ReplyTo);
        return Results.Created($"/messages/{result.Id}", result);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization();

app.MapGet("/messages/{friend}", async (MessageService messageService, string friend, HttpContext http) =>
{
    var username = http.User?.Identity?.Name ?? "Anonymous";
    var messages = await messageService.GetMessagesWithFriendAsync(username, friend);
    return Results.Ok(messages);
}).RequireAuthorization();

app.MapGet("/messages/conversations", async (MessageService messageService, HttpContext http) =>
{
    var username = http.User?.Identity?.Name ?? "Anonymous";
    var conversations = await messageService.GetConversationsAsync(username);
    return Results.Ok(conversations);
}).RequireAuthorization();

app.MapDelete("/messages/{id}", async (MessageService messageService, int id, HttpContext http) =>
{
    var username = http.User?.Identity?.Name ?? "Anonymous";
    try
    {
        var result = await messageService.DeleteMessageAsync(id, username);
        return result ? Results.NoContent() : Results.NotFound();
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Forbid();
    }
}).RequireAuthorization();

app.MapPut("/messages/{id}", async (MessageService messageService, int id, HttpContext http, string content) =>
{
    var username = http.User?.Identity?.Name ?? "Anonymous";
    var result = await messageService.EditMessageAsync(id, username, content);
    return result is not null ? Results.Ok(result) : Results.NotFound();
}).RequireAuthorization();

// ============================================================
// ===== UPLOAD ENDPOINT (для получения файлов) =====
// ============================================================

app.MapGet("/uploads/{**path}", async (string path) =>
{
    var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", path);
    if (!File.Exists(filePath))
        return Results.NotFound();

    var extension = Path.GetExtension(filePath).ToLowerInvariant();
    var contentType = extension switch
    {
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        ".gif" => "image/gif",
        ".webp" => "image/webp",
        ".mp4" => "video/mp4",
        ".webm" => "video/webm",
        ".mp3" => "audio/mpeg",
        ".wav" => "audio/wav",
        ".ogg" => "audio/ogg",
        _ => "application/octet-stream"
    };

    return Results.File(filePath, contentType);
});

// ============================================================
// ===== SIGNALR HUB =====
// ============================================================

app.MapHub<ChatHub>("/chathub", options =>
{
    options.Transports = Microsoft.AspNetCore.Http.Connections.HttpTransportType.WebSockets |
                         Microsoft.AspNetCore.Http.Connections.HttpTransportType.LongPolling;
});

app.Run();