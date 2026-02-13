using AdventureWorks.API.Controllers.v1.Manufacturing;
using AdventureWorks.Application.Features.Production.Queries;
using AdventureWorks.Models.Features.Production;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace AdventureWorks.UnitTests.API.Controllers.v1.Manufacturing;

public sealed class ReadWorkCenterWorkloadControllerTests
{
    private readonly Mock<IMediator> _mockMediator = new();
    private readonly ReadWorkCenterWorkloadController _sut;

    public ReadWorkCenterWorkloadControllerTests()
    {
        _sut = new ReadWorkCenterWorkloadController(_mockMediator.Object);
    }

    [Fact]
    public async Task GetWorkloadAsync_sends_the_date_range_and_returns_ok_with_the_workloads()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        var startDate = new DateTime(2012, 1, 1);
        var endDate = new DateTime(2012, 12, 31);
        IReadOnlyList<WorkCenterWorkloadModel> workloads = [new WorkCenterWorkloadModel { LocationId = 10 }];
        _mockMediator
            .Setup(x => x.Send(
                It.Is<ReadWorkCenterWorkloadQuery>(q => q.StartDate == startDate && q.EndDate == endDate),
                cancellationTokenSource.Token))
            .ReturnsAsync(workloads);

        var result = await _sut.GetWorkloadAsync(startDate, endDate, cancellationTokenSource.Token);

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeSameAs(workloads);
    }
}
