using AdventureWorks.Application.PersistenceContracts.Repositories.Sales;
using AdventureWorks.Common.Attributes;
using AdventureWorks.Common.Filtering;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Infrastructure.Persistence.DbContexts;
using AdventureWorks.Models.Features.Sales;
using Microsoft.EntityFrameworkCore;

namespace AdventureWorks.Infrastructure.Persistence.Repositories.Sales;

/// <summary>
/// Reads <c>Sales.CurrencyRate</c>.
/// </summary>
[ServiceLifetimeScoped]
public sealed class CurrencyRateRepository(AdventureWorksDbContext dbContext) : ICurrencyRateRepository
{
    private readonly AdventureWorksDbContext _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));

    /// <inheritdoc />
    public async Task<(IReadOnlyList<ExchangeRateModel> Results, int TotalCount)> SearchRatesAsync(
        ExchangeRateParameter parameters,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        var query = _dbContext.CurrencyRates
            .AsNoTracking()
            .Where(x => x.FromCurrencyCode == parameters.From && x.ToCurrencyCode == parameters.To);

        if (parameters.StartDate is { } startDate)
        {
            var from = startDate.ToDateTime(TimeOnly.MinValue);
            query = query.Where(x => x.CurrencyRateDate >= from);
        }

        if (parameters.EndDate is { } endDate)
        {
            var through = endDate.ToDateTime(TimeOnly.MaxValue);
            query = query.Where(x => x.CurrencyRateDate <= through);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        // A date has one rate per pair, so the date alone gives a stable page order.
        var results = await query
            .OrderByDescending(x => x.CurrencyRateDate)
            .Skip(parameters.GetRecordsToSkip())
            .Take(parameters.PageSize)
            .Select(x => new ExchangeRateModel
            {
                RateId = x.CurrencyRateId,
                RateDate = x.CurrencyRateDate,
                AverageRate = x.AverageRate,
                EndOfDayRate = x.EndOfDayRate
            })
            .ToListAsync(cancellationToken);

        return (results.AsReadOnly(), totalCount);
    }

    /// <inheritdoc />
    public async Task<CurrencyRate?> GetLatestRateAsync(
        string fromCurrencyCode,
        string toCurrencyCode,
        DateOnly onOrBefore,
        CancellationToken cancellationToken = default)
    {
        var through = onOrBefore.ToDateTime(TimeOnly.MaxValue);

        return await _dbContext.CurrencyRates
            .AsNoTracking()
            .Where(x => x.FromCurrencyCode == fromCurrencyCode
                && x.ToCurrencyCode == toCurrencyCode
                && x.CurrencyRateDate <= through)
            .OrderByDescending(x => x.CurrencyRateDate)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
