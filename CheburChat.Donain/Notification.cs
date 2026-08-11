using System.ComponentModel.DataAnnotations;

namespace CheburChat.Donain
{
    public class Notification : BaseEntity
    {
        [Required]
        public string Username { get; set; } = string.Empty;

        [Required]
        public NotificationType Type { get; set; }

        public string? FromUser { get; set; }

        public int? PostId { get; set; }

        public int? CommentId { get; set; }

        public int? GroupId { get; set; }

        public bool IsRead { get; set; }
    }

    public enum NotificationType
    {
        Like,
        Reaction,
        Comment,
        FriendRequest,
        FriendAccepted
    }
}