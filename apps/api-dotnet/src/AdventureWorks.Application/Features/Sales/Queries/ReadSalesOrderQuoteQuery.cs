using AdventureWorks.Models.Features.Sales;
using MediatR;

namespace AdventureWorks.Application.Features.Sales.Queries;

/// <summary>
/// Query that prices a customer's order lines without saving an order.
/// </summary>
public sealed class ReadSalesOrderQuoteQuery : IRequest<SalesOrderQuoteModel>
{
    public required SalesOrderQuoteRequestModel Model { get; init; }
}
