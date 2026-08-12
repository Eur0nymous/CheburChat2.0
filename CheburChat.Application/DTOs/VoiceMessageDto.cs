namespace CheburChat.Application.DTOs
{
    public class VoiceMessageDto
    {
        public string Receiver { get; set; } = string.Empty;
        public int Duration { get; set; } // Длительность в секундах
    }
}