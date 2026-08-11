using CheburChat.Donain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CheburChat.Persistence.EntityTypeConfig
{
    public class NotificationConfig : IEntityTypeConfiguration<Notification>
    {
        public void Configure(EntityTypeBuilder<Notification> builder)
        {
            builder.HasKey(n => n.Id);
            builder.HasIndex(n => n.Id).IsUnique();

            builder.Property(n => n.Username)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(n => n.FromUser)
                .HasMaxLength(50);

            builder.HasIndex(n => n.Username);
            builder.HasIndex(n => n.IsRead);
            builder.HasIndex(n => n.CreateTime);
        }
    }
}