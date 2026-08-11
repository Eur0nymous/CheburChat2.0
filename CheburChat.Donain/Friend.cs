using System.ComponentModel.DataAnnotations;

namespace CheburChat.Donain
{
    public class Friend : BaseEntity
    {
        [Required]
        public string User1 { get; set; } = string.Empty;

        [Required]
        public string User2 { get; set; } = string.Empty;

        [Required]
        public FriendStatus Status { get; set; } = FriendStatus.Pending;
    }

    public enum FriendStatus
    {
        Pending,
        Accepted,
        Declined
    }
}