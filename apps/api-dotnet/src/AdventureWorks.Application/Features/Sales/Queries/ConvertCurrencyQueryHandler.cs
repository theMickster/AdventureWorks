using AdventureWorks.Application.Features.Sales.Services;
using AdventureWorks.Models.Features.Sales;
using FluentValidation;
using MediatR;

namespace AdventureWorks.Application.Features.Sales.Queries;

/// <summary>
/// Handles <see cref="ConvertCurrencyQuery"/>.
/// </summary>
public sealed class ConvertCurrencyQueryHandler(
    ICurrencyConversionService conversionService,
    IValidator<ConvertCurrencyQuery> validator)
    : IRequestHandler<ConvertCurrencyQuery, CurrencyConversionModel>
{
    private readonly ICurrencyConversionService _conversionService = conversionService
        ?? throw new ArgumentNullException(nameof(conversionService));

    private readonly IValidator<ConvertCurrencyQuery> _validator = validator
        ?? throw new ArgumentNullException(nameof(validator));

    /// <summary>
    /// Converts the amount.
    /// </summary>
    /// <param name="request">the query</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <exception cref="ValidationException">Thrown when the amount or a currency is invalid</exception>
    /// <exception cref="KeyNotFoundException">Thrown when no rate is dated on or before the date</exception>
    public async Task<CurrencyConversionModel> Handle(
        ConvertCurrencyQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        var date = request.Date ?? DateOnly.FromDateTime(DateTime.UtcNow);

        // The validator requires the amount and both currencies.
        var conversion = await _conversionService.ConvertAsync(
            request.Amount!.Value, request.From!, request.To!, date, cancellationToken);

        return conversion
            ?? throw new KeyNotFoundException(
                $"No rate was found from {request.From} to {request.To} on or before {date:O}.");
    }
}
