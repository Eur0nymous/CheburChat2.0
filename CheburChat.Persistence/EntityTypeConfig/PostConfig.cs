using CheburChat.Donain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CheburChat.Persistence.EntityTypeConfig
{
    public class PostConfig : IEntityTypeConfiguration<Post>
    {
        public void Configure(EntityTypeBuilder<Post> builder)
        {
            builder.HasKey(p => p.Id);
            builder.HasIndex(p => p.Id).IsUnique();

            builder.Property(p => p.Username)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(p => p.Content)
                .HasMaxLength(10000);

            builder.HasIndex(p => p.Username);
            builder.HasIndex(p => p.CreateTime);
        }
    }
}