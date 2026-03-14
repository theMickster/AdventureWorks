namespace AdventureWorks.Models.Features.HumanResources;

/// <summary>
/// A response model carrying data that only callers with the HR or Admin role may read.
/// The API redacts every response that implements this interface.
/// </summary>
public interface IHrRestrictedModel
{
    /// <summary>
    /// Removes the restricted values from the model.
    /// </summary>
    void RedactHrFields();
}
