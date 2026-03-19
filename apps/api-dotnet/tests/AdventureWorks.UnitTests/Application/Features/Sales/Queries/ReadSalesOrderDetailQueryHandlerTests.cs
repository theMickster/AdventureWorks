using AdventureWorks.Application.Features.Sales.Queries;
using AdventureWorks.Application.PersistenceContracts.Repositories.Sales;
using AdventureWorks.Domain.Entities.HumanResources;
using AdventureWorks.Domain.Entities.Person;
using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Domain.Entities.Purchasing;
using AdventureWorks.Domain.Entities.Sales;
namespace AdventureWorks.UnitTests.Application.Features.Sales.Queries;

public sealed class ReadSalesOrderDetailQueryHandlerTests : UnitTestBase
{
    private readonly IMapper _mapper;
    private readonly Mock<ISalesOrderRepository> _mockSalesOrderRepository = new();
    private readonly ReadSalesOrderDetailQueryHandler _sut;

    public ReadSalesOrderDetailQueryHandlerTests()
    {
        _mapper = SharedMapper;
        _sut = new ReadSalesOrderDetailQueryHandler(_mapper, _mockSalesOrderRepository.Object);
    }

    [Fact]
    public async Task Handle_returns_detail_model_when_order_exists()
    {
        // Arrange
        var stateProvince = new StateProvinceEntity { StateProvinceId = 10, Name = "Washington" };
        var billTo = new AddressEntity
        {
            AddressId = 1,
            AddressLine1 = "123 Main St",
            City = "Seattle",
            PostalCode = "98101",
            StateProvince = stateProvince
        };
        var shipTo = new AddressEntity
        {
            AddressId = 2,
            AddressLine1 = "456 Oak Ave",
            City = "Redmond",
            PostalCode = "98052",
            StateProvince = stateProvince
        };
        var salesPersonEmployee = new EmployeeEntity
        {
            BusinessEntityId = 275,
            PersonBusinessEntity = new PersonEntity { FirstName = "Linda", LastName = "Mitchell" }
        };
        var territory = new SalesTerritoryEntity { TerritoryId = 1, Name = "Northwest" };
        var product = new Product { ProductId = 776, Name = "Mountain-100 Silver, 38", ProductNumber = "BK-M82S-38" };
        var specialOffer = new SpecialOffer { SpecialOfferId = 2, Description = "Volume Discount 11 to 14" };

        var customer = new CustomerEntity
        {
            CustomerId = 676,
            Person = new PersonEntity { FirstName = "Jon", LastName = "Yang" }
        };

        var entity = new SalesOrderHeader
        {
            SalesOrderId = 43659,
            SalesOrderNumber = "SO43659",
            OrderDate = new DateTime(2011, 5, 31),
            DueDate = new DateTime(2011, 6, 12),
            Status = 5,
            SubTotal = 20565.6206m,
            TaxAmt = 1971.5149m,
            Freight = 616.0984m,
            TotalDue = 23153.2339m,
            SalesPersonId = 275,
            BillToAddressEntity = billTo,
            ShipToAddressEntity = shipTo,
            CustomerEntity = customer,
            SalesPerson = new SalesPersonEntity { Employee = salesPersonEmployee },
            TerritoryEntity = territory,
            SalesOrderDetails = new List<SalesOrderDetail>
            {
                new()
                {
                    SalesOrderDetailId = 1,
                    OrderQty = 1,
                    UnitPrice = 2024.994m,
                    UnitPriceDiscount = 0.02m,
                    LineTotal = 1984.494m,
                    CarrierTrackingNumber = "4911-403C-98",
                    ProductId = 776,
                    Product = product,
                    SpecialOfferId = 2,
                    SpecialOfferProduct = new SpecialOfferProduct { SpecialOfferId = 2, ProductId = 776, SpecialOffer = specialOffer }
                }
            }
        };

        _mockSalesOrderRepository
            .Setup(x => x.GetSalesOrderDetailAsync(43659, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Projection(entity));

        // Act
        var result = await _sut.Handle(new ReadSalesOrderDetailQuery { SalesOrderId = 43659 }, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.SalesOrderId.Should().Be(43659);
        result.SalesOrderNumber.Should().Be("SO43659");
        result.StatusDescription.Should().Be("Shipped");
        result.SalesPersonId.Should().Be(275);
        result.SalesPersonName.Should().Be("Linda Mitchell");
        result.CustomerId.Should().Be(676);
        result.CustomerName.Should().Be("Jon Yang");
        result.TerritoryName.Should().Be("Northwest");
        result.BillToAddress!.AddressLine1.Should().Be("123 Main St");
        result.BillToAddress.StateProvince.Should().Be("Washington");
        result.ShipToAddress!.AddressLine1.Should().Be("456 Oak Ave");
        result.LineItems.Should().HaveCount(1);
        result.LineItems[0].ProductName.Should().Be("Mountain-100 Silver, 38");
        result.LineItems[0].OrderQty.Should().Be(1);
        result.LineItems[0].UnitPrice.Should().Be(2024.994m);
        result.LineItems[0].UnitPriceDiscount.Should().Be(0.02m);
        result.LineItems[0].LineTotal.Should().Be(1984.494m);
        result.LineItems[0].ProductId.Should().Be(776);
        result.LineItems[0].ProductNumber.Should().Be("BK-M82S-38");
        result.LineItems[0].SpecialOfferId.Should().Be(2);
        result.LineItems[0].SpecialOfferDescription.Should().Be("Volume Discount 11 to 14");
        result.LineItems[0].CarrierTrackingNumber.Should().Be("4911-403C-98");
    }

    [Fact]
    public async Task Handle_maps_carrier_tracking_number_as_null_when_not_present()
    {
        // Arrange
        var entity = new SalesOrderHeader
        {
            SalesOrderId = 43697,
            SalesOrderNumber = "SO43697",
            SalesOrderDetails = new List<SalesOrderDetail>
            {
                new() { SalesOrderDetailId = 1, CarrierTrackingNumber = null }
            }
        };

        _mockSalesOrderRepository
            .Setup(x => x.GetSalesOrderDetailAsync(43697, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Projection(entity));

        // Act
        var result = await _sut.Handle(new ReadSalesOrderDetailQuery { SalesOrderId = 43697 }, CancellationToken.None);

        // Assert
        result!.LineItems.Should().ContainSingle().Which.CarrierTrackingNumber.Should().BeNull();
    }

    [Fact]
    public async Task Handle_returns_null_when_order_not_found()
    {
        // Arrange
        _mockSalesOrderRepository
            .Setup(x => x.GetSalesOrderDetailAsync(999999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((SalesOrderDetailProjection?)null);

        // Act
        var result = await _sut.Handle(new ReadSalesOrderDetailQuery { SalesOrderId = 999999 }, CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task Handle_returns_null_salesperson_name_when_salesperson_not_assigned()
    {
        // Arrange
        var entity = new SalesOrderHeader
        {
            SalesOrderId = 43660,
            SalesOrderNumber = "SO43660",
            OrderDate = new DateTime(2011, 5, 31),
            DueDate = new DateTime(2011, 6, 12),
            Status = 1,
            BillToAddressEntity = new AddressEntity
            {
                AddressLine1 = "1 Test St",
                City = "Portland",
                PostalCode = "97201",
                StateProvince = new StateProvinceEntity { Name = "Oregon" }
            },
            ShipToAddressEntity = new AddressEntity
            {
                AddressLine1 = "1 Test St",
                City = "Portland",
                PostalCode = "97201",
                StateProvince = new StateProvinceEntity { Name = "Oregon" }
            },
            SalesPerson = null,
            TerritoryEntity = null,
            SalesOrderDetails = []
        };

        _mockSalesOrderRepository
            .Setup(x => x.GetSalesOrderDetailAsync(43660, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Projection(entity));

        // Act
        var result = await _sut.Handle(new ReadSalesOrderDetailQuery { SalesOrderId = 43660 }, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.SalesPersonName.Should().BeNull();
        result.TerritoryName.Should().BeNull();
        result.LineItems.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_maps_store_customer_id_and_name()
    {
        // Arrange
        var entity = new SalesOrderHeader
        {
            SalesOrderId = 43663,
            SalesOrderNumber = "SO43663",
            OrderDate = new DateTime(2011, 5, 31),
            DueDate = new DateTime(2011, 6, 12),
            Status = 5,
            CustomerEntity = new CustomerEntity
            {
                CustomerId = 29486,
                StoreEntity = new StoreEntity { BusinessEntityId = 296, Name = "Riders Company" }
            },
            BillToAddressEntity = new AddressEntity
            {
                AddressLine1 = "1 Store St",
                City = "Seattle",
                PostalCode = "98101",
                StateProvince = new StateProvinceEntity { Name = "Washington" }
            },
            ShipToAddressEntity = new AddressEntity
            {
                AddressLine1 = "1 Store St",
                City = "Seattle",
                PostalCode = "98101",
                StateProvince = new StateProvinceEntity { Name = "Washington" }
            },
            SalesOrderDetails = []
        };

        _mockSalesOrderRepository
            .Setup(x => x.GetSalesOrderDetailAsync(43663, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Projection(entity));

        // Act
        var result = await _sut.Handle(new ReadSalesOrderDetailQuery { SalesOrderId = 43663 }, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.CustomerId.Should().Be(29486);
        result.CustomerName.Should().Be("Riders Company");
    }

    [Fact]
    public async Task Handle_returns_zero_customer_id_and_empty_name_when_customer_is_not_available()
    {
        // Arrange
        var entity = new SalesOrderHeader
        {
            SalesOrderId = 43664,
            SalesOrderNumber = "SO43664",
            OrderDate = new DateTime(2011, 5, 31),
            DueDate = new DateTime(2011, 6, 12),
            Status = 1,
            CustomerEntity = null,
            BillToAddressEntity = new AddressEntity
            {
                AddressLine1 = "2 Test St",
                City = "Portland",
                PostalCode = "97201",
                StateProvince = new StateProvinceEntity { Name = "Oregon" }
            },
            ShipToAddressEntity = new AddressEntity
            {
                AddressLine1 = "2 Test St",
                City = "Portland",
                PostalCode = "97201",
                StateProvince = new StateProvinceEntity { Name = "Oregon" }
            },
            SalesOrderDetails = []
        };

        _mockSalesOrderRepository
            .Setup(x => x.GetSalesOrderDetailAsync(43664, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Projection(entity));

        // Act
        var result = await _sut.Handle(new ReadSalesOrderDetailQuery { SalesOrderId = 43664 }, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.CustomerId.Should().Be(0);
        result.CustomerName.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_returns_null_territory_name_when_territory_not_assigned()
    {
        // Arrange
        var entity = new SalesOrderHeader
        {
            SalesOrderId = 43661,
            SalesOrderNumber = "SO43661",
            OrderDate = new DateTime(2011, 5, 31),
            DueDate = new DateTime(2011, 6, 12),
            Status = 2,
            BillToAddressEntity = new AddressEntity
            {
                AddressLine1 = "2 Test St",
                City = "Portland",
                PostalCode = "97201",
                StateProvince = new StateProvinceEntity { Name = "Oregon" }
            },
            ShipToAddressEntity = new AddressEntity
            {
                AddressLine1 = "2 Test St",
                City = "Portland",
                PostalCode = "97201",
                StateProvince = new StateProvinceEntity { Name = "Oregon" }
            },
            SalesPerson = null,
            TerritoryEntity = null,
            SalesOrderDetails = []
        };

        _mockSalesOrderRepository
            .Setup(x => x.GetSalesOrderDetailAsync(43661, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Projection(entity));

        // Act
        var result = await _sut.Handle(new ReadSalesOrderDetailQuery { SalesOrderId = 43661 }, CancellationToken.None);

        // Assert
        result!.TerritoryName.Should().BeNull();
    }

    [Fact]
    public async Task Handle_maps_address_line2_as_null_when_not_present()
    {
        // Arrange
        var entity = new SalesOrderHeader
        {
            SalesOrderId = 43662,
            SalesOrderNumber = "SO43662",
            OrderDate = new DateTime(2011, 5, 31),
            DueDate = new DateTime(2011, 6, 12),
            Status = 5,
            BillToAddressEntity = new AddressEntity
            {
                AddressLine1 = "3 Test St",
                AddressLine2 = null,
                City = "Denver",
                PostalCode = "80201",
                StateProvince = new StateProvinceEntity { Name = "Colorado" }
            },
            ShipToAddressEntity = new AddressEntity
            {
                AddressLine1 = "3 Test St",
                AddressLine2 = null,
                City = "Denver",
                PostalCode = "80201",
                StateProvince = new StateProvinceEntity { Name = "Colorado" }
            },
            SalesPerson = null,
            TerritoryEntity = null,
            SalesOrderDetails = []
        };

        _mockSalesOrderRepository
            .Setup(x => x.GetSalesOrderDetailAsync(43662, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Projection(entity));

        // Act
        var result = await _sut.Handle(new ReadSalesOrderDetailQuery { SalesOrderId = 43662 }, CancellationToken.None);

        // Assert
        result!.BillToAddress!.AddressLine2.Should().BeNull();
        result.ShipToAddress!.AddressLine2.Should().BeNull();
    }

    [Fact]
    public async Task Handle_maps_shipping_payment_currency_and_sales_reasons()
    {
        // Arrange
        var entity = new SalesOrderHeader
        {
            SalesOrderId = 43697,
            SalesOrderNumber = "SO43697",
            OnlineOrderFlag = true,
            ShipMethodId = 5,
            ShipMethod = new ShipMethod { ShipMethodId = 5, Name = "CARGO TRANSPORT 5" },
            CurrencyRate = new CurrencyRate
            {
                ToCurrencyCode = "CAD",
                AverageRate = 1.4641m,
                EndOfDayRate = 1.4683m,
                CurrencyRateDate = new DateTime(2011, 5, 31)
            },
            SalesOrderHeaderSalesReasons =
            [
                new() { SalesReason = new SalesReason { SalesReasonId = 1, Name = "Price", ReasonType = "Other" } },
                new() { SalesReason = new SalesReason { SalesReasonId = 2, Name = "On Promotion", ReasonType = "Promotion" } }
            ]
        };

        _mockSalesOrderRepository
            .Setup(x => x.GetSalesOrderDetailAsync(43697, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SalesOrderDetailProjection(entity, "Vista", "1234"));

        // Act
        var result = await _sut.Handle(new ReadSalesOrderDetailQuery { SalesOrderId = 43697 }, CancellationToken.None);

        // Assert
        using var scope = new AssertionScope();
        result!.ShipMethodId.Should().Be(5);
        result.ShipMethodName.Should().Be("CARGO TRANSPORT 5");
        result.OnlineOrderFlag.Should().BeTrue();
        result.CardType.Should().Be("Vista");
        result.CardLastFourDigits.Should().Be("1234");
        result.CurrencyCode.Should().Be("CAD");
        result.ExchangeRate.Should().Be(1.4683m);
        result.ExchangeRateDate.Should().Be(new DateTime(2011, 5, 31));
        result.SalesReasons.Select(x => x.Name).Should().Equal("Price", "On Promotion");
        result.SalesReasons.Select(x => x.ReasonType).Should().Equal("Other", "Promotion");
    }

    [Fact]
    public async Task Handle_returns_usd_and_empty_values_when_optional_data_is_missing()
    {
        // Arrange
        var entity = new SalesOrderHeader
        {
            SalesOrderId = 44132,
            SalesOrderNumber = "SO44132",
            SalesOrderHeaderSalesReasons = []
        };

        _mockSalesOrderRepository
            .Setup(x => x.GetSalesOrderDetailAsync(44132, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Projection(entity));

        // Act
        var result = await _sut.Handle(new ReadSalesOrderDetailQuery { SalesOrderId = 44132 }, CancellationToken.None);

        // Assert
        using var scope = new AssertionScope();
        result!.CardType.Should().BeNull();
        result.CardLastFourDigits.Should().BeNull();
        result.CurrencyCode.Should().Be("USD");
        result.ExchangeRate.Should().BeNull();
        result.ExchangeRateDate.Should().BeNull();
        result.SalesReasons.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_throws_argument_null_exception_when_request_is_null()
    {
        // Act
        var act = async () => await _sut.Handle(null!, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    private static SalesOrderDetailProjection Projection(SalesOrderHeader order) => new(order, null, null);
}
