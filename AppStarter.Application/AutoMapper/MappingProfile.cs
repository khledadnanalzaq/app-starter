using AppStarter.Application.Dtos.Banners;
using AppStarter.Application.Dtos.Category;
using AppStarter.Application.Dtos.Product;
using AppStarter.Domain.Models;
using AutoMapper;
using System;
using System.Collections.Generic;
using System.Text;

namespace AppStarter.Application.AutoMapper
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            // Banners Dtos
            CreateMap<Banner, BannerDto>().ReverseMap()
                .ForAllMembers(opt => opt.Condition((src, dest, sourceMember) => sourceMember != null));
            CreateMap<CreateEditBannerDto, Banner>().ReverseMap()
                .ForAllMembers(opt => opt.Condition((src, dest, sourceMember) => sourceMember != null));

            // Add maps for the other five documented screens here as they're built out.
<<<<<<< Updated upstream
=======
            CreateMap<Category, CategoryDto>().ReverseMap()
               .ForAllMembers(opt => opt.Condition((src, dest, sourceMember) => sourceMember != null));
            CreateMap<CreateEditCategoryDto, Category>().ReverseMap()
                .ForAllMembers(opt => opt.Condition((src, dest, sourceMember) => sourceMember != null));

            //Product auto mapper
            CreateMap<Product, ProductDto>().ReverseMap()
              .ForAllMembers(opt => opt.Condition((src, dest, sourceMember) => sourceMember != null));
            CreateMap<CreateEditProductDto, Product>().ReverseMap()
                .ForAllMembers(opt => opt.Condition((src, dest, sourceMember) => sourceMember != null));

>>>>>>> Stashed changes
        }
    }
}
