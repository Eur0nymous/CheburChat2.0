namespace CheburChat.Application.DTOs.Group
{
    public class CreateGroupDto
    {
        public string Name { get; set; } = string.Empty;
        public List<string> Members { get; set; } = new();
        public string? AvatarBase64 { get; set; }
    }

    public class GroupResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Avatar { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreateTime { get; set; }
        public int MemberCount { get; set; }
        public string? LastMessage { get; set; }
        public DateTime? LastMessageTime { get; set; }
    }

    public class GroupMemberDto
    {
        public string Username { get; set; } = string.Empty;
        public string? Avatar { get; set; }
        public DateTime JoinedAt { get; set; }
    }

    public class GroupMessageDto
    {
        public int Id { get; set; }
        public string Sender { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public string? Avatar { get; set; }
        public DateTime CreateTime { get; set; }
        public bool IsEdited { get; set; }
        public string Type { get; set; } = "text";
    }

    public class SendGroupMessageDto
    {
        public int GroupId { get; set; }
        public string Content { get; set; } = string.Empty;
        public int? ReplyTo { get; set; }
    }
}