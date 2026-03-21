using AdventureWorks.Application.PersistenceContracts.Repositories;
using AdventureWorks.Common.Attributes;
using AdventureWorks.Domain.Entities.HumanResources;
using AdventureWorks.Domain.Entities.Person;
using AdventureWorks.Infrastructure.Persistence.Repositories;
using NetTopologySuite.Geometries;

namespace AdventureWorks.UnitTests.Persistence.Repositories;

[ExcludeFromCodeCoverage]
public sealed class AddressRepositoryTests : PersistenceUnitTestBase
{
    private readonly AddressRepository _sut;

    public AddressRepositoryTests()
    {
        _sut = new AddressRepository(DbContext);

        DbContext.Addresses.Add(
            new AddressEntity
            {
                AddressId = 395,
                AddressLine1 = "1234 Colorado Ave",
                AddressLine2 = "Unit 302A",
                City = "Phoenix",
                StateProvinceId = 39,
                Rowguid = new Guid("19c5db67-b8ef-4b80-98a9-a2aa962de4e2"),
                PostalCode = "88751",
                SpatialLocation = new Point(-112.074, 33.4484) { SRID = 4326 },
                ModifiedDate = new DateTime(2011, 11, 11),
                StateProvince = new StateProvinceEntity
                {
                    StateProvinceId = 39, 
                    Name = "Arizona", 
                    CountryRegionCode = "US",
                    CountryRegion = new CountryRegionEntity
                    {
                        CountryRegionCode = "US",
                        Name = "United States of America",
                        ModifiedDate = new DateTime(2011, 11, 11)
                    }
                }
            }
        );

        DbContext.SaveChanges();
    }

    [Fact]
    public void Type_has_correct_structure()
    {
        using (new AssertionScope())
        {
            typeof(AddressRepository)
                .Should().Implement<IAddressRepository>();

            typeof(AddressRepository)
                .IsDefined(typeof(ServiceLifetimeScopedAttribute), false)
                .Should().BeTrue();
        }
    }

    [Theory]
    [InlineData(395)]
    public async Task GetAddressByIdAsync_succeeds_Async(int addressId)
    {
        var result = await _sut.GetAddressByIdAsync(addressId);

        using (new AssertionScope())
        {
            result!.Should().NotBeNull();

            result.AddressId.Should().Be(395);

            result.StateProvince.Should().NotBeNull();

            result.StateProvince.CountryRegion.Should().NotBeNull();
        }
    }

    [Theory]
    [InlineData(395)]
    public async Task GetByIdAsync_succeeds_Async(int addressId)
    {
        var result = await _sut.GetByIdAsync(addressId, cancellationToken: TestContext.Current.CancellationToken);

        using (new AssertionScope())
        {
            result!.Should().NotBeNull();

            result.AddressId.Should().Be(395);

            result.StateProvince.Should().NotBeNull();

            result.StateProvince.CountryRegion.Should().NotBeNull();
        }
    }

    [Theory]
    [InlineData(nameof(AddressEntity.AddressLine1), "99 New Street")]
    [InlineData(nameof(AddressEntity.City), "Tucson")]
    [InlineData(nameof(AddressEntity.StateProvinceId), 40)]
    [InlineData(nameof(AddressEntity.PostalCode), "85701")]
    public async Task UpdateAsync_clears_the_location_when_the_address_moves_Async(string property, object value)
    {
        var result = await UpdateAddressAsync(property, value);

        result.SpatialLocation.Should().BeNull();
    }

    [Theory]
    [InlineData(nameof(AddressEntity.AddressLine2), "Suite 9")]
    [InlineData(nameof(AddressEntity.City), "Phoenix")]
    public async Task UpdateAsync_keeps_the_location_when_the_address_does_not_move_Async(string property, object value)
    {
        var result = await UpdateAddressAsync(property, value);

        result.SpatialLocation.Should().NotBeNull();
    }

    [Fact]
    public async Task UpdateAsync_throws_when_the_entity_is_null_Async()
    {
        var act = () => _sut.UpdateAsync(null!, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("entity");
    }

    /// <summary>
    /// Sets one property the way the update handlers do, saves, and reads the address back.
    /// </summary>
    private async Task<AddressEntity> UpdateAddressAsync(string property, object value)
    {
        var address = await _sut.GetByIdAsync(395, TestContext.Current.CancellationToken);
        typeof(AddressEntity).GetProperty(property)!.SetValue(address, value);

        await _sut.UpdateAsync(address!, TestContext.Current.CancellationToken);
        DbContext.ChangeTracker.Clear();

        return (await _sut.GetByIdAsync(395, TestContext.Current.CancellationToken))!;
    }

    [Theory]
    [InlineData(395, true)]
    [InlineData(396, false)]
    [InlineData(397, false)]
    public async Task BelongsToEmployeeAsync_is_true_only_for_an_employee_link_Async(int addressId, bool expected)
    {
        DbContext.Employees.Add(new EmployeeEntity
        {
            BusinessEntityId = 10,
            NationalIdnumber = "295847284",
            LoginId = "adventure-works\\ken0",
            JobTitle = "Engineer",
            MaritalStatus = "S",
            Gender = "M",
            CurrentFlag = false
        });
        DbContext.BusinessEntityAddresses.AddRange(
            new BusinessEntityAddressEntity { BusinessEntityId = 10, AddressId = 395, AddressTypeId = 2 },
            new BusinessEntityAddressEntity { BusinessEntityId = 292, AddressId = 396, AddressTypeId = 3 });
        await DbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _sut.BelongsToEmployeeAsync(addressId, TestContext.Current.CancellationToken);

        result.Should().Be(expected);
    }
}
