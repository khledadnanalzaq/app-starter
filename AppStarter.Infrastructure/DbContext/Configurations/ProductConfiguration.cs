using AppStarter.Domain.Constants;
using AppStarter.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppStarter.Infrastructure.DbContext.Configurations
{
    public class ProductConfiguration : IEntityTypeConfiguration<Product>
    {
        public void Configure(EntityTypeBuilder<Product> builder)
        {
            builder.Property(x => x.Name)
                .HasMaxLength(ApplicationConstant.MaxStringName)
                .IsRequired();

            builder.Property(x => x.Description)
                .HasMaxLength(ApplicationConstant.MaxStringDescription);

            builder.Property(x => x.Price)
                .HasPrecision(18 ,2)
                .IsRequired();

            builder.Property(x => x.StockQuantity)
                .IsRequired();

            builder.Property(x => x.CategoryId)
                .IsRequired();

            builder.Property(x => x.IsActive)
                .HasDefaultValue(true);

            builder.HasQueryFilter(x => !x.IsDeleted);

            //one to many relationship
            builder.HasOne(x => x.Category)
                .WithMany(x => x.Products)
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
