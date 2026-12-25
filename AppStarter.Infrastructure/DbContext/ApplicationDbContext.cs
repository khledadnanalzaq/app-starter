using AppStarter.Domain.Models;
using AppStarter.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AppStarter.Infrastructure.DbContext
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, int>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        public DbSet<Permission> Permissions { get; set; }
        public DbSet<RolePermission> RolePermissions { get; set; }
        public DbSet<Banner> Banners { get; set; }
<<<<<<< Updated upstream
=======
        public DbSet<Category> Categories { get; set; }
        public DbSet<Product> Products { get; set; }
>>>>>>> Stashed changes
        public DbSet<SiteSetting> SiteSettings { get; set; }
        public DbSet<RefreshToken> RefreshTokens { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Every table has its own configuration class in DbContext/Configurations
            // (keys, lengths, indexes, relationships, query filters). This line picks them all up.
            builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

            // Never delete child rows silently: deleting a row that others point to fails instead.
            foreach (var relationship in builder.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
            {
                relationship.DeleteBehavior = DeleteBehavior.Restrict;
            }
        }
    }
}
