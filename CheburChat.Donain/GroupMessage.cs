using System.ComponentModel.DataAnnotations;

namespace CheburChat.Donain
{
    public class GroupMessage : BaseEntity
    {
        [Required]
        public int GroupId { get; set; }

        [Required]
        public string Sender { get; set; } = string.Empty;

        [Required]
        public string Content { get; set; } = string.Empty;

        public MessageTypeEnum Type { get; set; } = MessageTypeEnum.Text;  // ← использует enum из Message.cs

        public int? Duration { get; set; }

        public bool IsEdited { get; set; }

        public int? ReplyTo { get; set; }

        public DateTime? UpdatedAt { get; set; }

        public GroupChat? Group { get; set; }
    }
}