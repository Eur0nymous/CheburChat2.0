using CheburChat.Donain;  // ← или Donain
using CheburChat.Application.Interfaces;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace CheburChat.Application.Services
{
    public class UserService
    {
        private readonly IChChatDbContext _context;
        private readonly IValidator<User> _validator;  // ← Domain.User

        public UserService(IChChatDbContext context, IValidator<User> validator)
        {
            _context = context;
            _validator = validator;
        }

        public async Task<User> AddUserAsync(User user)  // ← Domain.User
        {
            var validationResult = await _validator.ValidateAsync(user);
            if (!validationResult.IsValid)
            {
                throw new ValidationException(validationResult.Errors);
            }

            var existingUser = await _context.Users
                .FirstOrDefaultAsync(u => u.UserName == user.UserName);

            if (existingUser != null)
                throw new InvalidOperationException("Пользователь с таким именем уже существует");

            user.Id = Guid.NewGuid();
            await _context.Users.AddAsync(user);
            await _context.SaveChangesAsync(CancellationToken.None);

            return user;
        }

        public async Task<User?> GetUserByIdAsync(Guid id)  // ← Domain.User
        {
            return await _context.Users.FindAsync(id);
        }

        public async Task<List<User>> GetAllUsersAsync()  // ← Domain.User
        {
            return await _context.Users.ToListAsync();
        }

        public async Task<User> UpdateUserAsync(User user)  // ← Domain.User
        {
            var validationResult = await _validator.ValidateAsync(user);
            if (!validationResult.IsValid)
            {
                throw new ValidationException(validationResult.Errors);
            }

            var existingUser = await _context.Users.FindAsync(user.Id);
            if (existingUser == null)
                throw new ArgumentException("Пользователь не найден");

            existingUser.UserName = user.UserName;
            existingUser.Email = user.Email;
            existingUser.Bio = user.Bio;

            await _context.SaveChangesAsync(CancellationToken.None);
            return existingUser;
        }

        public async Task DeleteUserAsync(Guid id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
                throw new ArgumentException("Пользователь не найден");

            _context.Users.Remove(user);
            await _context.SaveChangesAsync(CancellationToken.None);
        }
    }
}