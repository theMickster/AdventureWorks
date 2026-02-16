using AdventureWorks.Application.Features.Production.Queries;
using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using FluentAssertions;
using Moq;

namespace AdventureWorks.UnitTests.Application.Features.Production.Queries;

public sealed class ReadProductWhereUsedListQueryHandlerTests
{
    private readonly Mock<IProductRepository> _mockProductRepository = new();
    private readonly Mock<IBillOfMaterialsRepository> _mockBillOfMaterialsRepository = new();
    private readonly ReadProductWhereUsedListQueryHandler _sut;

    public ReadProductWhereUsedListQueryHandlerTests()
    {
        _mockProductRepository.Setup(x => x.ExistsAsync(2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockBillOfMaterialsRepository
            .Setup(x => x.GetEffectiveLinesAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new BillOfMaterialsLine(1, "One", 2, "Two", 1m, "EA", new DateTime(2010, 1, 1), null)]);

        _sut = new ReadProductWhereUsedListQueryHandler(
            _mockProductRepository.Object,
            _mockBillOfMaterialsRepository.Object);
    }

    [Fact]
    public async Task Handle_loads_the_given_date_without_its_time()
    {
        var query = new ReadProductWhereUsedListQuery { ProductId = 2, AsOf = new DateTime(2010, 6, 1, 13, 30, 0) };

        var result = await _sut.Handle(query, CancellationToken.None);

        result.Should().ContainSingle().Which.AssemblyId.Should().Be(1);
        _mockBillOfMaterialsRepository.Verify(
            x => x.GetEffectiveLinesAsync(new DateTime(2010, 6, 1), It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task Handle_defaults_to_today()
    {
        var before = DateTime.UtcNow.Date;

        await _sut.Handle(new ReadProductWhereUsedListQuery { ProductId = 2 }, CancellationToken.None);

        var after = DateTime.UtcNow.Date;
        _mockBillOfMaterialsRepository.Verify(
            x => x.GetEffectiveLinesAsync(It.IsInRange(before, after, Moq.Range.Inclusive), It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task Handle_throws_KeyNotFoundException_without_loading_lines_when_product_does_not_exist()
    {
        var act = async () => await _sut.Handle(new ReadProductWhereUsedListQuery { ProductId = 9999999 }, CancellationToken.None);

        await act.Should().ThrowAsync<KeyNotFoundException>().WithMessage("Product with ID 9999999 not found.");
        _mockBillOfMaterialsRepository.VerifyNoOtherCalls();
    }
}
