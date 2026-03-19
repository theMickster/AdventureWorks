using AdventureWorks.Application.PersistenceContracts.Repositories.Sales;
using AdventureWorks.Common.Attributes;
using AdventureWorks.Common.Constants;
using AdventureWorks.Common.Filtering;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Infrastructure.Persistence.DbContexts;
using AdventureWorks.Models.Features.Sales;
using Microsoft.EntityFrameworkCore;

namespace AdventureWorks.Infrastructure.Persistence.Repositories.Sales;

/// <summary>
/// Repository for sales order persistence operations.
/// </summary>
[ServiceLifetimeScoped]
public sealed class SalesOrderRepository(AdventureWorksDbContext dbContext)
    : EfRepository<SalesOrderHeader>(dbContext), ISalesOrderRepository
{
    /// <summary>
    /// Retrieves a paginated list of sales orders and the total count of sales orders in the database.
    /// </summary>
    /// <param name="parameters">the input paging and sorting parameters</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <returns>A tuple containing the list of sales orders and the total count</returns>
    public async Task<(IReadOnlyList<SalesOrderHeader>, int)> GetSalesOrdersAsync(
        SalesOrderParameter parameters,
        CancellationToken cancellationToken = default)
    {
        var salesOrderQuery = BuildSalesOrderQuery()
            .AsQueryable();

        if (parameters.CustomerId.HasValue)
        {
            salesOrderQuery = salesOrderQuery.Where(x => x.CustomerId == parameters.CustomerId.Value);
        }

        var totalCount = await salesOrderQuery.CountAsync(cancellationToken);

        salesOrderQuery = ApplyOrdering(salesOrderQuery, parameters);
        salesOrderQuery = salesOrderQuery.Skip(parameters.GetRecordsToSkip()).Take(parameters.PageSize);

        var results = await salesOrderQuery.ToListAsync(cancellationToken);

        return (results.AsReadOnly(), totalCount);
    }

    /// <summary>
    /// Retrieves a paged list of sales orders filtered using the search model.
    /// </summary>
    /// <param name="parameters">the input paging and sorting parameters</param>
    /// <param name="searchModel">the search filter criteria</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <returns>A tuple containing the filtered list of sales orders and the total count</returns>
    public async Task<(IReadOnlyList<SalesOrderHeader>, int)> SearchSalesOrdersAsync(
        SalesOrderParameter parameters,
        SalesOrderSearchModel searchModel,
        CancellationToken cancellationToken = default)
    {
        var salesOrderQuery = BuildSalesOrderQuery()
            .AsQueryable();

        if (searchModel.OrderDateFrom.HasValue)
        {
            salesOrderQuery = salesOrderQuery.Where(x => x.OrderDate >= searchModel.OrderDateFrom.Value);
        }

        if (searchModel.OrderDateTo.HasValue)
        {
            salesOrderQuery = salesOrderQuery.Where(x => x.OrderDate <= searchModel.OrderDateTo.Value);
        }

        if (searchModel.Status.HasValue)
        {
            salesOrderQuery = salesOrderQuery.Where(x => x.Status == searchModel.Status.Value);
        }

        if (searchModel.SalesPersonId.HasValue)
        {
            salesOrderQuery = salesOrderQuery.Where(x => x.SalesPersonId == searchModel.SalesPersonId.Value);
        }

        if (searchModel.TerritoryId.HasValue)
        {
            salesOrderQuery = salesOrderQuery.Where(x => x.TerritoryId == searchModel.TerritoryId.Value);
        }

        if (searchModel.CustomerId.HasValue)
        {
            salesOrderQuery = salesOrderQuery.Where(x => x.CustomerId == searchModel.CustomerId.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchModel.AccountNumber))
            salesOrderQuery = salesOrderQuery.Where(x => x.AccountNumber == searchModel.AccountNumber.Trim());

        var totalCount = await salesOrderQuery.CountAsync(cancellationToken);

        salesOrderQuery = ApplyOrdering(salesOrderQuery, parameters);
        salesOrderQuery = salesOrderQuery.Skip(parameters.GetRecordsToSkip()).Take(parameters.PageSize);

        var results = await salesOrderQuery.ToListAsync(cancellationToken);

        return (results.AsReadOnly(), totalCount);
    }

    /// <summary>
    /// Retrieves the full detail of a single sales order by its identifier, including line items,
    /// their products and special offers, addresses, sales person, territory, ship method, currency
    /// rate and sales reasons. Only the card type and last four digits are read from the card.
    /// Returns null when the order does not exist.
    /// </summary>
    /// <param name="salesOrderId">the sales order primary key</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    /// <returns>The matching <see cref="SalesOrderDetailProjection"/>, or null if not found</returns>
    public async Task<SalesOrderDetailProjection?> GetSalesOrderDetailAsync(
        int salesOrderId,
        CancellationToken cancellationToken = default)
    {
        // Never Include CreditCard: that would read the full card number into the API process.
        // The card columns are projected below so SQL Server returns only the last four digits.
        return await DbContext.SalesOrderHeaders
            .AsNoTracking()
            .Include(x => x.SalesOrderDetails)
                .ThenInclude(d => d.Product)
            .Include(x => x.SalesOrderDetails)
                .ThenInclude(d => d.SpecialOfferProduct)
                    .ThenInclude(sop => sop.SpecialOffer)
            .Include(x => x.BillToAddressEntity)
                .ThenInclude(a => a.StateProvince)
            .Include(x => x.ShipToAddressEntity)
                .ThenInclude(a => a.StateProvince)
            .Include(x => x.SalesPerson)
                .ThenInclude(sp => sp.Employee)
                    .ThenInclude(e => e.PersonBusinessEntity)
            .Include(x => x.TerritoryEntity)
            .Include(x => x.CustomerEntity)
                .ThenInclude(c => c.Person)
            .Include(x => x.CustomerEntity)
                .ThenInclude(c => c.StoreEntity)
            .Include(x => x.ShipMethod)
            .Include(x => x.CurrencyRate)
            .Include(x => x.SalesOrderHeaderSalesReasons)
                .ThenInclude(r => r.SalesReason)
            // Lines and reasons are sibling collections. An order has at most three reasons, so one query is cheap.
            .AsSingleQuery()
            .Where(x => x.SalesOrderId == salesOrderId)
            .Select(x => new SalesOrderDetailProjection(
                x,
                x.CreditCard != null ? x.CreditCard.CardType : null,
                x.CreditCard != null ? x.CreditCard.CardNumber.Substring(x.CreditCard.CardNumber.Length - 4) : null))
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Returns aggregated analytics for the filtered order slice.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Empty dataset:</b> Returns immediately with an empty <c>MonthlyTrend</c> when
    /// <c>CountAsync == 0</c>, skipping the three aggregate queries.
    /// </para>
    /// <para>
    /// <b>Monthly trend cap:</b> The trend query orders months descending and takes the first 24
    /// rows, keeping the 24 most-recent calendar months and silently dropping any older months.
    /// The result list is then reversed to produce ascending (chronological) output.
    /// </para>
    /// <para>
    /// <b>IsPartialMonth:</b> After materializing the trend list, a single <c>MaxAsync</c> on the
    /// filtered dataset resolves the latest order date. Only the entry whose Year and Month match
    /// that date — and whose date falls before the last calendar day of that month — is flagged as
    /// partial. All other entries represent complete calendar months.
    /// </para>
    /// </remarks>
    /// <param name="filter">Optional filter criteria. Null means no filter (full dataset).</param>
    /// <param name="cancellationToken">token to cancel the operation</param>
    public async Task<SalesOrderAnalyticsModel> GetSalesOrderAnalyticsAsync(
        SalesOrderSearchModel? filter,
        CancellationToken cancellationToken = default)
    {
        var filteredQuery = DbContext.SalesOrderHeaders.AsNoTracking().AsQueryable();

        if (filter != null)
        {
            if (filter.OrderDateFrom.HasValue)
            {
                filteredQuery = filteredQuery.Where(x => x.OrderDate >= filter.OrderDateFrom.Value);
            }

            if (filter.OrderDateTo.HasValue)
            {
                filteredQuery = filteredQuery.Where(x => x.OrderDate <= filter.OrderDateTo.Value);
            }

            if (filter.Status.HasValue)
            {
                filteredQuery = filteredQuery.Where(x => x.Status == filter.Status.Value);
            }

            if (filter.SalesPersonId.HasValue)
            {
                filteredQuery = filteredQuery.Where(x => x.SalesPersonId == filter.SalesPersonId.Value);
            }

            if (filter.TerritoryId.HasValue)
            {
                filteredQuery = filteredQuery.Where(x => x.TerritoryId == filter.TerritoryId.Value);
            }

            if (filter.CustomerId.HasValue)
            {
                filteredQuery = filteredQuery.Where(x => x.CustomerId == filter.CustomerId.Value);
            }

            if (!string.IsNullOrWhiteSpace(filter.AccountNumber))
            {
                filteredQuery = filteredQuery.Where(x => x.AccountNumber == filter.AccountNumber.Trim());
            }
        }

        var orderCount = await filteredQuery.CountAsync(cancellationToken);

        // Early return avoids three unnecessary aggregate queries when no orders match.
        if (orderCount == 0)
        {
            return new SalesOrderAnalyticsModel { MonthlyTrend = [] };
        }

        var totalRevenue = await filteredQuery.SumAsync(x => x.TotalDue, cancellationToken);

        var monthlyTrend = await filteredQuery
            .GroupBy(x => new { x.OrderDate.Year, x.OrderDate.Month })
            .Select(g => new SalesOrderMonthlyTrendModel
            {
                Year = g.Key.Year,
                Month = g.Key.Month,
                Revenue = g.Sum(x => x.TotalDue)
            })
            .OrderByDescending(x => x.Year).ThenByDescending(x => x.Month)
            .Take(24)
            .ToListAsync(cancellationToken);

        monthlyTrend.Reverse();

        var maxOrderDate = await filteredQuery.MaxAsync(x => x.OrderDate, cancellationToken);
        foreach (var entry in monthlyTrend)
        {
            entry.IsPartialMonth = entry.Year == maxOrderDate.Year
                && entry.Month == maxOrderDate.Month
                && maxOrderDate.Day < DateTime.DaysInMonth(entry.Year, entry.Month);
        }

        // When no filter is applied the filtered total equals the unfiltered total, so skip the second query.
        var unfilteredTotal = filter is null
            ? totalRevenue
            : await DbContext.SalesOrderHeaders.AsNoTracking().SumAsync(x => x.TotalDue, cancellationToken);

        return new SalesOrderAnalyticsModel
        {
            TotalRevenue = totalRevenue,
            OrderCount = orderCount,
            PercentageOfTotal = unfilteredTotal > 0 ? totalRevenue / unfilteredTotal * 100 : 0,
            MonthlyTrend = monthlyTrend.AsReadOnly()
        };
    }

    /// <summary>
    /// Builds the base query with all necessary entity includes.
    /// </summary>
    /// <returns>A queryable of sales orders with customer and sales person relationships included</returns>
    private IQueryable<SalesOrderHeader> BuildSalesOrderQuery()
    {
        return DbContext.SalesOrderHeaders
            .AsNoTracking()
            .Include(x => x.CustomerEntity)
                .ThenInclude(c => c.Person)
            .Include(x => x.CustomerEntity)
                .ThenInclude(c => c.StoreEntity)
            .Include(x => x.SalesPerson)
                .ThenInclude(sp => sp.Employee)
                    .ThenInclude(e => e.PersonBusinessEntity);
    }

    /// <summary>
    /// Applies ordering to the sales order query based on parameters.
    /// </summary>
    /// <param name="query">the queryable to apply ordering to</param>
    /// <param name="parameters">the sorting parameters</param>
    /// <returns>The ordered queryable</returns>
    private static IQueryable<SalesOrderHeader> ApplyOrdering(
        IQueryable<SalesOrderHeader> query,
        SalesOrderParameter parameters)
    {
        return parameters.OrderBy switch
        {
            SortedResultConstants.OrderDate => parameters.SortOrder == SortedResultConstants.Ascending
                ? query.OrderBy(x => x.OrderDate)
                : query.OrderByDescending(x => x.OrderDate),
            SortedResultConstants.TotalDue => parameters.SortOrder == SortedResultConstants.Ascending
                ? query.OrderBy(x => x.TotalDue)
                : query.OrderByDescending(x => x.TotalDue),
            SortedResultConstants.SalesOrderNumber => parameters.SortOrder == SortedResultConstants.Ascending
                ? query.OrderBy(x => x.SalesOrderNumber)
                : query.OrderByDescending(x => x.SalesOrderNumber),
            _ => parameters.SortOrder == SortedResultConstants.Ascending
                ? query.OrderBy(x => x.SalesOrderId)
                : query.OrderByDescending(x => x.SalesOrderId)
        };
    }
}
