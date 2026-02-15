namespace AdventureWorks.Application.PersistenceContracts.Repositories.Production;

/// <summary>
/// Repository contract for reading bills of materials.
/// </summary>
public interface IBillOfMaterialsRepository
{
    /// <summary>
    /// Retrieves every assembly-to-component row that is effective on a date.
    /// </summary>
    /// <remarks>
    /// A row is effective from its start date up to, but not including, its end date.
    /// Rows without an assembly mark top-level products and are not returned.
    /// </remarks>
    /// <param name="asOf">the date the rows must be effective on</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    Task<IReadOnlyList<BillOfMaterialsLine>> GetEffectiveLinesAsync(
        DateTime asOf,
        CancellationToken cancellationToken = default);
}
