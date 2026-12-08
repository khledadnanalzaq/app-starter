using AppStarter.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace AppStarter.Infrastructure.Identity
{
    public class ApplicationUser : IdentityUser<int>
    {
        public string FullName { get; set; } = string.Empty;

        public Gender? Gender { get; set; }

        public string? ProfilePhotoPath { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime DateCreated { get; set; } = DateTime.UtcNow;

        public bool IsDeleted { get; set; } = false;
        public DateTime? DateDeleted { get; set; }
    }
}
