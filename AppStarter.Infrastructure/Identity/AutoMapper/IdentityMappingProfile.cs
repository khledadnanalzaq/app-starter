using AutoMapper;
using AppStarter.Application.Dtos.ApplicationRoles;
using AppStarter.Application.Dtos.ApplicationUsers;

namespace AppStarter.Infrastructure.Identity.AutoMapper
{
    public class IdentityMappingProfile : Profile
    {
        public IdentityMappingProfile()
        {
            // User Dtos
            CreateMap<ApplicationUser, ApplicationUserDto>().ReverseMap()
                .ForAllMembers(opt => opt.Condition((src, dest, sourceMember) => sourceMember != null));
            CreateMap<CreateEditApplicationUserDto, ApplicationUser>().ReverseMap()
                .ForAllMembers(opt => opt.Condition((src, dest, sourceMember) => sourceMember != null));
            CreateMap<ApplicationUser, MyProfileDto>()
           .ForMember(dest => dest.Gender, opt => opt.MapFrom(src => src.Gender))
           .ReverseMap();

            // Roles Dtos
            CreateMap<ApplicationRole, ApplicationRoleDto>().ReverseMap()
               .ForAllMembers(opt => opt.Condition((src, dest, sourceMember) => sourceMember != null));
            CreateMap<CreateEditApplicationRoleDto, ApplicationRole>().ReverseMap()
                .ForAllMembers(opt => opt.Condition((src, dest, sourceMember) => sourceMember != null));
        }

    }
}
