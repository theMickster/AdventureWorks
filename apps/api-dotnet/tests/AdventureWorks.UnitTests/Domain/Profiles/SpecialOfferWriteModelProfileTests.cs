using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Models.Features.Sales;

namespace AdventureWorks.UnitTests.Domain.Profiles;

[ExcludeFromCodeCoverage]
public sealed class SpecialOfferWriteModelProfileTests : UnitTestBase
{
    [Fact]
    public void Map_create_model_leaves_the_id_and_audit_fields_unset()
    {
        var model = new SpecialOfferCreateModel
        {
            Description = "Spring Sale",
            DiscountPct = 0.125m,
            Type = "Seasonal Discount",
            Category = "Customer",
            StartDate = new DateTime(2027, 3, 1),
            EndDate = new DateTime(2027, 3, 31),
            MinQty = 2,
            MaxQty = 10
        };

        var result = SharedMapper.Map<SpecialOffer>(model);

        result.Should().BeEquivalentTo(model);
        result.SpecialOfferId.Should().Be(0);
        result.Rowguid.Should().BeEmpty();
        result.ModifiedDate.Should().Be(default);
    }

    [Fact]
    public void Map_update_model_keeps_the_audit_fields_of_the_current_offer()
    {
        var rowguid = Guid.NewGuid();
        var current = new SpecialOffer { SpecialOfferId = 5, Rowguid = rowguid, MaxQty = 10 };
        var model = new SpecialOfferUpdateModel
        {
            Id = 5,
            Description = "Autumn Sale",
            DiscountPct = 0.2m,
            Type = "Seasonal Discount",
            Category = "Reseller",
            StartDate = new DateTime(2027, 9, 1),
            EndDate = new DateTime(2027, 9, 30),
            MinQty = 3,
            MaxQty = null
        };

        SharedMapper.Map(model, current);

        current.Should().BeEquivalentTo(model, options => options.Excluding(x => x.Id));
        current.SpecialOfferId.Should().Be(5);
        current.Rowguid.Should().Be(rowguid);
    }

    [Fact]
    public void Map_create_model_keeps_only_the_day_of_each_offer_date()
    {
        var model = new SpecialOfferCreateModel
        {
            Description = "Spring Sale",
            Type = "Seasonal Discount",
            Category = "Customer",
            StartDate = EndOfDay(2027, 3, 1),
            EndDate = EndOfDay(2027, 3, 31)
        };

        var result = SharedMapper.Map<SpecialOffer>(model);

        result.StartDate.Should().Be(new DateTime(2027, 3, 1));
        result.EndDate.Should().Be(new DateTime(2027, 3, 31));
    }

    [Fact]
    public void Map_update_model_keeps_only_the_day_of_each_offer_date()
    {
        var model = new SpecialOfferUpdateModel
        {
            Id = 5,
            Description = "Autumn Sale",
            Type = "Seasonal Discount",
            Category = "Reseller",
            StartDate = EndOfDay(2027, 9, 1),
            EndDate = EndOfDay(2027, 9, 30)
        };

        var result = SharedMapper.Map<SpecialOffer>(model);

        result.StartDate.Should().Be(new DateTime(2027, 9, 1));
        result.EndDate.Should().Be(new DateTime(2027, 9, 30));
    }

    private static DateTime EndOfDay(int year, int month, int day) =>
        new DateTime(year, month, day).AddDays(1).AddTicks(-1);
}
