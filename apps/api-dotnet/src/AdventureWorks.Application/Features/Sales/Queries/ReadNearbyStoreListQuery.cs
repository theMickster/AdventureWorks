using AdventureWorks.Common.Filtering;
using AdventureWorks.Models.Features.Sales;
using MediatR;

namespace AdventureWorks.Application.Features.Sales.Queries;

/// <summary>
/// Query for one page of the stores within a radius of a point.
/// </summary>
public sealed class ReadNearbyStoreListQuery : IRequest<NearbyStoreSearchResultModel>
{
    /// <summary>
    /// The search point, radius and page.
    /// </summary>
    public required NearbyStoreParameter Parameters { get; init; }
}
