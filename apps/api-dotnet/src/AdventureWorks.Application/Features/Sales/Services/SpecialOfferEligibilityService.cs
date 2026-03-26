using AdventureWorks.Application.PersistenceContracts.Repositories;
using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using AdventureWorks.Common.Attributes;
using AdventureWorks.Models.Features.Sales;
using AutoMapper;

namespace AdventureWorks.Application.Features.Sales.Services;

/// <inheritdoc />
[ServiceLifetimeScoped]
public sealed class SpecialOfferEligibilityService(
    IMapper mapper,
    ISpecialOfferRepository specialOfferRepository,
    IProductRepository productRepository)
        : ISpecialOfferEligibilityService
{
    private readonly IMapper _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));

    private readonly ISpecialOfferRepository _specialOfferRepository = specialOfferRepository
        ?? throw new ArgumentNullException(nameof(specialOfferRepository));

    private readonly IProductRepository _productRepository = productRepository
        ?? throw new ArgumentNullException(nameof(productRepository));

    /// <inheritdoc />
    public async Task<IReadOnlyList<EligibleOfferModel>?> ListEligibleOffersAsync(
        int productId,
        int quantity,
        DateOnly asOf,
        CancellationToken cancellationToken = default)
    {
        var offers = await _specialOfferRepository.ListEligibleAsync(productId, quantity, asOf, cancellationToken);

        // A matching offer proves the product exists, so the product is read only when there is none.
        if (offers.Count == 0
            && !await _productRepository.ExistsAsync(productId, cancellationToken))
        {
            return null;
        }

        return _mapper.Map<List<EligibleOfferModel>>(offers);
    }
}
