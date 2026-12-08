using AppStarter.Application.Dtos.Common;

namespace AppStarter.Application.Dtos.Banners
{
    public class BannerDto : SearchDto
    {
        public int Id { get; set; }

        public string Title { get; set; }

        public string? Description { get; set; }

        public string BannerImage { get; set; }

        public string? OptionalLink { get; set; }

        public bool? IsActive { get; set; }
    }
}
