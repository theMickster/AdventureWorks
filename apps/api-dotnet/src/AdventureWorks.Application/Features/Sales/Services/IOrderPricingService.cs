using AdventureWorks.Models.Features.Sales;

namespace AdventureWorks.Application.Features.Sales.Services;

/// <summary>
/// Prices order lines for a customer. The order quote uses it. Order placement (story 1085) is meant
/// to use it too, so that the price a customer is quoted is the price on the order.
/// </summary>
public interface IOrderPricingService
{
    /// <summary>
    /// Prices each line for a customer. Saves nothing.
    /// </summary>
    /// <remarks>
    /// A store customer pays the dealer price and an individual pays the list price. Each line gets the
    /// highest discount that is open to the customer on <paramref name="asOf"/> for its own quantity.
    /// The caller checks first that there is at least one line and that each product ID and quantity
    /// is positive.
    /// </remarks>
    /// <param name="customerId">the customer who would place the order</param>
    /// <param name="lines">the products and quantities to price</param>
    /// <param name="asOf">the date the products must be sold on and the offers valid on</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <returns>the priced lines, in the order given</returns>
    /// <exception cref="FluentValidation.ValidationException">
    /// Thrown when the customer cannot order, or a product cannot be ordered
    /// </exception>
    Task<SalesOrderQuoteModel> PriceAsync(
        int customerId,
        IReadOnlyList<SalesOrderQuoteLineRequestModel> lines,
        DateOnly asOf,
        CancellationToken cancellationToken = default);
}
