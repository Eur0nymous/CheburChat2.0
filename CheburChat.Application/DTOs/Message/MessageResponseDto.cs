namespace CheburChat.Application.DTOs
{
    public class MessageResponseDto
    {
        public int Id { get; set; }
        public string Sender { get; set; } = string.Empty;
        public string Receiver { get; set; } = string.Empty;  // ← ДОБАВИТЬ!
        public string Content { get; set; } = string.Empty;
        public string? Avatar { get; set; }
        public DateTime CreateTime { get; set; }
        public bool IsRead { get; set; }
        public bool IsDelivered { get; set; }
        public bool IsEdited { get; set; }
        public string Type { get; set; } = "text";
        public int? Duration { get; set; }
    }
}