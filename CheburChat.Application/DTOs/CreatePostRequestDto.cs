namespace CheburChat.Application.DTOs
{
    public class CreatePostRequestDto
    {
        public string Content { get; set; } = string.Empty;
        public string? ImageBase64 { get; set; }
        public string? VideoBase64 { get; set; }
    }
}