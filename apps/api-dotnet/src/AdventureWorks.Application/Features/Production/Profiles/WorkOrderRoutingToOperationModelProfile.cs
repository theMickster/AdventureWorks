using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Models.Features.Production;
using AutoMapper;

namespace AdventureWorks.Application.Features.Production.Profiles;

/// <summary>
/// AutoMapper profile for mapping WorkOrderRouting entity to WorkOrderOperationModel DTO.
/// </summary>
public sealed class WorkOrderRoutingToOperationModelProfile : Profile
{
    public WorkOrderRoutingToOperationModelProfile()
    {
        CreateMap<WorkOrderRouting, WorkOrderOperationModel>()
            .ForMember(d => d.LocationName, o => o.MapFrom(s => s.Location != null ? s.Location.Name : string.Empty));
    }
}
