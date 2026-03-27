using AdventureWorks.Application.Features.Sales.Profiles;
using AdventureWorks.Application.Features.Sales.Services;
using AdventureWorks.Connections;
using AdventureWorks.Infrastructure.Persistence.DbContexts;
using AdventureWorks.Infrastructure.Persistence.Repositories;
using AdventureWorks.Infrastructure.Persistence.Repositories.Production;
using AdventureWorks.Infrastructure.Persistence.Repositories.Sales;
using AdventureWorks.Models.Features.Sales;
using AutoMapper;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using System.Globalization;

namespace AdventureWorks.IntegrationTests.Persistence;

/// <summary>
/// Prices the AdventureWorks sample data through the real repositories, which shows that the queries
/// translate to SQL Server. Only reads.
/// </summary>
/// <remarks>
/// The date is fixed, because a copy of the database may not have the script that extends the
/// "No Discount" offer.
/// </remarks>
[ExcludeFromCodeCoverage]
public sealed class SalesOrderQuoteSqlTests
{
    private const string SkipReason = "ConnectionStrings:AdventureWorks_Integration is not set.";
    private const int IndividualId = 11000;
    private const int StoreId = 29484;
    private const int StoreWithoutPersonId = 1;
    private const int BikeId = 782;
    private const int EndedProductId = 709;
    private const int NoDiscountOfferId = 1;
    private const int VolumeElevenToFourteenOfferId = 2;

    private static readonly DateOnly AsOf = new(2013, 6, 15);

    private static readonly string? ConnectionString = new ConfigurationBuilder()
        .AddUserSecrets(typeof(SalesOrderQuoteSqlTests).Assembly, optional: true)
        .AddEnvironmentVariables()
        .Build()
        .GetConnectionString(ConnectionNames.AdventureWorks_Integration);

    public static bool IsConfigured => !string.IsNullOrWhiteSpace(ConnectionString);

    [Fact(Skip = SkipReason, SkipUnless = nameof(IsConfigured))]
    public async Task PriceAsync_charges_an_individual_the_list_price()
    {
        var result = await PriceAsync(IndividualId, BikeId, 1);

        result.Lines.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new { UnitPrice = 2294.99m, SpecialOfferId = NoDiscountOfferId });
    }

    [Theory(Skip = SkipReason, SkipUnless = nameof(IsConfigured))]
    [InlineData(1, NoDiscountOfferId, "1376.994")]
    [InlineData(12, VolumeElevenToFourteenOfferId, "16193.44944")]
    public async Task PriceAsync_charges_a_store_the_dealer_price_less_its_volume_discount(
        int quantity, int offerId, string lineTotal)
    {
        var result = await PriceAsync(StoreId, BikeId, quantity);

        result.Lines.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            UnitPrice = 1376.994m,
            SpecialOfferId = offerId,
            LineTotal = decimal.Parse(lineTotal, CultureInfo.InvariantCulture)
        });
    }

    [Theory(Skip = SkipReason, SkipUnless = nameof(IsConfigured))]
    [InlineData(StoreWithoutPersonId, BikeId, "Rule-08")]
    [InlineData(IndividualId, EndedProductId, "Rule-10")]
    public async Task PriceAsync_rejects_what_cannot_be_ordered(int customerId, int productId, string errorCode)
    {
        var act = () => PriceAsync(customerId, productId, 1);

        (await act.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().ContainSingle().Which.ErrorCode.Should().Be(errorCode);
    }

    private static async Task<SalesOrderQuoteModel> PriceAsync(int customerId, int productId, int quantity)
    {
        await using var context = new AdventureWorksDbContext(
            new DbContextOptionsBuilder<AdventureWorksDbContext>()
                .UseSqlServer(ConnectionString, sqlOptions => sqlOptions.UseNetTopologySuite())
                .Options);

        var mapper = new MapperConfiguration(
            c => c.AddProfile<SpecialOfferEntityToEligibleOfferModelProfile>(), NullLoggerFactory.Instance)
            .CreateMapper();
        var products = new ProductRepository(context);
        var pricing = new OrderPricingService(
            new CustomerRepository(context),
            products,
            new SpecialOfferEligibilityService(mapper, new SpecialOfferRepository(context), products));

        return await pricing.PriceAsync(
            customerId,
            [new SalesOrderQuoteLineRequestModel { ProductId = productId, Quantity = quantity }],
            AsOf,
            TestContext.Current.CancellationToken);
    }
}
