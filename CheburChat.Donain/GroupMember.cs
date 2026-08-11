using System.ComponentModel.DataAnnotations;

namespace CheburChat.Donain
{
    public class GroupMember
    {
        [Required]
        public int GroupId { get; set; }

        [Required]
        public string Username { get; set; } = string.Empty;

        public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

        // Навигационное свойство
        public GroupChat? Group { get; set; }
    }
}