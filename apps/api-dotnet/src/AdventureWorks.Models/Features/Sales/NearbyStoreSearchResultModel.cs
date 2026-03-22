using AdventureWorks.Models.Base;

namespace AdventureWorks.Models.Features.Sales;

/// <summary>
/// One page of stores near a searched point, nearest first.
/// </summary>
public sealed class NearbyStoreSearchResultModel : SearchResultBaseModel<NearbyStoreModel>
{
}
