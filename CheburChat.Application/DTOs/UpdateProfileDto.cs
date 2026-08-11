namespace CheburChat.Application.DTOs
{
    public class UpdateProfileDto
    {
        public string? Bio { get; set; }
        public string? City { get; set; }
        public string? AvatarBase64 { get; set; } // Base64 (опционально)
    }
}