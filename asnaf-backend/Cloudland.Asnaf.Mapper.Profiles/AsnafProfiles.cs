using Cloudland.APM.Mapper.Profiles;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Models;

namespace Cloudland.Asnaf.Mapper.Profiles;

public sealed class AsnafProfiles : BaseProfiles
{
    public AsnafProfiles()
    {
        CreateMap<Union, UnionDTO>()
            .ForMember(dest => dest.CreateAt, opt => opt.MapFrom(src => src.CreateAt.ToString("O")))
            .ForMember(dest => dest.LastModifiedAt, opt => opt.MapFrom(src => src.LastModifiedAt.ToString("O")))
            .ForMember(dest => dest.CustomerId, opt => opt.MapFrom(src => src.CustomerId.ToString()))
            .ForMember(dest => dest.CategoryTitle, opt => opt.Ignore())
            .ForMember(dest => dest.CategoryCode, opt => opt.Ignore())
            .ForMember(dest => dest.ActiveMembersCount, opt => opt.Ignore())
            .ForMember(dest => dest.ActiveWarningsCount, opt => opt.Ignore())
            .ForMember(dest => dest.SealedCount, opt => opt.Ignore())
            .ForMember(dest => dest.UsersCount, opt => opt.Ignore());

        CreateMap<CreateUnionDTO, Union>();
        CreateMap<UpdateUnionDTO, Union>();

        CreateMap<UserUnion, UserUnionDTO>()
            .ForMember(dest => dest.UnionName, opt => opt.MapFrom(src => src.Union != null ? src.Union.OfficialName : string.Empty))
            .ForMember(dest => dest.FusionUserId, opt => opt.MapFrom(src => src.BaseProfile != null ? src.BaseProfile.FusionUserId : Guid.Empty))
            .ForMember(dest => dest.FirstName, opt => opt.MapFrom(src => src.BaseProfile != null ? src.BaseProfile.FirstName : string.Empty))
            .ForMember(dest => dest.LastName, opt => opt.MapFrom(src => src.BaseProfile != null ? src.BaseProfile.LastName : string.Empty))
            .ForMember(dest => dest.FullName, opt => opt.MapFrom(src => src.BaseProfile != null ? $"{src.BaseProfile.FirstName} {src.BaseProfile.LastName}".Trim() : string.Empty))
            .ForMember(dest => dest.NationalCode, opt => opt.MapFrom(src => src.BaseProfile != null ? src.BaseProfile.NationalCode : string.Empty))
            .ForMember(dest => dest.PhoneNumber, opt => opt.MapFrom(src => src.BaseProfile != null ? src.BaseProfile.PhoneNumber : string.Empty))
            .ForMember(dest => dest.RoleKey, opt => opt.MapFrom(_ => "union"))
            .ForMember(dest => dest.RoleTitle, opt => opt.MapFrom(src => src.title ?? string.Empty))
            .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => !src.Disabled && (src.BaseProfile == null || !src.BaseProfile.Disabled)))
            .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(src => src.CreateAt));

        CreateMap<UserInspector, UserUnionDTO>()
            .ForMember(dest => dest.UnionName, opt => opt.MapFrom(src => src.Union != null ? src.Union.OfficialName : string.Empty))
            .ForMember(dest => dest.FusionUserId, opt => opt.MapFrom(src => src.BaseProfile != null ? src.BaseProfile.FusionUserId : Guid.Empty))
            .ForMember(dest => dest.FirstName, opt => opt.MapFrom(src => src.BaseProfile != null ? src.BaseProfile.FirstName : string.Empty))
            .ForMember(dest => dest.LastName, opt => opt.MapFrom(src => src.BaseProfile != null ? src.BaseProfile.LastName : string.Empty))
            .ForMember(dest => dest.FullName, opt => opt.MapFrom(src => src.BaseProfile != null ? $"{src.BaseProfile.FirstName} {src.BaseProfile.LastName}".Trim() : string.Empty))
            .ForMember(dest => dest.NationalCode, opt => opt.MapFrom(src => src.BaseProfile != null ? src.BaseProfile.NationalCode : string.Empty))
            .ForMember(dest => dest.PhoneNumber, opt => opt.MapFrom(src => src.BaseProfile != null ? src.BaseProfile.PhoneNumber : string.Empty))
            .ForMember(dest => dest.RoleKey, opt => opt.MapFrom(_ => "inspector"))
            .ForMember(dest => dest.RoleTitle, opt => opt.MapFrom(src => src.title ?? string.Empty))
            .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => !src.Disabled && (src.BaseProfile == null || !src.BaseProfile.Disabled)))
            .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(src => src.CreateAt))
            .ForMember(dest => dest.IsAllUnions, opt => opt.MapFrom(src => src.desc == "ALL_UNIONS"));

        CreateMap<BaseProfile, UserProfileDTO>()
            .ForMember(dest => dest.FullName, opt => opt.MapFrom(src => $"{src.FirstName} {src.LastName}".Trim()))
            .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => !src.Disabled))
            .ForMember(dest => dest.Username, opt => opt.Ignore())
            .ForMember(dest => dest.Email, opt => opt.Ignore())
            .ForMember(dest => dest.RoleKey, opt => opt.Ignore())
            .ForMember(dest => dest.RoleTitle, opt => opt.Ignore())
            .ForMember(dest => dest.OrganizationName, opt => opt.Ignore())
            .ForMember(dest => dest.UnionId, opt => opt.Ignore());

        CreateMap<Shop, ShopDTO>()
            .ForMember(dest => dest.UnionName, opt => opt.MapFrom(src => src.Union != null ? src.Union.OfficialName : string.Empty))
            .ForMember(dest => dest.OperatorFullName, opt => opt.MapFrom(src => $"{src.OperatorFirstName} {src.OperatorLastName}".Trim()))
            .ForMember(dest => dest.InspectorBaseProfileId, opt => opt.MapFrom(src => src.Mission != null ? src.Mission.BaseProfileId : (Guid?)null))
            .ForMember(dest => dest.InspectorFullName, opt => opt.MapFrom(src => src.Mission != null && src.Mission.BaseProfile != null ? $"{src.Mission.BaseProfile.FirstName} {src.Mission.BaseProfile.LastName}".Trim() : null))
            .ForMember(dest => dest.NeighborhoodName, opt => opt.Ignore())
            .ForMember(dest => dest.MunicipalDistrictName, opt => opt.Ignore())
            .ForMember(dest => dest.InspectionReasonTitle, opt => opt.Ignore())
            .ForMember(dest => dest.RiskLevelTitlePersian, opt => opt.Ignore())
            .ForMember(dest => dest.RiskTriggeredRules, opt => opt.Ignore());

        CreateMap<CreateShopDTO, Shop>();
        CreateMap<UpdateShopDTO, Shop>();

        CreateMap<Trace, TraceDTO>()
            .ForMember(dest => dest.UserCreatedId, opt => opt.MapFrom(src => src.UserCreated))
            .ForMember(dest => dest.UserCreatedName, opt => opt.Ignore())
            .ForMember(dest => dest.Desc, opt => opt.MapFrom(src => src.desc));

        CreateMap<Mission, MissionDTO>()
            .ForMember(dest => dest.InspectorBaseProfileId, opt => opt.MapFrom(src => src.BaseProfileId))
            .ForMember(dest => dest.InspectorFullName, opt => opt.MapFrom(src => src.BaseProfile != null ? $"{src.BaseProfile.FirstName} {src.BaseProfile.LastName}".Trim() : null))
            .ForMember(dest => dest.InspectorPhoneNumber, opt => opt.MapFrom(src => src.BaseProfile != null ? src.BaseProfile.PhoneNumber : null))
            .ForMember(dest => dest.ShopId, opt => opt.MapFrom(src => src.Shops.FirstOrDefault() != null ? (Guid?)src.Shops.FirstOrDefault()!.Id : null))
            .ForMember(dest => dest.ShopName, opt => opt.MapFrom(src => src.Shops.FirstOrDefault() != null ? src.Shops.FirstOrDefault()!.BusinessUnitName : null))
            .ForMember(dest => dest.OperatorFullName, opt => opt.MapFrom(src => src.Shops.FirstOrDefault() != null ? $"{src.Shops.FirstOrDefault()!.OperatorFirstName} {src.Shops.FirstOrDefault()!.OperatorLastName}".Trim() : null))
            .ForMember(dest => dest.OperatorNationalCode, opt => opt.MapFrom(src => src.Shops.FirstOrDefault() != null ? src.Shops.FirstOrDefault()!.OperatorNationalCode : null))
            .ForMember(dest => dest.OperatorPhoneNumber, opt => opt.MapFrom(src => src.Shops.FirstOrDefault() != null ? src.Shops.FirstOrDefault()!.OperatorPhoneNumber : null))
            .ForMember(dest => dest.OperatorBirthDate, opt => opt.MapFrom(src => src.Shops.FirstOrDefault() != null ? src.Shops.FirstOrDefault()!.OperatorBirthDate : null))
            .ForMember(dest => dest.BusinessUnitAddress, opt => opt.MapFrom(src => src.Shops.FirstOrDefault() != null ? src.Shops.FirstOrDefault()!.BusinessUnitAddress : null))
            .ForMember(dest => dest.Latitude, opt => opt.MapFrom(src => src.Shops.FirstOrDefault() != null ? (double?)src.Shops.FirstOrDefault()!.Latitude : null))
            .ForMember(dest => dest.Longitude, opt => opt.MapFrom(src => src.Shops.FirstOrDefault() != null ? (double?)src.Shops.FirstOrDefault()!.Longitude : null))
            .ForMember(dest => dest.Shops, opt => opt.MapFrom(src => src.Shops))
            .ForMember(dest => dest.AllowedNeighborhoodIds, opt => opt.MapFrom(src => src.AllowedNeighborhoods.Select(an => an.NeighborhoodConstantId).ToList()))
            .ForMember(dest => dest.AllowedNeighborhoodNames, opt => opt.MapFrom(src => src.AllowedNeighborhoods.Select(an => an.title ?? string.Empty).ToList()))
            .ForMember(dest => dest.UnionName, opt => opt.MapFrom(src => src.Union != null ? src.Union.OfficialName : null))
            .ForMember(dest => dest.Title, opt => opt.MapFrom(src => src.title))
            .ForMember(dest => dest.Desc, opt => opt.MapFrom(src => src.desc))
            .ForMember(dest => dest.NeighborhoodName, opt => opt.Ignore())
            .ForMember(dest => dest.MunicipalDistrictName, opt => opt.Ignore())
            .ForMember(dest => dest.PriorityTitle, opt => opt.Ignore())
            .ForMember(dest => dest.LatestStatus, opt => opt.Ignore())
            .ForMember(dest => dest.TraceCount, opt => opt.Ignore())
            .ForMember(dest => dest.Traces, opt => opt.Ignore())
            .ForMember(dest => dest.RiskScore, opt => opt.Ignore())
            .ForMember(dest => dest.RiskLevel, opt => opt.Ignore())
            .ForMember(dest => dest.RiskActionRecommendation, opt => opt.Ignore())
            .ForMember(dest => dest.HasNonCooperation, opt => opt.Ignore())
            .ForMember(dest => dest.SimbaTrackingCode, opt => opt.Ignore())
            .ForMember(dest => dest.SmsSent, opt => opt.Ignore())
            .ForMember(dest => dest.SmsStatusMessage, opt => opt.Ignore());

        CreateMap<UserInspector, InspectorMonitoringDTO>()
            .ForMember(dest => dest.InspectorId, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.FusionUserId, opt => opt.MapFrom(src => src.BaseProfile != null ? src.BaseProfile.FusionUserId : Guid.Empty))
            .ForMember(dest => dest.FullName, opt => opt.MapFrom(src => src.BaseProfile != null ? $"{src.BaseProfile.FirstName} {src.BaseProfile.LastName}".Trim() : string.Empty))
            .ForMember(dest => dest.PhoneNumber, opt => opt.MapFrom(src => src.BaseProfile != null ? src.BaseProfile.PhoneNumber : string.Empty))
            .ForMember(dest => dest.NationalCode, opt => opt.MapFrom(src => src.BaseProfile != null ? src.BaseProfile.NationalCode : string.Empty))
            .ForMember(dest => dest.UnionName, opt => opt.MapFrom(src => src.Union != null ? src.Union.OfficialName : null))
            .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => !src.Disabled && (src.BaseProfile == null || !src.BaseProfile.Disabled)))
            .ForMember(dest => dest.ActiveMissionsCount, opt => opt.Ignore())
            .ForMember(dest => dest.AssignedNeighborhoodIds, opt => opt.Ignore())
            .ForMember(dest => dest.LastLatitude, opt => opt.MapFrom(src => src.LastLatitude))
            .ForMember(dest => dest.LastLongitude, opt => opt.MapFrom(src => src.LastLongitude))
            .ForMember(dest => dest.LastLocationAt, opt => opt.MapFrom(src => src.LastLocationAt));
    }
}
