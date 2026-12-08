using AutoMapper;
using RequestsManagement.Core.Common.DTO;
using RequestsManagement.Core.Common.DbEntities;
using RequestsManagement.Core.Common.Domain;

namespace RequestsManagement.Core.Services.Mapping;

/// <summary>
/// AutoMapper profile for mapping between entities and DTOs.
/// </summary>
public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<Request, RequestDto>()
            .ForMember(dest => dest.RowVersion,
                       opt => opt.MapFrom(src => Convert.ToBase64String(src.RowVersion)))
            .ForMember(dest => dest.AllowedNextStatuses,
                       opt => opt.MapFrom(src => StatusTransitions.GetAllowedNext(src.Status).Select(s => (int)s).ToList()));

        CreateMap<RequestStatusHistory, StatusHistoryDto>();
    }
}
