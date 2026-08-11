namespace CheburChat.Application.DTOs
{
    public class FriendResponseDto
    {
        public string Username { get; set; } = string.Empty;
        public string? Avatar { get; set; }
        public string? Bio { get; set; }
        public bool IsOnline { get; set; }
        public string Status { get; set; } = "accepted"; // pending, accepted
    }
}