using AdventureWorks.Application.Features.Sales.Services;
using AdventureWorks.Application.PersistenceContracts.Repositories;
using AdventureWorks.Application.PersistenceContracts.Repositories.Sales;
using AdventureWorks.Domain.Entities.Person;
using AdventureWorks.Domain.Entities.Sales;

namespace AdventureWorks.UnitTests.Application.Features.Sales.Services;

[ExcludeFromCodeCoverage]
public sealed class StateTaxRateServiceTests : UnitTestBase
{
    private readonly Mock<ISalesTaxRateRepository> _mockRateRepository = new();
    private readonly Mock<IStateProvinceRepository> _mockStateRepository = new();
    private readonly StateTaxRateService _sut;

    public StateTaxRateServiceTests()
    {
        _sut = new StateTaxRateService(SharedMapper, _mockRateRepository.Object, _mockStateRepository.Object);
    }

    [Fact]
    public async Task GetTaxRatesAsync_returns_the_rates_with_their_type_labels()
    {
        SetupRates(
            new SalesTaxRateEntity { TaxType = 1, TaxRate = 14.25m, Name = "Retail rate" },
            new SalesTaxRateEntity { TaxType = 2, TaxRate = 7m, Name = "Wholesale rate" },
            new SalesTaxRateEntity { TaxType = 3, TaxRate = 5m, Name = "Every sale" });

        var result = await _sut.GetTaxRatesAsync(57, TestContext.Current.CancellationToken);

        result!.StateProvinceId.Should().Be(57);
        result.IsTaxConfigured.Should().BeTrue();
        result.TaxRates.Should().BeEquivalentTo(
            [
                new { TaxType = (byte)1, TypeLabel = "Retail", TaxRate = 14.25m, Name = "Retail rate" },
                new { TaxType = (byte)2, TypeLabel = "Wholesale", TaxRate = 7m, Name = "Wholesale rate" },
                new { TaxType = (byte)3, TypeLabel = "All sales", TaxRate = 5m, Name = "Every sale" }
            ],
            options => options.WithStrictOrdering());
    }

    [Fact]
    public async Task GetTaxRatesAsync_state_without_rates_is_not_configured()
    {
        SetupRates();
        _mockStateRepository
            .Setup(x => x.GetByIdAsync(2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StateProvinceEntity { StateProvinceId = 2 });

        var result = await _sut.GetTaxRatesAsync(2, TestContext.Current.CancellationToken);

        result!.IsTaxConfigured.Should().BeFalse();
        result.TaxRates.Should().BeEmpty();
    }

    [Fact]
    public async Task GetTaxRatesAsync_returns_null_for_an_unknown_state()
    {
        SetupRates();

        var result = await _sut.GetTaxRatesAsync(9999999, TestContext.Current.CancellationToken);

        result.Should().BeNull();
    }

    private void SetupRates(params SalesTaxRateEntity[] rates) =>
        _mockRateRepository
            .Setup(x => x.ListByStateAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(rates);
}
