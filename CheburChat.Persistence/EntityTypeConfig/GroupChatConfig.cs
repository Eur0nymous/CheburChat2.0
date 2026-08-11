using CheburChat.Donain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CheburChat.Persistence.EntityTypeConfig
{
    public class GroupChatConfig : IEntityTypeConfiguration<GroupChat>
    {
        public void Configure(EntityTypeBuilder<GroupChat> builder)
        {
            builder.HasKey(g => g.Id);
            builder.HasIndex(g => g.Id).IsUnique();

            builder.Property(g => g.Name)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(g => g.CreatedBy)
                .IsRequired()
                .HasMaxLength(50);

            builder.HasIndex(g => g.CreatedBy);
        }
    }
}