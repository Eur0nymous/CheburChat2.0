namespace CheburChat.Application.DTOs.Post
{
    public class UpdatePostDto
    {
        public int Id { get; set; }
        public string Content { get; set; } = string.Empty;
        public string? Image { get; set; }
        public string? Video { get; set; }
    }
}