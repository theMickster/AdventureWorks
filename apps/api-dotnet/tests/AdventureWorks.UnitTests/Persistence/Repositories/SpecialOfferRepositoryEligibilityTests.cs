using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace AdventureWorks.UnitTests.Persistence.Repositories;

[ExcludeFromCodeCoverage]
public sealed class SpecialOfferRepositoryEligibilityTests : PersistenceUnitTestBase
{
    private const int ProductId = 707;
    private const int OtherProductId = 708;

    private static readonly DateOnly InsideDates = new(2013, 6, 15);

    private readonly SpecialOfferRepository _sut;

    public SpecialOfferRepositoryEligibilityTests()
    {
        _sut = new SpecialOfferRepository(DbContext);
    }

    [Theory]
    [InlineData(10, false)]
    [InlineData(11, true)]
    [InlineData(14, true)]
    [InlineData(15, false)]
    public async Task ListEligibleAsync_includes_both_ends_of_the_quantity_range(int quantity, bool applies)
    {
        AddOffer(1, minQty: 11, maxQty: 14);

        var result = await ListAsync(quantity, InsideDates);

        result.Should().HaveCount(applies ? 1 : 0);
    }

    [Theory]
    [InlineData(60, false)]
    [InlineData(61, true)]
    [InlineData(int.MaxValue, true)]
    public async Task ListEligibleAsync_treats_a_null_maximum_as_no_limit(int quantity, bool applies)
    {
        AddOffer(1, minQty: 61, maxQty: null);

        var result = await ListAsync(quantity, InsideDates);

        result.Should().HaveCount(applies ? 1 : 0);
    }

    [Theory]
    [InlineData("2013-05-29", false)]
    [InlineData("2013-05-30", true)]
    [InlineData("2013-06-29", true)]
    [InlineData("2013-06-30", false)]
    public async Task ListEligibleAsync_includes_the_first_and_last_day(string asOf, bool applies)
    {
        AddOffer(1, start: new DateTime(2013, 5, 30), end: new DateTime(2013, 6, 29));

        var result = await ListAsync(1, DateOnly.Parse(asOf, CultureInfo.InvariantCulture));

        result.Should().HaveCount(applies ? 1 : 0);
    }

    [Theory]
    [InlineData("2013-05-30")]
    [InlineData("2013-06-29")]
    public async Task ListEligibleAsync_counts_a_date_with_a_time_part_as_the_whole_day(string asOf)
    {
        AddOffer(1, start: new DateTime(2013, 5, 30, 12, 0, 0), end: new DateTime(2013, 6, 29, 12, 0, 0));

        var result = await ListAsync(1, DateOnly.Parse(asOf, CultureInfo.InvariantCulture));

        result.Should().ContainSingle();
    }

    [Fact]
    public async Task ListEligibleAsync_accepts_the_latest_date()
    {
        AddOffer(1, end: DateTime.MaxValue);

        var result = await ListAsync(1, DateOnly.MaxValue);

        result.Should().ContainSingle();
    }

    [Fact]
    public async Task ListEligibleAsync_returns_only_offers_assigned_to_the_product()
    {
        AddOffer(1);
        AddOffer(2, productId: OtherProductId);
        AddOffer(3, productId: null);

        var result = await ListAsync(1, InsideDates);

        result.Select(x => x.SpecialOfferId).Should().Equal(1);
    }

    [Fact]
    public async Task ListEligibleAsync_sorts_by_discount_highest_first_then_by_offer_id()
    {
        AddOffer(3, discount: 0.02m);
        AddOffer(1, discount: 0m);
        AddOffer(4, discount: 0.15m);
        AddOffer(2, discount: 0.02m);

        var result = await ListAsync(1, InsideDates);

        result.Select(x => x.SpecialOfferId).Should().Equal(4, 2, 3, 1);
    }

    [Fact]
    public async Task ListEligibleAsync_uses_no_tracking()
    {
        AddOffer(1);

        var result = await ListAsync(1, InsideDates);

        DbContext.Entry(result[0]).State.Should().Be(EntityState.Detached);
    }

    private Task<IReadOnlyList<SpecialOffer>> ListAsync(int quantity, DateOnly asOf) =>
        _sut.ListEligibleAsync(ProductId, quantity, asOf, TestContext.Current.CancellationToken);

    private void AddOffer(
        int id,
        decimal discount = 0.10m,
        int minQty = 0,
        int? maxQty = null,
        DateTime? start = null,
        DateTime? end = null,
        int? productId = ProductId)
    {
        DbContext.Set<SpecialOffer>().Add(new SpecialOffer
        {
            SpecialOfferId = id,
            Description = $"Offer {id}",
            DiscountPct = discount,
            Type = "Volume Discount",
            Category = "Reseller",
            StartDate = start ?? new DateTime(2011, 5, 31),
            EndDate = end ?? new DateTime(2014, 5, 30),
            MinQty = minQty,
            MaxQty = maxQty
        });

        if (productId is not null)
        {
            DbContext.Set<SpecialOfferProduct>()
                .Add(new SpecialOfferProduct { SpecialOfferId = id, ProductId = productId.Value });
        }

        DbContext.SaveChanges();
        DbContext.ChangeTracker.Clear();
    }
}
