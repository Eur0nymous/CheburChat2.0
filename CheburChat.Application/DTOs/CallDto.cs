using CheburChat.Donain;

namespace CheburChat.Application.DTOs
{
    public class CallDto
    {
        public string Callee { get; set; } = string.Empty;
        public CallType Type { get; set; } = CallType.Audio;
    }

    public class CallResponseDto
    {
        public int Id { get; set; }
        public string Caller { get; set; } = string.Empty;
        public string Callee { get; set; } = string.Empty;
        public CallType Type { get; set; }
        public CallStatus Status { get; set; }
        public string? RoomId { get; set; }
        public DateTime CreateTime { get; set; }
        public DateTime? StartedAt { get; set; }
    }

    public class CallSignalDto
    {
        public string To { get; set; } = string.Empty;
        public string Signal { get; set; } = string.Empty;
        public int? CallId { get; set; }
    }
}