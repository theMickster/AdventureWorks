using AdventureWorks.Application.Features.Purchasing.Queries;
using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using AdventureWorks.Application.PersistenceContracts.Repositories.Purchasing;
using AdventureWorks.Models.Features.Purchasing;
using FluentAssertions;
using Moq;

namespace AdventureWorks.UnitTests.Application.Features.Purchasing.Queries;

public sealed class ReadProductVendorListQueryHandlerTests
{
    private readonly Mock<IProductRepository> _mockProductRepository = new();
    private readonly Mock<IVendorRepository> _mockVendorRepository = new();
    private readonly ReadProductVendorListQueryHandler _sut;

    public ReadProductVendorListQueryHandlerTests()
    {
        _sut = new ReadProductVendorListQueryHandler(_mockProductRepository.Object, _mockVendorRepository.Object);
    }

    [Fact]
    public async Task Handle_returns_the_vendors_of_an_existing_product()
    {
        IReadOnlyList<ProductVendorModel> vendors = [new ProductVendorModel { VendorId = 10 }];
        _mockProductRepository.Setup(x => x.ExistsAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockVendorRepository.Setup(x => x.GetProductVendorsAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vendors);

        var result = await _sut.Handle(new ReadProductVendorListQuery { ProductId = 1 }, CancellationToken.None);

        result.Should().BeSameAs(vendors);
    }

    [Fact]
    public async Task Handle_throws_KeyNotFoundException_without_loading_vendors_when_product_does_not_exist()
    {
        var act = async () => await _sut.Handle(new ReadProductVendorListQuery { ProductId = 9999999 }, CancellationToken.None);

        await act.Should().ThrowAsync<KeyNotFoundException>().WithMessage("Product with ID 9999999 not found.");
        _mockVendorRepository.VerifyNoOtherCalls();
    }
}
