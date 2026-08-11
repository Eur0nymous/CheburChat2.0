namespace CheburChat.Application.DTOs
{
    public class ReactionDto
    {
        public int PostId { get; set; }
        public string Emoji { get; set; } = "❤️";
    }
}