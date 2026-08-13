namespace CheburChat.Donain
{
    public class User : BaseEntity
    {
        public string UserName { get; set; } = "TestUser";
        public string? Email { get; set; }
        public string? Bio { get; set; }
        public string? Avatar { get; set; }
        public string? City { get; set; }
        public string PasswordHash { get; set; } = string.Empty;
        public DateTime? LastSeen { get; set; }
        public string? PeerId { get; set; }  // ← ДОБАВЬТЕ ЭТУ СТРОКУ
    }
}