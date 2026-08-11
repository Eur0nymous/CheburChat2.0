using CheburChat.Donain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CheburChat.Persistence.EntityTypeConfig
{
    public class MessageConfig : IEntityTypeConfiguration<Message>
    {
        public void Configure(EntityTypeBuilder<Message> builder)
        {
            builder.HasKey(m => m.Id);
            builder.HasIndex(m => m.Id).IsUnique();

            builder.Property(m => m.Sender)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(m => m.Receiver)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(m => m.Content)
                .IsRequired()
                .HasMaxLength(10000);

            builder.HasIndex(m => m.Sender);
            builder.HasIndex(m => m.Receiver);
            builder.HasIndex(m => m.CreateTime);
            builder.HasIndex(m => m.IsRead);
        }
    }
}