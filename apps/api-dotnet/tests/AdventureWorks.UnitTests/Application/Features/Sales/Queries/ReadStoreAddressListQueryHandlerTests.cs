using AdventureWorks.Application.Features.Sales.Profiles;
using AdventureWorks.Application.Features.Sales.Queries;
using AdventureWorks.Application.PersistenceContracts.Repositories.Person;
using AdventureWorks.Application.PersistenceContracts.Repositories.Sales;
using AdventureWorks.Domain.Entities.Person;
using AdventureWorks.UnitTests.Setup.Fixtures;
using NetTopologySuite.Geometries;

namespace AdventureWorks.UnitTests.Application.Features.Sales.Queries;

[ExcludeFromCodeCoverage]
public sealed class ReadStoreAddressListQueryHandlerTests : UnitTestBase
{
    private readonly IMapper _mapper;
    private readonly Mock<IBusinessEntityAddressRepository> _mockBusinessEntityAddressRepository = new();
    private readonly Mock<IStoreRepository> _mockStoreRepository = new();
    private ReadStoreAddressListQueryHandler _sut;

    public ReadStoreAddressListQueryHandlerTests()
    {
        _mapper = SharedMapper;

        _mockStoreRepository.Setup(x => x.ExistsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _sut = new ReadStoreAddressListQueryHandler(_mapper, _mockBusinessEntityAddressRepository.Object, _mockStoreRepository.Object);
    }

    [Fact]
    public void Constructor_throws_correct_exceptions()
    {
        using (new AssertionScope())
        {
            _ = ((Action)(() => _sut = new ReadStoreAddressListQueryHandler(
                    null!,
                    _mockBusinessEntityAddressRepository.Object,
                    _mockStoreRepository.Object)))
                .Should().Throw<ArgumentNullException>("because we expect a null argument exception.")
                .And.ParamName.Should().Be("mapper");

            _ = ((Action)(() => _sut = new ReadStoreAddressListQueryHandler(
                    _mapper,
                    null!,
                    _mockStoreRepository.Object)))
                .Should().Throw<ArgumentNullException>("because we expect a null argument exception.")
                .And.ParamName.Should().Be("businessEntityAddressRepository");

            _ = ((Action)(() => _sut = new ReadStoreAddressListQueryHandler(
                    _mapper,
                    _mockBusinessEntityAddressRepository.Object,
                    null!)))
                .Should().Throw<ArgumentNullException>("because we expect a null argument exception.")
                .And.ParamName.Should().Be("storeRepository");
        }
    }

    [Fact]
    public async Task Handle_throws_ArgumentNullException_when_request_is_nullAsync()
    {
        var act = async () => await _sut.Handle(null!, CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentNullException>()
            .WithParameterName("request");
    }

    [Fact]
    public async Task Handle_throws_KeyNotFoundException_when_store_does_not_existAsync()
    {
        _mockStoreRepository.Setup(x => x.ExistsAsync(9999, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var act = async () => await _sut.Handle(new ReadStoreAddressListQuery { StoreId = 9999 }, CancellationToken.None);

        await act.Should().ThrowAsync<KeyNotFoundException>().WithMessage("Store with ID 9999 not found.");
        _mockBusinessEntityAddressRepository.Verify(
            x => x.GetAddressesByStoreIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_maps_coordinates_from_the_location_and_nulls_without_oneAsync()
    {
        const int storeId = 2534;
        var addresses = SalesDomainFixtures.GetMockStores().First(x => x.BusinessEntityId == storeId)
            .StoreBusinessEntity.BusinessEntityAddresses.ToList();
        addresses[0].Address.SpatialLocation = new Point(-104.8319, 39.7294) { SRID = 4326 };
        _mockBusinessEntityAddressRepository.Setup(x => x.GetAddressesByStoreIdAsync(storeId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(addresses);

        var result = await _sut.Handle(new ReadStoreAddressListQuery { StoreId = storeId }, CancellationToken.None);

        using (new AssertionScope())
        {
            result[0].Latitude.Should().Be(39.7294);
            result[0].Longitude.Should().Be(-104.8319);
            result[1].Latitude.Should().BeNull();
            result[1].Longitude.Should().BeNull();
        }
    }

    [Fact]
    public async Task Handle_returns_address_list_for_store_with_addressesAsync()
    {
        const int storeId = 2534;

        var entity = SalesDomainFixtures.GetMockStores().First(x => x.BusinessEntityId == storeId);
        var addresses = entity.StoreBusinessEntity.BusinessEntityAddresses.ToList();

        _mockBusinessEntityAddressRepository.Setup(x => x.GetAddressesByStoreIdAsync(storeId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(addresses);

        var result = await _sut.Handle(new ReadStoreAddressListQuery { StoreId = storeId }, CancellationToken.None);

        using (new AssertionScope())
        {
            result.Should().NotBeNull();
            result.Should().HaveCount(2);

            // Field-level assertions exercise the full nested-navigation chain in
            // BusinessEntityAddressEntityToStoreAddressModelProfile so a regression in
            // any flatten step (Address.*, Address.StateProvince.*, Address.StateProvince.CountryRegion.*)
            // fails this test instead of slipping through a count-only assertion.
            var first = result[0];
            first.StoreId.Should().Be(storeId);
            first.AddressTypeId.Should().Be(1);
            first.AddressTypeName.Should().Be("Home");
            first.AddressLine1.Should().Be("1234 Broadway Ave");
            first.City.Should().Be("Aurora");
            first.PostalCode.Should().Be("80015");
            first.StateProvinceName.Should().Be("Colorado");
            first.CountryRegionCode.Should().Be("US");
            first.CountryRegionName.Should().Be("United States of America");
        }
    }

    [Fact]
    public async Task Handle_returns_empty_list_when_store_has_no_addressesAsync()
    {
        _mockBusinessEntityAddressRepository.Setup(x => x.GetAddressesByStoreIdAsync(1111, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<BusinessEntityAddressEntity>());

        var result = await _sut.Handle(new ReadStoreAddressListQuery { StoreId = 1111 }, CancellationToken.None);

        using (new AssertionScope())
        {
            result.Should().NotBeNull();
            result.Should().BeEmpty();
        }
    }
}
