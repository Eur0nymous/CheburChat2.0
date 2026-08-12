using Microsoft.EntityFrameworkCore;
using CheburChat.Application.Interfaces;
using CheburChat.Donain;
using CheburChat.Persistence.EntityTypeConfig;

namespace CheburChat.Persistence
{
    public class ChChatDbContext : DbContext, IChChatDbContext
    {
        public DbSet<User> Users { get; set; } = null!; 
        public DbSet<Post> Posts { get; set; } = null!;
        public DbSet<Comment> Comments { get; set; } = null!;
        public DbSet<Like> Likes { get; set; } = null!;
        public DbSet<Reaction> Reactions { get; set; } = null!;
        public DbSet<Friend> Friends { get; set; } = null!;
        public DbSet<Message> Messages { get; set; } = null!;
        public DbSet<GroupChat> GroupChats { get; set; } = null!;
        public DbSet<GroupMember> GroupMembers { get; set; } = null!;
        public DbSet<GroupMessage> GroupMessages { get; set; } = null!;
        public DbSet<Notification> Notifications { get; set; } = null!;
        public DbSet<Call> Calls { get; set; } = null!;

        public ChChatDbContext(DbContextOptions<ChChatDbContext> options)
            : base(options) { }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            builder.ApplyConfiguration(new UserConfig());
            builder.ApplyConfiguration(new PostConfig());
            builder.ApplyConfiguration(new CommentConfig());
            builder.ApplyConfiguration(new LikeConfig());
            builder.ApplyConfiguration(new ReactionConfig());
            builder.ApplyConfiguration(new FriendConfig());
            builder.ApplyConfiguration(new MessageConfig());
            builder.ApplyConfiguration(new GroupChatConfig());
            builder.ApplyConfiguration(new GroupMemberConfig());
            builder.ApplyConfiguration(new GroupMessageConfig());
            builder.ApplyConfiguration(new NotificationConfig());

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