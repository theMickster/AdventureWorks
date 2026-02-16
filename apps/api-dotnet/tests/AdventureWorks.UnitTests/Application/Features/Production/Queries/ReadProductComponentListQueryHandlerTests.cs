using AdventureWorks.Application.Features.Production.Queries;
using AdventureWorks.Application.Features.Production.Validators;
using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using FluentAssertions;
using FluentValidation;
using Moq;

namespace AdventureWorks.UnitTests.Application.Features.Production.Queries;

public sealed class ReadProductComponentListQueryHandlerTests
{
    private readonly Mock<IProductRepository> _mockProductRepository = new();
    private readonly Mock<IBillOfMaterialsRepository> _mockBillOfMaterialsRepository = new();
    private readonly ReadProductComponentListQueryHandler _sut;

    public ReadProductComponentListQueryHandlerTests()
    {
        _mockProductRepository.Setup(x => x.ExistsAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockBillOfMaterialsRepository
            .Setup(x => x.GetEffectiveLinesAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new BillOfMaterialsLine(1, "One", 2, "Two", 1m, "EA", new DateTime(2010, 1, 1), null),
                new BillOfMaterialsLine(2, "Two", 3, "Three", 1m, "EA", new DateTime(2010, 1, 1), null)
            ]);

        _sut = new ReadProductComponentListQueryHandler(
            _mockProductRepository.Object,
            _mockBillOfMaterialsRepository.Object,
            new ReadProductComponentListQueryValidator());
    }

    [Fact]
    public async Task Handle_loads_the_given_date_and_applies_the_depth()
    {
        var query = new ReadProductComponentListQuery { ProductId = 1, AsOf = new DateTime(2010, 6, 1, 13, 30, 0), Depth = 1 };

        var result = await _sut.Handle(query, CancellationToken.None);

        result.Should().ContainSingle().Which.ComponentId.Should().Be(2);
        _mockBillOfMaterialsRepository.Verify(
            x => x.GetEffectiveLinesAsync(new DateTime(2010, 6, 1), It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task Handle_defaults_to_today_and_every_level()
    {
        var before = DateTime.UtcNow.Date;

        var result = await _sut.Handle(new ReadProductComponentListQuery { ProductId = 1 }, CancellationToken.None);

        var after = DateTime.UtcNow.Date;
        result.Should().HaveCount(2);
        _mockBillOfMaterialsRepository.Verify(
            x => x.GetEffectiveLinesAsync(It.IsInRange(before, after, Moq.Range.Inclusive), It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task Handle_throws_KeyNotFoundException_without_loading_lines_when_product_does_not_exist()
    {
        var act = async () => await _sut.Handle(new ReadProductComponentListQuery { ProductId = 9999999 }, CancellationToken.None);

        await act.Should().ThrowAsync<KeyNotFoundException>().WithMessage("Product with ID 9999999 not found.");
        _mockBillOfMaterialsRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_does_not_touch_a_repository_when_validation_fails()
    {
        var act = async () => await _sut.Handle(new ReadProductComponentListQuery { ProductId = 1, Depth = 0 }, CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
        _mockProductRepository.VerifyNoOtherCalls();
        _mockBillOfMaterialsRepository.VerifyNoOtherCalls();
    }
}
