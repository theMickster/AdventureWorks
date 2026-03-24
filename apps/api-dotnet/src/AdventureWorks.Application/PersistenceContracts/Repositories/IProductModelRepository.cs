using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Models.Features.Production;

namespace AdventureWorks.Application.PersistenceContracts.Repositories;

public interface IProductModelRepository
{
    Task<ProductModel?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProductModel>> ListAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Determines whether a product model with the identifier exists.
    /// </summary>
    /// <param name="id">The product model primary key.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists a product model's descriptions, ordered by culture.
    /// </summary>
    /// <param name="id">The product model primary key.</param>
    /// <param name="culture">A trimmed, lower-case culture, or null or blank for every culture.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>The descriptions with trimmed cultures; empty when none match or the model does not exist.</returns>
    Task<IReadOnlyList<ProductModelDescriptionModel>> GetDescriptionsAsync(int id, string? culture, CancellationToken cancellationToken = default);
}
