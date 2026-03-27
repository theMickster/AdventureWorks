using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using AdventureWorks.Application.PersistenceContracts.Repositories.Sales;
using AdventureWorks.Common.Attributes;
using AdventureWorks.Common.Constants;
using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Models.Features.Sales;
using FluentValidation;
using FluentValidation.Results;

namespace AdventureWorks.Application.Features.Sales.Services;

/// <inheritdoc />
[ServiceLifetimeScoped]
public sealed class OrderPricingService(
    ICustomerRepository customerRepository,
    IProductRepository productRepository,
    ISpecialOfferEligibilityService eligibilityService)
        : IOrderPricingService
{
    // These match the columns an order is written to: money, numeric(38,6) and money.
    private const int UnitPriceDecimalPlaces = 4;
    private const int LineTotalDecimalPlaces = 6;
    private const int SubTotalDecimalPlaces = 4;

    private readonly ICustomerRepository _customerRepository = customerRepository
        ?? throw new ArgumentNullException(nameof(customerRepository));

    private readonly IProductRepository _productRepository = productRepository
        ?? throw new ArgumentNullException(nameof(productRepository));

    private readonly ISpecialOfferEligibilityService _eligibilityService = eligibilityService
        ?? throw new ArgumentNullException(nameof(eligibilityService));

    /// <inheritdoc />
    public async Task<SalesOrderQuoteModel> PriceAsync(
        int customerId,
        IReadOnlyList<SalesOrderQuoteLineRequestModel> lines,
        DateOnly asOf,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var isStore = await IsStoreCustomerAsync(customerId, cancellationToken);
        var products = await ReadOrderableProductsAsync(lines, asOf, cancellationToken);

        var pricedLines = new List<SalesOrderQuoteLineModel>(lines.Count);
        var failures = new List<ValidationFailure>();

        for (var index = 0; index < lines.Count; index++)
        {
            var line = lines[index];
            var product = products[line.ProductId];

            // One query at a time, because a DbContext cannot run queries in parallel.
            var offers = await _eligibilityService.ListEligibleOffersAsync(
                line.ProductId, line.Quantity, asOf, cancellationToken);

            // The offers come highest discount first.
            var offer = offers?.FirstOrDefault(x => IsOpenTo(x.Category, isStore));

            if (offer is null)
            {
                failures.Add(LineFailure(
                    index,
                    "Rule-11",
                    $"Product {product.ProductId} ({product.Name}) has no special offer for this customer, so it cannot be ordered."));
                continue;
            }

            pricedLines.Add(PriceLine(line, product, offer, isStore));
        }

        ThrowIfAny(failures);

        return new SalesOrderQuoteModel
        {
            CustomerId = customerId,
            Lines = pricedLines,
            SubTotal = Round(pricedLines.Sum(x => x.LineTotal), SubTotalDecimalPlaces)
        };
    }

    private async Task<bool> IsStoreCustomerAsync(int customerId, CancellationToken cancellationToken)
    {
        var customer = await _customerRepository.GetByIdAsync(customerId, cancellationToken)
            ?? throw CustomerFailure("Rule-07", $"Customer {customerId} does not exist.");

        if (customer.StoreId is null)
        {
            return false;
        }

        return customer.PersonId is null
            ? throw CustomerFailure(
                "Rule-08",
                $"Customer {customerId} cannot order, because it is a store customer with no person.")
            : true;
    }

    private async Task<Dictionary<int, Product>> ReadOrderableProductsAsync(
        IReadOnlyList<SalesOrderQuoteLineRequestModel> lines,
        DateOnly asOf,
        CancellationToken cancellationToken)
    {
        var productIds = lines.Select(x => x.ProductId).Distinct().ToList();
        var products = (await _productRepository.ListByIdsAsync(productIds, cancellationToken))
            .ToDictionary(x => x.ProductId);

        var failures = new List<ValidationFailure>();

        for (var index = 0; index < lines.Count; index++)
        {
            var productId = lines[index].ProductId;

            if (!products.TryGetValue(productId, out var product))
            {
                failures.Add(LineFailure(index, "Rule-09", $"Product {productId} does not exist."));
            }
            else if (!CanBeOrdered(product, asOf))
            {
                failures.Add(LineFailure(
                    index, "Rule-10", $"Product {productId} ({product.Name}) cannot be ordered."));
            }
        }

        ThrowIfAny(failures);

        return products;
    }

    private static bool CanBeOrdered(Product product, DateOnly asOf) =>
        product.FinishedGoodsFlag
        && product.ListPrice > 0
        && product.DiscontinuedDate is null
        && DateOnly.FromDateTime(product.SellStartDate) <= asOf
        && (product.SellEndDate is not { } sellEndDate || DateOnly.FromDateTime(sellEndDate) >= asOf);

    private static bool IsOpenTo(string category, bool isStore) =>
        category == SpecialOfferConstants.NoDiscountCategory
        || category == (isStore ? SpecialOfferConstants.ResellerCategory : SpecialOfferConstants.CustomerCategory);

    private static SalesOrderQuoteLineModel PriceLine(
        SalesOrderQuoteLineRequestModel line,
        Product product,
        EligibleOfferModel offer,
        bool isStore)
    {
        var unitPrice = Round(
            isStore ? product.ListPrice * SalesConstants.DealerPriceRate : product.ListPrice,
            UnitPriceDecimalPlaces);

        return new SalesOrderQuoteLineModel
        {
            ProductId = line.ProductId,
            Quantity = line.Quantity,
            UnitPrice = unitPrice,
            UnitPriceDiscount = offer.DiscountPct,
            LineTotal = Round(unitPrice * (1 - offer.DiscountPct) * line.Quantity, LineTotalDecimalPlaces),
            SpecialOfferId = offer.SpecialOfferId,
            SpecialOfferDescription = offer.Description
        };
    }

    private static decimal Round(decimal amount, int decimalPlaces) =>
        Math.Round(amount, decimalPlaces, MidpointRounding.AwayFromZero);

    private static ValidationException CustomerFailure(string errorCode, string message) =>
        new([Failure(nameof(SalesOrderQuoteRequestModel.CustomerId), errorCode, message)]);

    private static ValidationFailure LineFailure(int index, string errorCode, string message) =>
        Failure(
            $"{nameof(SalesOrderQuoteRequestModel.Lines)}[{index}].{nameof(SalesOrderQuoteLineRequestModel.ProductId)}",
            errorCode,
            message);

    private static ValidationFailure Failure(string propertyName, string errorCode, string message) =>
        new(propertyName, message) { ErrorCode = errorCode };

    private static void ThrowIfAny(List<ValidationFailure> failures)
    {
        if (failures.Count > 0)
        {
            throw new ValidationException(failures);
        }
    }
}
