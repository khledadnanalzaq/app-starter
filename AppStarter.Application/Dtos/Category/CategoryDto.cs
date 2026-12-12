using AppStarter.Application.Dtos.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace AppStarter.Application.Dtos.Category
{
    public class CategoryDto: SearchDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string? Description { get; set; }
        public bool? IsActive { get; set; }
        public int DisplayOrder { get; set; }
    }
}
