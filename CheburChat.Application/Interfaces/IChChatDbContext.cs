using Microsoft.EntityFrameworkCore;
using CheburChat.Donain;  // ← Убедитесь, что здесь Domain или Donain

namespace CheburChat.Application.Interfaces
{
    public interface IChChatDbContext
    {
        DbSet<User> Users { get; set; }  // ← Явно указываем Domain.User
        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}