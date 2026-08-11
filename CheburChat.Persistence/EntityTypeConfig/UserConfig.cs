using CheburChat.Donain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CheburChat.Persistence.EntityTypeConfig
{
    public class UserConfig : BaseEntityConfig<User>
    {
        public override void Configure(EntityTypeBuilder<User> builder)
        {
            base.Configure(builder);

            builder.Property(u => u.Id)
                .ValueGeneratedOnAdd();

            builder.Property(user => user.UserName)
                .HasMaxLength(25)
                .IsRequired();

            builder.Property(user => user.Email)
                .HasMaxLength(100);

            builder.Property(user => user.Bio)
                .HasMaxLength(500);

            // ДОБАВЬТЕ ЭТО:
            builder.Property(user => user.Avatar)
                .HasMaxLength(200);

            builder.Property(user => user.City)
                .HasMaxLength(100);
        }
    }
}