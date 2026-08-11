namespace CheburChat.Application.DTOs.Post
{
    public class PostResponseDto
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public string? Image { get; set; }
        public string? Video { get; set; }
        public DateTime CreateTime { get; set; }
        public DateTime? EditTime { get; set; }
        public int LikeCount { get; set; }
        public int CommentCount { get; set; }
        public bool UserLiked { get; set; }
        public Dictionary<string, int> Reactions { get; set; } = new();
        public string? UserReaction { get; set; }
        public List<CommentDto> Comments { get; set; } = new();
    }
}