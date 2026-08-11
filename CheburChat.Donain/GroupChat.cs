using System.ComponentModel.DataAnnotations;

namespace CheburChat.Donain
{
    public class GroupChat : BaseEntity
    {
        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        public string? Avatar { get; set; }

        [Required]
        public string CreatedBy { get; set; } = string.Empty;
    }
}