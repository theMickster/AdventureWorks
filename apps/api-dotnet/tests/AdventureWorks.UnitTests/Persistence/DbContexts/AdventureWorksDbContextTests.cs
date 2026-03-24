using AdventureWorks.Domain.Entities.Person;
using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Domain.Entities.Sales;
using Microsoft.EntityFrameworkCore;

namespace AdventureWorks.UnitTests.Persistence.DbContexts;

[ExcludeFromCodeCoverage]
public sealed class AdventureWorksDbContextTests : PersistenceUnitTestBase
{
    [Fact]
    public void PersonCreditCards_DbSet_is_resolvable_from_context()
    {
        DbContext.PersonCreditCards.Should().NotBeNull();
    }

    [Fact]
    public async Task PersonCreditCards_DbSet_round_trips_entityAsync()
    {
        var entity = new PersonCreditCard
        {
            BusinessEntityId = 1,
            CreditCardId = 100,
            ModifiedDate = StandardModifiedDate
        };

        DbContext.PersonCreditCards.Add(entity);
        await DbContext.SaveChangesAsync(cancellationToken: TestContext.Current.CancellationToken);

        var fetched = await DbContext.PersonCreditCards
            .AsNoTracking()
            .SingleOrDefaultAsync(x =>
                x.BusinessEntityId == 1 && x.CreditCardId == 100, cancellationToken: TestContext.Current.CancellationToken);

        fetched.Should().NotBeNull();
        fetched!.ModifiedDate.Should().Be(StandardModifiedDate);
    }

    // A shadow property is a column EF invented. SQL Server has no such column, and InMemory cannot tell.
    [Theory]
    [InlineData(typeof(CurrencyRate))]
    [InlineData(typeof(SalesTaxRateEntity))]
    [InlineData(typeof(SalesOrderHeaderSalesReason))]
    [InlineData(typeof(ProductModelProductDescriptionCulture))]
    public void Model_maps_no_shadow_properties(Type entityType)
    {
        var shadowProperties = DbContext.Model.FindEntityType(entityType)!
            .GetProperties()
            .Where(x => x.IsShadowProperty())
            .Select(x => x.Name);

        shadowProperties.Should().BeEmpty();
    }
}
