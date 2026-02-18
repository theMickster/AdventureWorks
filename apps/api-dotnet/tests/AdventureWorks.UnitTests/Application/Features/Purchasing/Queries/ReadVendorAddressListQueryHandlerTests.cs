using AdventureWorks.Application.Features.Purchasing.Queries;
using AdventureWorks.Application.PersistenceContracts.Repositories.Purchasing;
using AdventureWorks.Models.Features.Purchasing;

namespace AdventureWorks.UnitTests.Application.Features.Purchasing.Queries;

public sealed class ReadVendorAddressListQueryHandlerTests
{
    private readonly Mock<IVendorRepository> _mockVendorRepository = new();
    private readonly ReadVendorAddressListQueryHandler _sut;

    public ReadVendorAddressListQueryHandlerTests()
    {
        _sut = new ReadVendorAddressListQueryHandler(_mockVendorRepository.Object);
    }

    [Fact]
    public async Task Handle_returns_the_addresses_of_an_existing_vendor()
    {
        IReadOnlyList<VendorAddressModel> addresses = [new VendorAddressModel { Id = 10 }];
        _mockVendorRepository.Setup(x => x.ExistsAsync(1492, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockVendorRepository.Setup(x => x.GetVendorAddressesAsync(1492, It.IsAny<CancellationToken>()))
            .ReturnsAsync(addresses);

        var result = await _sut.Handle(new ReadVendorAddressListQuery { VendorId = 1492 }, CancellationToken.None);

        result.Should().BeSameAs(addresses);
    }

    [Fact]
    public async Task Handle_throws_KeyNotFoundException_without_loading_addresses_when_vendor_does_not_exist()
    {
        var act = async () => await _sut.Handle(new ReadVendorAddressListQuery { VendorId = 9999999 }, CancellationToken.None);

        await act.Should().ThrowAsync<KeyNotFoundException>().WithMessage("Vendor 9999999 was not found.");
        _mockVendorRepository.Verify(x => x.ExistsAsync(9999999, It.IsAny<CancellationToken>()), Times.Once);
        _mockVendorRepository.VerifyNoOtherCalls();
    }
}
