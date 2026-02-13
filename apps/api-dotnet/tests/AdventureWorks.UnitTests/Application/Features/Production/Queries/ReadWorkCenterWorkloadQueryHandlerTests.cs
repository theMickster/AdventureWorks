using AdventureWorks.Application.Features.Production.Queries;
using AdventureWorks.Application.Features.Production.Validators;
using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using AdventureWorks.Models.Features.Production;
using FluentAssertions;
using FluentValidation;
using Moq;

namespace AdventureWorks.UnitTests.Application.Features.Production.Queries;

public sealed class ReadWorkCenterWorkloadQueryHandlerTests
{
    private readonly Mock<IWorkCenterWorkloadRepository> _mockRepository = new();
    private readonly ReadWorkCenterWorkloadQueryHandler _sut;

    public ReadWorkCenterWorkloadQueryHandlerTests()
    {
        _sut = new ReadWorkCenterWorkloadQueryHandler(
            _mockRepository.Object,
            new ReadWorkCenterWorkloadQueryValidator());
    }

    [Fact]
    public async Task Handle_passes_the_date_range_and_cancellation_token_to_the_repository()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        var startDate = new DateTime(2012, 1, 1);
        var endDate = new DateTime(2012, 12, 31);
        IReadOnlyList<WorkCenterWorkloadModel> workloads = [new WorkCenterWorkloadModel { LocationId = 10 }];
        _mockRepository
            .Setup(x => x.GetWorkloadAsync(startDate, endDate, cancellationTokenSource.Token))
            .ReturnsAsync(workloads);

        var result = await _sut.Handle(
            new ReadWorkCenterWorkloadQuery { StartDate = startDate, EndDate = endDate },
            cancellationTokenSource.Token);

        result.Should().BeSameAs(workloads);
    }

    [Fact]
    public async Task Handle_does_not_query_the_repository_when_validation_fails()
    {
        var query = new ReadWorkCenterWorkloadQuery
        {
            StartDate = new DateTime(2012, 1, 2),
            EndDate = new DateTime(2012, 1, 1)
        };

        var act = async () => await _sut.Handle(query, CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
        _mockRepository.VerifyNoOtherCalls();
    }
}
