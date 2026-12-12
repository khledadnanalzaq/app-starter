using System;
using System.Collections.Generic;
using System.Text;

namespace AppStarter.Domain.Models
{
    public class Category:BaseModel
    {
        public string Name { get; set; }
        public string? Description { get; set; }
        public int DisplayOrder { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
