using Application.Request.Role;
using Application.Request.UserAccount;
using Application.Response.Role;
using Application.Response.UserAccount;
using AutoMapper;
using Domain.Entity;

namespace Application.MyMapper
{
    public class MapperConfigurationsProfile : Profile
    {
        public MapperConfigurationsProfile()
        {
            CreateMap<Role, RoleResponse>();
            CreateMap<CreateRoleRequest, Role>()
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name.Trim()));
            CreateMap<UpdateRoleRequest, Role>()
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name.Trim()));

            CreateMap<UserAccount, UserAccountResponse>()
                .ForMember(dest => dest.RoleName, opt => opt.MapFrom(src => src.Role != null ? src.Role.Name : null));
            CreateMap<CreateUserAccountRequest, UserAccount>()
                .ForMember(dest => dest.PasswordHash, opt => opt.Ignore())
                .ForMember(dest => dest.PasswordSalt, opt => opt.Ignore());
            CreateMap<UpdateUserAccountRequest, UserAccount>();
        }
    }
}
