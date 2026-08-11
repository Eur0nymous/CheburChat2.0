using CheburChat.Donain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CheburChat.Persistence.EntityTypeConfig
{
    public class LikeConfig : IEntityTypeConfiguration<Like>
    {
        public void Configure(EntityTypeBuilder<Like> builder)
        {
            builder.HasKey(l => l.Id);
            builder.HasIndex(l => l.Id).IsUnique();

            builder.Property(l => l.Username)
                .IsRequired()
                .HasMaxLength(50);

            builder.HasIndex(l => l.PostId);
            builder.HasIndex(l => l.Username);

            builder.HasOne(l => l.Post)
                .WithMany()
                .HasForeignKey(l => l.PostId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(l => new { l.PostId, l.Username }).IsUnique();
        }
    }
}