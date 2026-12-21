using AutoMapper;
using AppStarter.Application.Dtos.Banners;
using AppStarter.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;
using AppStarter.Application.Dtos.Category;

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
            CreateMap<Category, CategoryDto>().ReverseMap()
               .ForAllMembers(opt => opt.Condition((src, dest, sourceMember) => sourceMember != null));
            CreateMap<CreateEditCategoryDto, Category>().ReverseMap()
                .ForAllMembers(opt => opt.Condition((src, dest, sourceMember) => sourceMember != null));

        }
    }
}
