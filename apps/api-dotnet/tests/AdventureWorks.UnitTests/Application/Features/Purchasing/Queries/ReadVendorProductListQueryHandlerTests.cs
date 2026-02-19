using AdventureWorks.Application.Features.Purchasing.Queries;
using AdventureWorks.Application.PersistenceContracts.Repositories.Purchasing;
using AdventureWorks.Common.Filtering;
using AdventureWorks.Models.Features.Purchasing;

namespace AdventureWorks.UnitTests.Application.Features.Purchasing.Queries;

public sealed class ReadVendorProductListQueryHandlerTests
{
    private readonly Mock<IVendorRepository> _mockVendorRepository = new();
    private readonly ReadVendorProductListQueryHandler _sut;

    public ReadVendorProductListQueryHandlerTests()
    {
        _sut = new ReadVendorProductListQueryHandler(_mockVendorRepository.Object);
    }

    [Fact]
    public async Task Handle_returns_the_products_of_an_existing_vendor_with_paging_values()
    {
        var parameters = new VendorProductParameter { PageNumber = 2, PageSize = 5 };
        IReadOnlyList<VendorProductModel> products = [new VendorProductModel { ProductId = 319 }];
        _mockVendorRepository.Setup(x => x.ExistsAsync(1578, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockVendorRepository.Setup(x => x.GetVendorProductsAsync(1578, parameters, It.IsAny<CancellationToken>()))
            .ReturnsAsync((products, 6));

        var result = await _sut.Handle(
            new ReadVendorProductListQuery { VendorId = 1578, Parameters = parameters }, CancellationToken.None);

        result.Results.Should().Equal(products);
        result.PageNumber.Should().Be(2);
        result.PageSize.Should().Be(5);
        result.TotalRecords.Should().Be(6);
    }

    [Fact]
    public async Task Handle_throws_KeyNotFoundException_without_loading_products_when_vendor_does_not_exist()
    {
        var query = new ReadVendorProductListQuery { VendorId = 9999999, Parameters = new VendorProductParameter() };

        var act = async () => await _sut.Handle(query, CancellationToken.None);

        await act.Should().ThrowAsync<KeyNotFoundException>().WithMessage("Vendor 9999999 was not found.");
        _mockVendorRepository.Verify(x => x.ExistsAsync(9999999, It.IsAny<CancellationToken>()), Times.Once);
        _mockVendorRepository.VerifyNoOtherCalls();
    }
}
