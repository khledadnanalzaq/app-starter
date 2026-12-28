
namespace AppStarter.Domain.Models
{
    public class Category:BaseModel
    {
        public string Name { get; set; }
        public string? Description { get; set; }
        public int DisplayOrder { get; set; }
        public bool IsActive { get; set; } = true;
        public List<Product> Products { get; set; } = new List<Product>();

    }
}
