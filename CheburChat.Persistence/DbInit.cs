using Microsoft.EntityFrameworkCore;

namespace CheburChat.Persistence
{
    public static class DbInit
    {
        public static void Init(ChChatDbContext context)
        {
            // Для SQLite лучше использовать Migrate
            context.Database.EnsureCreated();
            // или context.Database.Migrate();
        }
    }
}