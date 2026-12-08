namespace AppStarter.Domain.Models
{
    public class Banner : BaseModel
    {
        public string Title { get; set; }

        public string? Description { get; set; }

        public string? BannerImage { get; set; }

        public string? OptionalLink { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
