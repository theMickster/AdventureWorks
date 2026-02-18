using AdventureWorks.Application.Features.Purchasing.Queries;
using AdventureWorks.Application.PersistenceContracts.Repositories.Purchasing;
using AdventureWorks.Models.Features.Purchasing;

namespace AdventureWorks.UnitTests.Application.Features.Purchasing.Queries;

public sealed class ReadVendorContactListQueryHandlerTests
{
    private readonly Mock<IVendorRepository> _mockVendorRepository = new();
    private readonly ReadVendorContactListQueryHandler _sut;

    public ReadVendorContactListQueryHandlerTests()
    {
        _sut = new ReadVendorContactListQueryHandler(_mockVendorRepository.Object);
    }

    [Fact]
    public async Task Handle_returns_the_contacts_of_an_existing_vendor()
    {
        IReadOnlyList<VendorContactModel> contacts = [new VendorContactModel { Id = 10 }];
        _mockVendorRepository.Setup(x => x.ExistsAsync(1492, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockVendorRepository.Setup(x => x.GetVendorContactsAsync(1492, It.IsAny<CancellationToken>()))
            .ReturnsAsync(contacts);

        var result = await _sut.Handle(new ReadVendorContactListQuery { VendorId = 1492 }, CancellationToken.None);

        result.Should().BeSameAs(contacts);
    }

    [Fact]
    public async Task Handle_throws_KeyNotFoundException_without_loading_contacts_when_vendor_does_not_exist()
    {
        var act = async () => await _sut.Handle(new ReadVendorContactListQuery { VendorId = 9999999 }, CancellationToken.None);

        await act.Should().ThrowAsync<KeyNotFoundException>().WithMessage("Vendor 9999999 was not found.");
        _mockVendorRepository.Verify(x => x.ExistsAsync(9999999, It.IsAny<CancellationToken>()), Times.Once);
        _mockVendorRepository.VerifyNoOtherCalls();
    }
}
