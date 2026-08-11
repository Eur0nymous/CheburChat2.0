using System.ComponentModel.DataAnnotations;

namespace CheburChat.Donain
{
    public class Like : BaseEntity
    {
        [Required]
        public int PostId { get; set; }

        [Required]
        public string Username { get; set; } = string.Empty;

        // Навигационное свойство
        public Post? Post { get; set; }
    }
}