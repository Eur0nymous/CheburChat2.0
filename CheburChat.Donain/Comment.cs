using System.ComponentModel.DataAnnotations;

namespace CheburChat.Donain
{
    public class Comment : BaseEntity
    {
        [Required]
        public int PostId { get; set; }

        [Required]
        public string Username { get; set; } = string.Empty;

        [Required]
        [MaxLength(2000)]
        public string Content { get; set; } = string.Empty;

        public bool IsEdited { get; set; }

        public DateTime? UpdatedAt { get; set; }

        // Навигационное свойство
        public Post? Post { get; set; }
    }
}