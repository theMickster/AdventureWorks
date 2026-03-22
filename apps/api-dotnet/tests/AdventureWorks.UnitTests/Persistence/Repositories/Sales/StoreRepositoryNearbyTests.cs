using AdventureWorks.Common.Constants;
using AdventureWorks.Common.Filtering;
using AdventureWorks.Domain.Entities.Person;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Infrastructure.Persistence.Repositories.Sales;
using AdventureWorks.Models.Features.Sales;
using NetTopologySuite.Geometries;

namespace AdventureWorks.UnitTests.Persistence.Repositories.Sales;

/// <summary>
/// Order, paging and mapping of the nearby store search. InMemory measures in degrees, so the radius is
/// tested on SQL Server by <c>StoreRepositoryNearbySqlTests</c> in the integration test project.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class StoreRepositoryNearbyTests : PersistenceUnitTestBase
{
    private const double Latitude = 47;
    private const double Longitude = -122;
    private const int ShippingAddressTypeId = 5;
    private const int StateProvinceId = 79;

    private readonly StoreRepository _sut;

    public StoreRepositoryNearbyTests()
    {
        _sut = new StoreRepository(DbContext);

        DbContext.CountryRegions.Add(new CountryRegionEntity { CountryRegionCode = "US", Name = "United States" });
        DbContext.StateProvinces.Add(new StateProvinceEntity
        {
            StateProvinceId = StateProvinceId,
            StateProvinceCode = "WA",
            Name = "Washington",
            CountryRegionCode = "US"
        });

        AddStore(30, LocationAt(2));
        AddStore(20, LocationAt(1));
        AddStore(10, LocationAt(1));
        DbContext.SaveChanges();
    }

    [Fact]
    public async Task SearchNearbyStoresAsync_sorts_by_distance_then_store_id()
    {
        var (results, totalCount) = await SearchAsync();

        totalCount.Should().Be(3);
        results.Select(x => x.StoreId).Should().Equal(10, 20, 30);
    }

    [Fact]
    public async Task SearchNearbyStoresAsync_returns_the_requested_page_and_the_full_total()
    {
        var (results, totalCount) = await SearchAsync(pageNumber: 2, pageSize: 2);

        totalCount.Should().Be(3);
        results.Should().ContainSingle().Which.StoreId.Should().Be(30);
    }

    [Fact]
    public async Task SearchNearbyStoresAsync_maps_the_store_address_and_coordinates()
    {
        var (results, _) = await SearchAsync(pageSize: 1);

        results.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new NearbyStoreModel
            {
                StoreId = 10,
                Name = "Store 10",
                AddressLine1 = "10 Main Street",
                AddressLine2 = "Suite 10",
                City = "Seattle",
                StateProvinceCode = "WA",
                StateProvinceName = "Washington",
                CountryRegionCode = "US",
                CountryRegionName = "United States",
                PostalCode = "98101",
                Latitude = Latitude + 1,
                Longitude = Longitude
            },
            options => options.Excluding(x => x.DistanceKm));
    }

    [Fact]
    public async Task SearchNearbyStoresAsync_ignores_other_address_types_and_addresses_without_a_location()
    {
        AddAddress(30, 31, ShippingAddressTypeId, LocationAt(0));
        AddStore(40, location: null);
        await DbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        var (results, totalCount) = await SearchAsync();

        totalCount.Should().Be(3);
        results.Select(x => x.StoreId).Should().Equal(10, 20, 30);
    }

    [Fact]
    public async Task SearchNearbyStoresAsync_throws_when_the_parameters_are_null()
    {
        var act = () => _sut.SearchNearbyStoresAsync(null!, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("parameters");
    }

    private Task<(IReadOnlyList<NearbyStoreModel> Results, int TotalCount)> SearchAsync(
        int pageNumber = 1, int pageSize = 10) =>
        _sut.SearchNearbyStoresAsync(
            new NearbyStoreParameter
            {
                Latitude = Latitude,
                Longitude = Longitude,
                PageNumber = pageNumber,
                PageSize = pageSize
            },
            TestContext.Current.CancellationToken);

    private static Point LocationAt(double degreesNorth) => new(Longitude, Latitude + degreesNorth) { SRID = 4326 };

    private void AddStore(int id, Point? location)
    {
        DbContext.BusinessEntities.Add(new BusinessEntity { BusinessEntityId = id });
        DbContext.Stores.Add(new StoreEntity { BusinessEntityId = id, Name = $"Store {id}" });
        AddAddress(id, id, AddressTypeConstants.MainOffice, location);
    }

    private void AddAddress(int storeId, int addressId, int addressTypeId, Point? location)
    {
        DbContext.Addresses.Add(new AddressEntity
        {
            AddressId = addressId,
            AddressLine1 = $"{addressId} Main Street",
            AddressLine2 = $"Suite {addressId}",
            City = "Seattle",
            StateProvinceId = StateProvinceId,
            PostalCode = "98101",
            SpatialLocation = location!
        });
        DbContext.BusinessEntityAddresses.Add(new BusinessEntityAddressEntity
        {
            BusinessEntityId = storeId,
            AddressId = addressId,
            AddressTypeId = addressTypeId
        });
    }
}
