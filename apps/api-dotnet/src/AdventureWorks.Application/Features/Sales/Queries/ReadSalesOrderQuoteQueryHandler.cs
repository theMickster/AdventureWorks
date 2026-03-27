using AdventureWorks.Application.Features.Sales.Services;
using AdventureWorks.Models.Features.Sales;
using FluentValidation;
using MediatR;

namespace AdventureWorks.Application.Features.Sales.Queries;

/// <summary>
/// Handles <see cref="ReadSalesOrderQuoteQuery"/>.
/// </summary>
public sealed class ReadSalesOrderQuoteQueryHandler(
    IOrderPricingService pricingService,
    IValidator<SalesOrderQuoteRequestModel> validator)
    : IRequestHandler<ReadSalesOrderQuoteQuery, SalesOrderQuoteModel>
{
    private readonly IOrderPricingService _pricingService = pricingService
        ?? throw new ArgumentNullException(nameof(pricingService));

    private readonly IValidator<SalesOrderQuoteRequestModel> _validator = validator
        ?? throw new ArgumentNullException(nameof(validator));

    /// <summary>
    /// Prices the lines as of today in UTC.
    /// </summary>
    /// <param name="request">the query containing the customer and lines</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <exception cref="ValidationException">
    /// Thrown when the request is not valid, the customer cannot order, or a product cannot be ordered
    /// </exception>
    public async Task<SalesOrderQuoteModel> Handle(
        ReadSalesOrderQuoteQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Model);
        await _validator.ValidateAndThrowAsync(request.Model, cancellationToken);

        return await _pricingService.PriceAsync(
            request.Model.CustomerId,
            request.Model.Lines,
            DateOnly.FromDateTime(DateTime.UtcNow),
            cancellationToken);
    }
}
