using AppStarter.Domain.Constants;
using AppStarter.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppStarter.Infrastructure.DbContext.Configurations
{
    public class CategoryConfiguration : IEntityTypeConfiguration<Category>
    {
        public void Configure(EntityTypeBuilder<Category> builder)
        {
            builder.Property(x => x.Name)
                .HasMaxLength(ApplicationConstant.MaxStringName)
                .IsRequired();

            builder.Property(x => x.Description)
                .HasMaxLength(ApplicationConstant.MaxStringDescription);
            builder.Property(x => x.DisplayOrder)
                .HasMaxLength(ApplicationConstant.MaxStringDisplayOrder)
                .IsRequired();

            builder.HasQueryFilter(x => !x.IsDeleted);
        }
    }
}
