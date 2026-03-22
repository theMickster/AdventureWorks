using AdventureWorks.Application.Features.Sales.Queries;
using AdventureWorks.Application.PersistenceContracts.Repositories.Sales;
using AdventureWorks.Common.Filtering;
using AdventureWorks.Models.Features.Sales;
using AdventureWorks.UnitTests.Setup.Fakes;
using FluentValidation;

namespace AdventureWorks.UnitTests.Application.Features.Sales.Queries;

[ExcludeFromCodeCoverage]
public sealed class ReadNearbyStoreListQueryHandlerTests
{
    private readonly Mock<IStoreRepository> _mockRepository = new();
    private readonly ReadNearbyStoreListQueryHandler _sut;

    private readonly ReadNearbyStoreListQuery _query = new()
    {
        Parameters = new NearbyStoreParameter { Latitude = 47.6, Longitude = -122.3, PageNumber = 2, PageSize = 1 }
    };

    public ReadNearbyStoreListQueryHandlerTests()
    {
        _sut = new ReadNearbyStoreListQueryHandler(
            _mockRepository.Object, new InlineValidator<ReadNearbyStoreListQuery>());
    }

    [Fact]
    public void Constructor_throws_when_a_dependency_is_null()
    {
        using (new AssertionScope())
        {
            ((Action)(() => _ = new ReadNearbyStoreListQueryHandler(
                    null!, new InlineValidator<ReadNearbyStoreListQuery>())))
                .Should().Throw<ArgumentNullException>().WithParameterName("storeRepository");

            ((Action)(() => _ = new ReadNearbyStoreListQueryHandler(_mockRepository.Object, null!)))
                .Should().Throw<ArgumentNullException>().WithParameterName("validator");
        }
    }

    [Fact]
    public async Task Handle_throws_when_the_request_is_null()
    {
        var act = () => _sut.Handle(null!, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("request");
    }

    [Fact]
    public async Task Handle_returns_the_page_with_its_totals()
    {
        SetupResults([new NearbyStoreModel { StoreId = 7 }], 3);

        var result = await _sut.Handle(_query, TestContext.Current.CancellationToken);

        result.PageNumber.Should().Be(2);
        result.PageSize.Should().Be(1);
        result.TotalRecords.Should().Be(3);
        result.Results.Should().ContainSingle().Which.StoreId.Should().Be(7);
    }

    [Fact]
    public async Task Handle_returns_an_empty_list_when_no_store_is_in_range()
    {
        SetupResults([], 0);

        var result = await _sut.Handle(_query, TestContext.Current.CancellationToken);

        result.TotalRecords.Should().Be(0);
        result.Results.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public async Task Handle_does_not_search_when_validation_fails()
    {
        var sut = new ReadNearbyStoreListQueryHandler(
            _mockRepository.Object,
            new FakeFailureValidator<ReadNearbyStoreListQuery>("latitude", "Invalid latitude"));

        var act = () => sut.Handle(_query, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<ValidationException>();
        _mockRepository.VerifyNoOtherCalls();
    }

    private void SetupResults(IReadOnlyList<NearbyStoreModel> stores, int totalCount) =>
        _mockRepository
            .Setup(x => x.SearchNearbyStoresAsync(_query.Parameters, It.IsAny<CancellationToken>()))
            .ReturnsAsync((stores, totalCount));
}
