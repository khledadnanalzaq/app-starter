using AppStarter.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppStarter.Infrastructure.DbContext.Configurations
{
    public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
    {
        public void Configure(EntityTypeBuilder<RefreshToken> builder)
        {
            builder.Property(x => x.TokenHash).HasMaxLength(64).IsRequired(); // base64 of SHA-256 = 44 characters
            builder.Property(x => x.ReplacedByTokenHash).HasMaxLength(64);
            builder.Property(x => x.CreatedByIp).HasMaxLength(64);
            builder.Property(x => x.DeviceInfo).HasMaxLength(256);

            // We look a token up by its hash on every refresh.
            builder.HasIndex(x => x.TokenHash).IsUnique();
            builder.HasIndex(x => x.UserId);

            // IsActive is calculated, not a column.
            builder.Ignore(x => x.IsActive);
        }
    }
}
