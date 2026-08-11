using CheburChat.Donain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CheburChat.Persistence.EntityTypeConfig
{
    public class GroupMessageConfig : IEntityTypeConfiguration<GroupMessage>
    {
        public void Configure(EntityTypeBuilder<GroupMessage> builder)
        {
            builder.HasKey(gm => gm.Id);
            builder.HasIndex(gm => gm.Id).IsUnique();

            builder.Property(gm => gm.Sender)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(gm => gm.Content)
                .IsRequired()
                .HasMaxLength(10000);

            builder.HasIndex(gm => gm.GroupId);
            builder.HasIndex(gm => gm.Sender);
            builder.HasIndex(gm => gm.CreateTime);

            builder.HasOne(gm => gm.Group)
                .WithMany()
                .HasForeignKey(gm => gm.GroupId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}