using AdventureWorks.Application.Features.Sales.Services;
using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using AdventureWorks.Application.PersistenceContracts.Repositories.Sales;
using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Models.Features.Sales;
using FluentValidation;
using FluentValidation.Results;
using System.Globalization;

namespace AdventureWorks.UnitTests.Application.Features.Sales.Services;

[ExcludeFromCodeCoverage]
public sealed class OrderPricingServiceTests : UnitTestBase
{
    private const int CustomerId = 11000;
    private const int ProductId = 782;
    private const decimal ListPrice = 2294.99m;

    private static readonly DateOnly AsOf = new(2013, 6, 15);

    private readonly Mock<ICustomerRepository> _mockCustomerRepository = new();
    private readonly Mock<IProductRepository> _mockProductRepository = new();
    private readonly Mock<ISpecialOfferEligibilityService> _mockEligibilityService = new();
    private readonly List<Product> _products = [];
    private readonly OrderPricingService _sut;

    public OrderPricingServiceTests()
    {
        _sut = new OrderPricingService(
            _mockCustomerRepository.Object, _mockProductRepository.Object, _mockEligibilityService.Object);

        _mockProductRepository
            .Setup(x => x.ListByIdsAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<int> ids, CancellationToken _) =>
                _products.Where(x => ids.Contains(x.ProductId)).ToList());

        SetupIndividual();
        AddProduct();
        SetupOffers(NoDiscount());
    }

    [Fact]
    public void Constructor_rejects_null_dependencies()
    {
        using (new AssertionScope())
        {
            ((Action)(() => _ = new OrderPricingService(
                    null!, _mockProductRepository.Object, _mockEligibilityService.Object)))
                .Should().Throw<ArgumentNullException>().WithParameterName("customerRepository");
            ((Action)(() => _ = new OrderPricingService(
                    _mockCustomerRepository.Object, null!, _mockEligibilityService.Object)))
                .Should().Throw<ArgumentNullException>().WithParameterName("productRepository");
            ((Action)(() => _ = new OrderPricingService(
                    _mockCustomerRepository.Object, _mockProductRepository.Object, null!)))
                .Should().Throw<ArgumentNullException>().WithParameterName("eligibilityService");
        }
    }

    [Fact]
    public async Task PriceAsync_rejects_null_lines()
    {
        var act = () => _sut.PriceAsync(CustomerId, null!, AsOf, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("lines");
    }

    [Fact]
    public async Task PriceAsync_charges_an_individual_the_list_price()
    {
        var result = await PriceAsync(Line(ProductId, 2));

        result.Should().BeEquivalentTo(new SalesOrderQuoteModel
        {
            CustomerId = CustomerId,
            Lines =
            [
                new SalesOrderQuoteLineModel
                {
                    ProductId = ProductId,
                    Quantity = 2,
                    UnitPrice = 2294.99m,
                    UnitPriceDiscount = 0m,
                    LineTotal = 4589.98m,
                    SpecialOfferId = 1,
                    SpecialOfferDescription = "No Discount"
                }
            ],
            SubTotal = 4589.98m
        });
    }

    [Fact]
    public async Task PriceAsync_charges_a_store_the_dealer_price()
    {
        SetupStore();

        var result = await PriceAsync(Line(ProductId, 1));

        result.Lines[0].UnitPrice.Should().Be(1376.994m);
        result.SubTotal.Should().Be(1376.994m);
    }

    [Fact]
    public async Task PriceAsync_rounds_the_dealer_price_to_four_places_and_does_not_truncate()
    {
        SetupStore();
        _products.Clear();
        AddProduct(listPrice: 10.0001m);

        var result = await PriceAsync(Line(ProductId, 1));

        result.Lines[0].UnitPrice.Should().Be(6.0001m);
    }

    [Fact]
    public async Task PriceAsync_rounds_the_line_total_to_six_places_and_the_subtotal_to_four()
    {
        _products.Clear();
        AddProduct(listPrice: 0.1235m);
        SetupOffers(Offer(20, 0.1235m, "Customer"));

        var result = await PriceAsync(Line(ProductId, 1));

        result.Lines[0].LineTotal.Should().Be(0.108248m);
        result.SubTotal.Should().Be(0.1082m);
    }

    [Fact]
    public async Task PriceAsync_gives_a_store_the_first_offer_it_can_have()
    {
        SetupStore();
        SetupOffers(
            Offer(30, 0.50m, "Customer"), Offer(31, 0.10m, "Reseller"), Offer(32, 0.05m, "Reseller"), NoDiscount());

        var result = await PriceAsync(Line(ProductId, 2));

        result.Lines[0].Should().BeEquivalentTo(
            new { SpecialOfferId = 31, UnitPriceDiscount = 0.10m, LineTotal = 2478.5892m });
    }

    [Fact]
    public async Task PriceAsync_gives_an_individual_a_customer_offer()
    {
        SetupOffers(Offer(31, 0.60m, "Reseller"), Offer(30, 0.50m, "Customer"), NoDiscount());

        var result = await PriceAsync(Line(ProductId, 1));

        result.Lines[0].SpecialOfferId.Should().Be(30);
        result.Lines[0].LineTotal.Should().Be(1147.495m);
    }

    [Fact]
    public async Task PriceAsync_does_not_give_an_individual_a_reseller_offer()
    {
        SetupOffers(Offer(31, 0.10m, "Reseller"), NoDiscount());

        var result = await PriceAsync(Line(ProductId, 1));

        result.Lines[0].SpecialOfferId.Should().Be(1);
    }

    [Fact]
    public async Task PriceAsync_keeps_the_eligibility_order_between_offers_with_the_same_discount()
    {
        SetupOffers(Offer(40, 0.05m, "Customer"), Offer(41, 0.05m, "Customer"));

        var result = await PriceAsync(Line(ProductId, 1));

        result.Lines[0].SpecialOfferId.Should().Be(40);
    }

    [Theory]
    [InlineData("2013-06-15T00:00:00")]
    [InlineData("2013-06-15T23:59:59")]
    [InlineData("2013-06-16T00:00:00")]
    public async Task PriceAsync_sells_a_product_through_its_sell_end_date(string sellEndDate)
    {
        _products.Clear();
        AddProduct(sellEndDate: DateTime.Parse(sellEndDate, CultureInfo.InvariantCulture));

        var result = await PriceAsync(Line(ProductId, 1));

        result.Lines.Should().ContainSingle();
    }

    [Fact]
    public async Task PriceAsync_rejects_a_product_whose_sell_end_date_has_passed()
    {
        _products.Clear();
        AddProduct(sellEndDate: new DateTime(2013, 6, 14));

        await AssertCannotBeOrderedAsync();
    }

    [Theory]
    [InlineData("2013-06-14T00:00:00")]
    [InlineData("2013-06-15T00:00:00")]
    [InlineData("2013-06-15T23:59:59")]
    public async Task PriceAsync_sells_a_product_from_its_sell_start_date(string sellStartDate)
    {
        _products.Clear();
        AddProduct(sellStartDate: DateTime.Parse(sellStartDate, CultureInfo.InvariantCulture));

        var result = await PriceAsync(Line(ProductId, 1));

        result.Lines.Should().ContainSingle();
    }

    [Fact]
    public async Task PriceAsync_rejects_a_product_whose_sell_start_date_has_not_arrived()
    {
        _products.Clear();
        AddProduct(sellStartDate: new DateTime(2013, 6, 16));

        await AssertCannotBeOrderedAsync();
    }

    [Fact]
    public async Task PriceAsync_rejects_a_discontinued_product_even_before_the_date()
    {
        _products.Clear();
        AddProduct(discontinuedDate: new DateTime(2099, 1, 1));

        await AssertCannotBeOrderedAsync();
    }

    [Fact]
    public async Task PriceAsync_rejects_a_product_that_is_not_a_finished_good()
    {
        _products.Clear();
        AddProduct(finishedGood: false);

        await AssertCannotBeOrderedAsync();
    }

    [Fact]
    public async Task PriceAsync_rejects_a_product_with_no_list_price()
    {
        _products.Clear();
        AddProduct(listPrice: 0m);

        await AssertCannotBeOrderedAsync();
    }

    [Fact]
    public async Task PriceAsync_reports_every_line_with_a_product_problem()
    {
        AddProduct(productId: 709, sellEndDate: new DateTime(2012, 5, 29));

        var errors = await FailAsync(Line(ProductId, 1), Line(9999999, 1), Line(709, 1));

        errors.Select(x => (x.PropertyName, x.ErrorCode)).Should().Equal(
            ("Lines[1].ProductId", "Rule-09"), ("Lines[2].ProductId", "Rule-10"));
        errors[0].ErrorMessage.Should().Contain("9999999");
        _mockEligibilityService.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("none")]
    [InlineData("unknown product")]
    [InlineData("reseller only")]
    public async Task PriceAsync_rejects_a_line_with_no_offer_for_the_customer(string offers)
    {
        _mockEligibilityService.Reset();
        IReadOnlyList<EligibleOfferModel>? eligible = offers switch
        {
            "none" => [],
            "reseller only" => [Offer(31, 0.10m, "Reseller")],
            _ => null
        };
        _mockEligibilityService
            .Setup(x => x.ListEligibleOffersAsync(
                It.IsAny<int>(), It.IsAny<int>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(eligible);

        var errors = await FailAsync(Line(ProductId, 1));

        errors.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new { PropertyName = "Lines[0].ProductId", ErrorCode = "Rule-11" });
    }

    [Fact]
    public async Task PriceAsync_rejects_an_unknown_customer_before_reading_products()
    {
        _mockCustomerRepository.Reset();

        var errors = await FailAsync(Line(ProductId, 1));

        errors.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new { PropertyName = "CustomerId", ErrorCode = "Rule-07" });
        _mockProductRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task PriceAsync_rejects_a_store_customer_with_no_person()
    {
        SetupCustomer(new CustomerEntity { CustomerId = CustomerId, StoreId = 934 });

        var errors = await FailAsync(Line(ProductId, 1));

        errors.Should().ContainSingle().Which.ErrorCode.Should().Be("Rule-08");
        errors[0].ErrorMessage.Should().Contain("cannot order");
        _mockProductRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task PriceAsync_prices_repeated_products_by_their_own_quantity_in_request_order()
    {
        AddProduct(productId: 707, listPrice: 34.99m);
        SetupOffers(ProductId, 12, Offer(2, 0.02m, "Customer"));
        SetupOffers(ProductId, 1, NoDiscount());
        SetupOffers(707, 3, NoDiscount());

        var result = await PriceAsync(Line(ProductId, 12), Line(707, 3), Line(ProductId, 1));

        result.Lines.Select(x => (x.ProductId, x.Quantity, x.SpecialOfferId))
            .Should().Equal((ProductId, 12, 2), (707, 3, 1), (ProductId, 1, 1));
        result.SubTotal.Should().Be(result.Lines.Sum(x => x.LineTotal));
        _mockProductRepository.Verify(
            x => x.ListByIdsAsync(
                It.Is<IReadOnlyCollection<int>>(ids => ids.SequenceEqual(new[] { ProductId, 707 })),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task PriceAsync_passes_the_date_and_cancellation_token_through()
    {
        using var source = new CancellationTokenSource();

        await _sut.PriceAsync(CustomerId, [Line(ProductId, 5)], AsOf, source.Token);

        _mockCustomerRepository.Verify(x => x.GetByIdAsync(CustomerId, source.Token));
        _mockProductRepository.Verify(
            x => x.ListByIdsAsync(It.IsAny<IReadOnlyCollection<int>>(), source.Token));
        _mockEligibilityService.Verify(x => x.ListEligibleOffersAsync(ProductId, 5, AsOf, source.Token));
    }

    private Task<SalesOrderQuoteModel> PriceAsync(params SalesOrderQuoteLineRequestModel[] lines) =>
        _sut.PriceAsync(CustomerId, lines, AsOf, TestContext.Current.CancellationToken);

    private async Task<List<ValidationFailure>> FailAsync(params SalesOrderQuoteLineRequestModel[] lines)
    {
        var act = () => PriceAsync(lines);

        return [.. (await act.Should().ThrowAsync<ValidationException>()).Which.Errors];
    }

    private async Task AssertCannotBeOrderedAsync()
    {
        var errors = await FailAsync(Line(ProductId, 1));

        errors.Should().ContainSingle().Which.ErrorCode.Should().Be("Rule-10");
        errors[0].ErrorMessage.Should().Contain("782").And.Contain("Mountain-200 Black, 38");
    }

    private void AddProduct(
        int productId = ProductId,
        decimal listPrice = ListPrice,
        bool finishedGood = true,
        DateTime sellStartDate = default,
        DateTime? sellEndDate = null,
        DateTime? discontinuedDate = null) =>
        _products.Add(new Product
        {
            ProductId = productId,
            Name = "Mountain-200 Black, 38",
            ListPrice = listPrice,
            FinishedGoodsFlag = finishedGood,
            SellStartDate = sellStartDate,
            SellEndDate = sellEndDate,
            DiscontinuedDate = discontinuedDate
        });

    private void SetupIndividual() =>
        SetupCustomer(new CustomerEntity { CustomerId = CustomerId, PersonId = 13531 });

    private void SetupStore() =>
        SetupCustomer(new CustomerEntity { CustomerId = CustomerId, PersonId = 291, StoreId = 292 });

    private void SetupCustomer(CustomerEntity customer) =>
        _mockCustomerRepository
            .Setup(x => x.GetByIdAsync(CustomerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(customer);

    private void SetupOffers(params EligibleOfferModel[] offers) =>
        _mockEligibilityService
            .Setup(x => x.ListEligibleOffersAsync(
                It.IsAny<int>(), It.IsAny<int>(), AsOf, It.IsAny<CancellationToken>()))
            .ReturnsAsync(offers);

    private void SetupOffers(int productId, int quantity, params EligibleOfferModel[] offers) =>
        _mockEligibilityService
            .Setup(x => x.ListEligibleOffersAsync(productId, quantity, AsOf, It.IsAny<CancellationToken>()))
            .ReturnsAsync(offers);

    private static EligibleOfferModel NoDiscount() => Offer(1, 0m, "No Discount", "No Discount");

    private static EligibleOfferModel Offer(int id, decimal discount, string category, string? description = null) =>
        new()
        {
            SpecialOfferId = id,
            DiscountPct = discount,
            Category = category,
            Description = description ?? $"Offer {id}"
        };

    private static SalesOrderQuoteLineRequestModel Line(int productId, int quantity) =>
        new() { ProductId = productId, Quantity = quantity };
}
