using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Infrastructure.Persistence.Repositories.Sales;

namespace AdventureWorks.UnitTests.Persistence.Repositories.Sales;

[ExcludeFromCodeCoverage]
public sealed class SalesTaxRateRepositoryTests : PersistenceUnitTestBase
{
    private readonly SalesTaxRateRepository _sut;

    public SalesTaxRateRepositoryTests()
    {
        _sut = new SalesTaxRateRepository(DbContext);
    }

    [Fact]
    public async Task ListByStateAsync_returns_only_the_state_rates_ordered_by_tax_type()
    {
        DbContext.SalesTaxRates.AddRange(Rate(1, 57, 2), Rate(2, 57, 1), Rate(3, 63, 1));
        await DbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        var rates = await _sut.ListByStateAsync(57, TestContext.Current.CancellationToken);

        rates.Select(x => x.SalesTaxRateId).Should().Equal(2, 1);
    }

    private static SalesTaxRateEntity Rate(int id, int stateProvinceId, byte taxType) => new()
    {
        SalesTaxRateId = id,
        StateProvinceId = stateProvinceId,
        TaxType = taxType,
        TaxRate = 7m,
        Name = $"Rate {id}"
    };
}
