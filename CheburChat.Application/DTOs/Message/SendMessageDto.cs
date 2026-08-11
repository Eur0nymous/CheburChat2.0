namespace CheburChat.Application.DTOs
{
    public class SendMessageDto
    {
        public string Receiver { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public int? ReplyTo { get; set; }
    }
}