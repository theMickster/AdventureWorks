using AdventureWorks.Models.Base;

namespace AdventureWorks.Models.Features.HumanResources;

/// <summary>
/// Search result model containing paginated employee data.
/// </summary>
public sealed class EmployeeSearchResultModel : SearchResultBaseModel<EmployeeModel>, IHrRestrictedModel
{
    /// <inheritdoc/>
    public void RedactHrFields() => Results?.ForEach(x => x.RedactHrFields());
}
