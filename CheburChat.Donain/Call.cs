using System.ComponentModel.DataAnnotations;

namespace CheburChat.Donain
{
    public enum CallType
    {
        Audio,
        Video
    }

    public enum CallStatus
    {
        Idle,
        Ringing,
        Connected,
        Ended,
        Declined,
        Missed
    }

    public class Call : BaseEntity
    {
        [Required]
        public string Caller { get; set; } = string.Empty;
        [Required]
        public string Callee { get; set; } = string.Empty;
        public CallType Type { get; set; } = CallType.Audio;
        public CallStatus Status { get; set; } = CallStatus.Idle;
        public int? Duration { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? EndedAt { get; set; }
        public string? RoomId { get; set; }
    }
}