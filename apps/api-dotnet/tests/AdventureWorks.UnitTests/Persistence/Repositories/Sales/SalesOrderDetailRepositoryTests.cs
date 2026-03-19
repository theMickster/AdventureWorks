using AdventureWorks.Domain.Entities.HumanResources;
using AdventureWorks.Domain.Entities.Person;
using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Domain.Entities.Purchasing;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Infrastructure.Persistence.Repositories.Sales;
using AdventureWorks.UnitTests.Setup;
using FluentAssertions;

namespace AdventureWorks.UnitTests.Persistence.Repositories.Sales;

[ExcludeFromCodeCoverage]
public sealed class SalesOrderDetailRepositoryTests : PersistenceUnitTestBase
{
    private readonly SalesOrderRepository _sut;

    public SalesOrderDetailRepositoryTests()
    {
        _sut = new SalesOrderRepository(DbContext);
    }

    [Fact]
    public async Task GetSalesOrderDetailAsync_returns_order_with_line_items_when_found()
    {
        // Arrange
        var product = new Product { ProductId = 1, Name = "Mountain-100 Silver, 38" };
        var specialOfferProduct = new SpecialOfferProduct
        {
            SpecialOfferId = 2,
            ProductId = 1,
            SpecialOffer = new SpecialOffer { SpecialOfferId = 2, Description = "Volume Discount 11 to 14", Type = "Volume Discount", Category = "Reseller" }
        };
        var stateProvince = new StateProvinceEntity { StateProvinceId = 1, Name = "Washington" };
        var billTo = new AddressEntity { AddressId = 1, AddressLine1 = "123 Main St", City = "Seattle", PostalCode = "98101", StateProvince = stateProvince };
        var shipTo = new AddressEntity { AddressId = 2, AddressLine1 = "456 Oak Ave", City = "Redmond", PostalCode = "98052", StateProvince = stateProvince };
        var salesPerson = new SalesPersonEntity
        {
            BusinessEntityId = 275,
            Employee = new EmployeeEntity
            {
                BusinessEntityId = 275,
                PersonBusinessEntity = new PersonEntity { BusinessEntityId = 275, FirstName = "Linda", LastName = "Mitchell" }
            }
        };
        var territory = new SalesTerritoryEntity { TerritoryId = 1, Name = "Northwest", CountryRegionCode = "US", Group = "North America" };
        var customer = new CustomerEntity { CustomerId = 1, Person = new PersonEntity { BusinessEntityId = 1, FirstName = "John", LastName = "Doe" } };

        var salesOrder = new SalesOrderHeader
        {
            SalesOrderId = 43659,
            SalesOrderNumber = "SO43659",
            OrderDate = new DateTime(2011, 5, 31),
            DueDate = new DateTime(2011, 6, 12),
            Status = 5,
            TotalDue = 23153.2339m,
            CustomerId = 1,
            CustomerEntity = customer,
            BillToAddressEntity = billTo,
            ShipToAddressEntity = shipTo,
            SalesPerson = salesPerson,
            TerritoryEntity = territory,
            ShipMethod = CreateShipMethod(),
            SalesOrderDetails = new List<SalesOrderDetail>
            {
                new()
                {
                    SalesOrderDetailId = 1,
                    OrderQty = 1,
                    UnitPrice = 2024.994m,
                    LineTotal = 2024.994m,
                    Product = product,
                    SpecialOfferProduct = specialOfferProduct
                }
            }
        };

        DbContext.SalesOrderHeaders.Add(salesOrder);
        await DbContext.SaveChangesAsync(cancellationToken: TestContext.Current.CancellationToken);
        DbContext.ChangeTracker.Clear();

        // Act
        var result = await _sut.GetSalesOrderDetailAsync(43659, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        var order = result!.Order;
        order.SalesOrderId.Should().Be(43659);
        order.SalesOrderDetails.Should().HaveCount(1);
        order.SalesOrderDetails.First().Product.Name.Should().Be("Mountain-100 Silver, 38");
        order.SalesOrderDetails.First().SpecialOfferProduct.SpecialOffer.Description.Should().Be("Volume Discount 11 to 14");
        order.BillToAddressEntity.Should().NotBeNull();
        order.BillToAddressEntity!.StateProvince.Should().NotBeNull();
        order.BillToAddressEntity.StateProvince!.Name.Should().Be("Washington");
        order.ShipToAddressEntity.Should().NotBeNull();
        order.SalesPerson.Should().NotBeNull();
        order.SalesPerson!.Employee.PersonBusinessEntity.FirstName.Should().Be("Linda");
        order.TerritoryEntity.Should().NotBeNull();
        order.TerritoryEntity!.Name.Should().Be("Northwest");
    }

    [Fact]
    public async Task GetSalesOrderDetailAsync_returns_null_when_order_not_found()
    {
        // Act
        var result = await _sut.GetSalesOrderDetailAsync(999999, CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetSalesOrderDetailAsync_uses_no_tracking()
    {
        // Arrange
        var customer = new CustomerEntity { CustomerId = 1, Person = new PersonEntity { BusinessEntityId = 1, FirstName = "John", LastName = "Doe" } };
        var stateProvince = new StateProvinceEntity { StateProvinceId = 2, Name = "Oregon" };
        var salesOrder = new SalesOrderHeader
        {
            SalesOrderId = 43700,
            SalesOrderNumber = "SO43700",
            OrderDate = new DateTime(2012, 1, 1),
            DueDate = new DateTime(2012, 1, 15),
            Status = 5,
            TotalDue = 100m,
            CustomerId = 1,
            CustomerEntity = customer,
            ShipMethod = CreateShipMethod(),
            BillToAddressEntity = new AddressEntity { AddressId = 10, AddressLine1 = "1 St", City = "Portland", PostalCode = "97201", StateProvince = stateProvince },
            ShipToAddressEntity = new AddressEntity { AddressId = 11, AddressLine1 = "2 St", City = "Portland", PostalCode = "97201", StateProvince = stateProvince },
            SalesOrderDetails = []
        };

        DbContext.SalesOrderHeaders.Add(salesOrder);
        await DbContext.SaveChangesAsync(cancellationToken: TestContext.Current.CancellationToken);
        DbContext.ChangeTracker.Clear();

        // Act
        var result = await _sut.GetSalesOrderDetailAsync(43700, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        DbContext.ChangeTracker.Entries().Should().BeEmpty();
    }

    [Fact]
    public async Task GetSalesOrderDetailAsync_returns_card_type_and_last_four_digits_without_loading_the_card()
    {
        // Arrange
        var salesOrder = CreateMinimalOrder(43697);
        salesOrder.CreditCard = new CreditCard { CreditCardId = 1, CardType = "Vista", CardNumber = "00000000001234" };
        salesOrder.CurrencyRate = new CurrencyRate
        {
            CurrencyRateId = 2,
            FromCurrencyCode = "USD",
            ToCurrencyCode = "CAD",
            EndOfDayRate = 1.4683m,
            CurrencyRateDate = new DateTime(2011, 5, 31)
        };
        salesOrder.SalesOrderHeaderSalesReasons =
        [
            new() { SalesReason = new SalesReason { SalesReasonId = 1, Name = "Price", ReasonType = "Other" } }
        ];
        await SaveAndDetachAsync(salesOrder);

        // Act
        var result = await _sut.GetSalesOrderDetailAsync(43697, TestContext.Current.CancellationToken);

        // Assert
        using var scope = new AssertionScope();
        result!.CardType.Should().Be("Vista");
        result.CardLastFourDigits.Should().Be("1234");
        result.Order.CreditCard.Should().BeNull();
        result.Order.ShipMethod.Name.Should().Be("CARGO TRANSPORT 5");
        result.Order.CurrencyRate.ToCurrencyCode.Should().Be("CAD");
        result.Order.SalesOrderHeaderSalesReasons.Should().ContainSingle()
            .Which.SalesReason.Name.Should().Be("Price");
    }

    [Fact]
    public async Task GetSalesOrderDetailAsync_returns_order_without_card_currency_rate_or_sales_reasons()
    {
        // Arrange
        await SaveAndDetachAsync(CreateMinimalOrder(44132));

        // Act
        var result = await _sut.GetSalesOrderDetailAsync(44132, TestContext.Current.CancellationToken);

        // Assert
        using var scope = new AssertionScope();
        result!.CardType.Should().BeNull();
        result.CardLastFourDigits.Should().BeNull();
        result.Order.CurrencyRate.Should().BeNull();
        result.Order.SalesOrderHeaderSalesReasons.Should().BeEmpty();
    }

    private static ShipMethod CreateShipMethod() => new() { ShipMethodId = 5, Name = "CARGO TRANSPORT 5" };

    private static SalesOrderHeader CreateMinimalOrder(int salesOrderId)
    {
        var stateProvince = new StateProvinceEntity { StateProvinceId = 3, Name = "Alberta" };
        return new SalesOrderHeader
        {
            SalesOrderId = salesOrderId,
            SalesOrderNumber = $"SO{salesOrderId}",
            CustomerEntity = new CustomerEntity { CustomerId = 1 },
            ShipMethod = CreateShipMethod(),
            BillToAddressEntity = new AddressEntity { AddressId = 20, AddressLine1 = "1 St", City = "Calgary", PostalCode = "T2P", StateProvince = stateProvince },
            ShipToAddressEntity = new AddressEntity { AddressId = 21, AddressLine1 = "2 St", City = "Calgary", PostalCode = "T2P", StateProvince = stateProvince },
            SalesOrderDetails = []
        };
    }

    private async Task SaveAndDetachAsync(SalesOrderHeader salesOrder)
    {
        DbContext.SalesOrderHeaders.Add(salesOrder);
        await DbContext.SaveChangesAsync(cancellationToken: TestContext.Current.CancellationToken);
        DbContext.ChangeTracker.Clear();
    }
}
