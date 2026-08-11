using System.ComponentModel.DataAnnotations;

namespace CheburChat.Donain
{
    public class Post : BaseEntity
    {
        [Required]
        public string Username { get; set; } = string.Empty;

        public string Content { get; set; } = string.Empty;

        public string? Image { get; set; }

        public string? Video { get; set; }
    }
}