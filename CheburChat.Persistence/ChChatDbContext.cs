using Microsoft.EntityFrameworkCore;
using CheburChat.Application.Interfaces;
using CheburChat.Donain;
using CheburChat.Persistence.EntityTypeConfig;

namespace CheburChat.Persistence
{
    public class ChChatDbContext : DbContext, IChChatDbContext
    {
        public DbSet<User> Users { get; set; } = null!;

        public ChChatDbContext(DbContextOptions<ChChatDbContext> options)
            : base(options) { }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            builder.ApplyConfiguration(new UserConfig());
            base.OnModelCreating(builder);
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            var entries = ChangeTracker
                .Entries()
                .Where(e => e.Entity is BaseEntity &&
                            (e.State == EntityState.Added || e.State == EntityState.Modified));

            foreach (var entityEntry in entries)
            {
                if (entityEntry.State == EntityState.Added)
                {
                    ((BaseEntity)entityEntry.Entity).CreateTime = DateTime.UtcNow;
                }
                else if (entityEntry.State == EntityState.Modified)
                {
                    ((BaseEntity)entityEntry.Entity).EditTime = DateTime.UtcNow;
                }
            }

            return await base.SaveChangesAsync(cancellationToken);
        }
    }
}