namespace CheburChat.Donain
{
    public class BaseEntity
    {
        public Guid Id { get; set; }
        public DateTime CreateTime { get; set; }
        public DateTime? EditTime { get; set; }
    }
}
