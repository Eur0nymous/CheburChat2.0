using CheburChat.Donain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CheburChat.Persistence.EntityTypeConfig
{
    public class FriendConfig : IEntityTypeConfiguration<Friend>
    {
        public void Configure(EntityTypeBuilder<Friend> builder)
        {
            builder.HasKey(f => f.Id);
            builder.HasIndex(f => f.Id).IsUnique();

            builder.Property(f => f.User1)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(f => f.User2)
                .IsRequired()
                .HasMaxLength(50);

            builder.HasIndex(f => new { f.User1, f.User2 }).IsUnique();
            builder.HasIndex(f => f.Status);
        }
    }
}