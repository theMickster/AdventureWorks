using AdventureWorks.Domain.Entities.Person;
using AdventureWorks.SalesOrderSaga.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AdventureWorks.SalesOrderSaga.UnitTests.Persistence;

public sealed class SalesOrderSagaDbContextTests
{
    // The InMemory provider maps spatial types by itself, so build the model for SQL Server.
    [Fact]
    public void Model_builds_for_sql_server_without_the_address_location()
    {
        var options = new DbContextOptionsBuilder<SalesOrderSagaDbContext>()
            .UseSqlServer("Server=(local);Database=AdventureWorks_Default;")
            .Options;
        using var context = new SalesOrderSagaDbContext(options);

        var address = context.Model.FindEntityType(typeof(AddressEntity));

        Assert.Null(address!.FindProperty(nameof(AddressEntity.SpatialLocation)));
    }
}
