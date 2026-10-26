using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MemeCoinExchange.Features.Users;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> user)
    {
        user.ToTable("users");
        user.HasKey(u => u.Id);
        user.Property(u => u.Id).HasColumnName("id");
        user.Property(u => u.Handle).HasColumnName("handle");
        user.Property(u => u.IsAdmin).HasColumnName("is_admin").HasDefaultValue(false);
        user.HasIndex(u => u.Handle).IsUnique().HasDatabaseName("users_handle_unique");
    }
}
