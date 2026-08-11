using CheburChat.Donain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CheburChat.Persistence.EntityTypeConfig
{
    public class ReactionConfig : IEntityTypeConfiguration<Reaction>
    {
        public void Configure(EntityTypeBuilder<Reaction> builder)
        {
            builder.HasKey(r => r.Id);
            builder.HasIndex(r => r.Id).IsUnique();

            builder.Property(r => r.Username)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(r => r.Emoji)
                .IsRequired()
                .HasMaxLength(10);

            builder.HasIndex(r => r.PostId);
            builder.HasIndex(r => r.Username);

            builder.HasOne(r => r.Post)
                .WithMany()
                .HasForeignKey(r => r.PostId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(r => new { r.PostId, r.Username }).IsUnique();
        }
    }
}