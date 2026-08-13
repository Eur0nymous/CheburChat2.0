using CheburChat.Donain;
using CheburChat.Application.Interfaces;
using CheburChat.Application.DTOs;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using BCrypt.Net;

namespace CheburChat.Application.Services
{
    public class UserService
    {
        private readonly IChChatDbContext _context;
        private readonly IValidator<User> _validator;
        private readonly JwtService _jwtService;

        public UserService(IChChatDbContext context, IValidator<User> validator, JwtService jwtService)
        {
            _context = context;
            _validator = validator;
            _jwtService = jwtService;
        }

        // ============================================================
        // ===== АУТЕНТИФИКАЦИЯ =====
        // ============================================================

        // Регистрация нового пользователя
        public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
        {
            // Проверка на существование
            var exists = await _context.Users.AnyAsync(u => u.UserName == dto.UserName);
            if (exists)
                throw new InvalidOperationException("Пользователь с таким именем уже существует");

            // Хешируем пароль
            var passwordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);

            var user = new User
            {
                UserName = dto.UserName,
                Email = dto.Email,
                PasswordHash = passwordHash,
                CreateTime = DateTime.UtcNow
            };

            await _context.Users.AddAsync(user);
            await _context.SaveChangesAsync();

            // Генерируем JWT токен
            var token = _jwtService.GenerateToken(user);

            return new AuthResponseDto
            {
                Token = token,
                UserName = user.UserName,
                Avatar = user.Avatar,
                ExpiresAt = DateTime.UtcNow.AddMinutes(1440)
            };
        }

        // Вход пользователя
        public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserName == dto.UserName);
            if (user == null)
                throw new UnauthorizedAccessException("Неверное имя пользователя или пароль");

            // Проверка пароля
            if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
                throw new UnauthorizedAccessException("Неверное имя пользователя или пароль");

            var token = _jwtService.GenerateToken(user);

            return new AuthResponseDto
            {
                Token = token,
                UserName = user.UserName,
                Avatar = user.Avatar,
                ExpiresAt = DateTime.UtcNow.AddMinutes(1440)
            };
        }

        // ============================================================
        // ===== CRUD ПОЛЬЗОВАТЕЛЕЙ =====
        // ============================================================

        // Создание пользователя (старый метод, используйте RegisterAsync)
        public async Task<User> AddUserAsync(User user)
        {
            var validationResult = await _validator.ValidateAsync(user);
            if (!validationResult.IsValid)
                throw new ValidationException(validationResult.Errors);

            var existingUser = await _context.Users
                .FirstOrDefaultAsync(u => u.UserName == user.UserName);
            if (existingUser != null)
                throw new InvalidOperationException("Пользователь с таким именем уже существует");

            // Если пароль не передан, устанавливаем дефолтный хеш
            if (string.IsNullOrEmpty(user.PasswordHash))
                user.PasswordHash = BCrypt.Net.BCrypt.HashPassword("default123");

            await _context.Users.AddAsync(user);
            await _context.SaveChangesAsync();
            return user;
        }

        // Получение всех пользователей
        public async Task<List<User>> GetAllUsersAsync()
        {
            return await _context.Users.ToListAsync();
        }

        // Получение пользователя по ID
        public async Task<User?> GetUserByIdAsync(int id)
        {
            return await _context.Users.FindAsync(id);
        }

        // Получение пользователя по имени
        public async Task<User?> GetUserByUsernameAsync(string username)
        {
            return await _context.Users.FirstOrDefaultAsync(u => u.UserName == username);
        }

        // Обновление пользователя
        public async Task<User> UpdateUserAsync(User user)
        {
            var validationResult = await _validator.ValidateAsync(user);
            if (!validationResult.IsValid)
                throw new ValidationException(validationResult.Errors);

            var existingUser = await _context.Users.FindAsync(user.Id);
            if (existingUser == null)
                throw new ArgumentException("Пользователь не найден");

            existingUser.UserName = user.UserName;
            existingUser.Email = user.Email;
            existingUser.Bio = user.Bio;
            existingUser.Avatar = user.Avatar;
            existingUser.City = user.City;
            existingUser.EditTime = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return existingUser;
        }
        // ===== ОБНОВИТЬ PEER ID =====
        public async Task<bool> UpdatePeerIdAsync(string username, string peerId)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserName == username);
            if (user == null)
                return false;

            user.PeerId = peerId;
            await _context.SaveChangesAsync();
            return true;
        }

        // Удаление пользователя
        public async Task DeleteUserAsync(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
                throw new ArgumentException("Пользователь не найден");

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
        }
    }
}