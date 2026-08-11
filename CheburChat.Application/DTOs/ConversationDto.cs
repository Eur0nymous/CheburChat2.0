namespace CheburChat.Application.DTOs
{
    public class ConversationDto
    {
        public string Friend { get; set; } = string.Empty;
        public string LastMessage { get; set; } = string.Empty;
        public DateTime? LastMessageTime { get; set; }
        public int UnreadCount { get; set; }
    }
}