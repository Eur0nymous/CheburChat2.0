namespace CheburChat.Application.DTOs
{
    public class CommentDto
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public string? Avatar { get; set; }
        public DateTime CreateTime { get; set; }
        public bool IsEdited { get; set; }
    }
}