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

            builder.Property(user => user.UserName).HasMaxLength(25);

            // ✅ Правильная настройка Email
            builder.Property(user => user.Email)
                .HasMaxLength(100) // ограничиваем длину
                .IsRequired(false); // может быть null, но если заполнен - должен содержать @
        }
    }
}