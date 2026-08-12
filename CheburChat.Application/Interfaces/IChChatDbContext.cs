using Microsoft.EntityFrameworkCore;
using CheburChat.Donain;

namespace CheburChat.Application.Interfaces
{
    public interface IChChatDbContext
    {
        // ===== USER =====
        DbSet<User> Users { get; set; }

        // ===== POSTS =====
        DbSet<Post> Posts { get; set; }

        // ===== COMMENTS =====
        DbSet<Comment> Comments { get; set; }

        // ===== LIKES =====
        DbSet<Like> Likes { get; set; }

        // ===== REACTIONS =====
        DbSet<Reaction> Reactions { get; set; }

        // ===== FRIENDS =====
        DbSet<Friend> Friends { get; set; }

        // ===== MESSAGES =====
        DbSet<Message> Messages { get; set; }

        // ===== GROUP CHATS =====
        DbSet<GroupChat> GroupChats { get; set; }
        DbSet<GroupMember> GroupMembers { get; set; }
        DbSet<GroupMessage> GroupMessages { get; set; }

        // ===== NOTIFICATIONS =====
        DbSet<Notification> Notifications { get; set; }

        DbSet<Call> Calls { get; set; }

        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}