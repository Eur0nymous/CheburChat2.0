using System.ComponentModel.DataAnnotations;

namespace CheburChat.Donain
{
    public class Reaction : BaseEntity
    {
        [Required]
        public int PostId { get; set; }

        [Required]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string Emoji { get; set; } = "❤️"; // ❤️, 🔥, 😂, 😢, 😡

        // Навигационное свойство
        public Post? Post { get; set; }
    }
}