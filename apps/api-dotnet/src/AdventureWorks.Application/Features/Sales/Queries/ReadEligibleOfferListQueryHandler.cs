using AdventureWorks.Application.Features.Sales.Services;
using AdventureWorks.Models.Features.Sales;
using FluentValidation;
using MediatR;

namespace AdventureWorks.Application.Features.Sales.Queries;

/// <summary>
/// Handles <see cref="ReadEligibleOfferListQuery"/>.
/// </summary>
public sealed class ReadEligibleOfferListQueryHandler(
    ISpecialOfferEligibilityService eligibilityService,
    IValidator<ReadEligibleOfferListQuery> validator)
    : IRequestHandler<ReadEligibleOfferListQuery, IReadOnlyList<EligibleOfferModel>>
{
    private readonly ISpecialOfferEligibilityService _eligibilityService = eligibilityService
        ?? throw new ArgumentNullException(nameof(eligibilityService));

    private readonly IValidator<ReadEligibleOfferListQuery> _validator = validator
        ?? throw new ArgumentNullException(nameof(validator));

    /// <summary>
    /// Lists the offers that apply to the product.
    /// </summary>
    /// <param name="request">the query containing the product, date and quantity</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <exception cref="ValidationException">Thrown when the product ID or quantity is not positive</exception>
    /// <exception cref="KeyNotFoundException">Thrown when the product does not exist</exception>
    public async Task<IReadOnlyList<EligibleOfferModel>> Handle(
        ReadEligibleOfferListQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        var offers = await _eligibilityService.ListEligibleOffersAsync(
            request.ProductId,
            request.Quantity,
            request.AsOf ?? DateOnly.FromDateTime(DateTime.UtcNow),
            cancellationToken);

        return offers
            ?? throw new KeyNotFoundException($"Product with ID {request.ProductId} not found.");
    }
}
