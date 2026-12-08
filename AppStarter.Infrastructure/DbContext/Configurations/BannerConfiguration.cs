using AppStarter.Domain.Constants;
using AppStarter.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppStarter.Infrastructure.DbContext.Configurations
{
    public class BannerConfiguration : IEntityTypeConfiguration<Banner>
    {
        public void Configure(EntityTypeBuilder<Banner> builder)
        {
            builder.Property(x => x.Title)
                .HasMaxLength(ApplicationConstant.MaxStringName)
                .IsRequired();

            builder.Property(x => x.Description)
                .HasMaxLength(ApplicationConstant.MaxStringDescription);

            builder.Property(x => x.BannerImage).HasMaxLength(500);
            builder.Property(x => x.OptionalLink).HasMaxLength(500);

            // Soft delete: a deleted banner disappears from every query automatically.
            builder.HasQueryFilter(x => !x.IsDeleted);
        }
    }
}
