using System.ComponentModel.DataAnnotations;

namespace CheburChat.Donain
{
    public enum MessageTypeEnum
    {
        Text,
        Voice
    }

    public class Message : BaseEntity
    {
        [Required]
        public string Sender { get; set; } = string.Empty;

        [Required]
        public string Receiver { get; set; } = string.Empty;

        [Required]
        public string Content { get; set; } = string.Empty;

        public MessageTypeEnum Type { get; set; } = MessageTypeEnum.Text;

        public int? Duration { get; set; } // Для голосовых сообщений

        public bool IsRead { get; set; }

        public bool IsDelivered { get; set; }

        public bool IsEdited { get; set; }

        public int? ReplyTo { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }
}