using AdventureWorks.API.Controllers.v1.SpecialOffer;
using AdventureWorks.Application.Features.Sales.Commands;
using AdventureWorks.Application.Features.Sales.Queries;
using AdventureWorks.Models.Features.Sales;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace AdventureWorks.UnitTests.API.Controllers.v1.SpecialOffer;

[ExcludeFromCodeCoverage]
public sealed class CreateSpecialOfferControllerTests : UnitTestBase
{
    private readonly Mock<ILogger<CreateSpecialOfferController>> _mockLogger = new();
    private readonly Mock<IMediator> _mockMediator = new();
    private readonly CreateSpecialOfferController _sut;

    public CreateSpecialOfferControllerTests()
    {
        _sut = new CreateSpecialOfferController(_mockLogger.Object, _mockMediator.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "sales@example.com")], "Test"))
                }
            }
        };
    }

    [Fact]
    public void Constructor_rejects_null_dependencies()
    {
        using (new AssertionScope())
        {
            _ = ((Action)(() => _ = new CreateSpecialOfferController(null!, _mockMediator.Object)))
                .Should().Throw<ArgumentNullException>().And.ParamName.Should().Be("logger");

            _ = ((Action)(() => _ = new CreateSpecialOfferController(_mockLogger.Object, null!)))
                .Should().Throw<ArgumentNullException>().And.ParamName.Should().Be("mediator");
        }
    }

    [Fact]
    public async Task PostAsync_null_input_returns_bad_request()
    {
        var result = await _sut.PostAsync(null, TestContext.Current.CancellationToken);

        result.Should().BeOfType<BadRequestObjectResult>()
            .Which.Value.Should().Be("The special offer input model cannot be null.");
        _mockMediator.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task PostAsync_returns_created_at_the_read_route()
    {
        var created = new SpecialOfferModel { SpecialOfferId = 17, Description = "Spring Sale" };
        _mockMediator
            .Setup(x => x.Send(It.IsAny<CreateSpecialOfferCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(17);
        _mockMediator
            .Setup(x => x.Send(It.Is<ReadSpecialOfferQuery>(q => q.Id == 17), It.IsAny<CancellationToken>()))
            .ReturnsAsync(created);

        var result = await _sut.PostAsync(
            new SpecialOfferCreateModel { Description = "Spring Sale", Type = "Seasonal Discount", Category = "Customer" },
            TestContext.Current.CancellationToken);

        var createdResult = result.Should().BeOfType<CreatedAtRouteResult>().Subject;
        createdResult.RouteName.Should().Be("GetSpecialOfferById");
        createdResult.RouteValues!["id"].Should().Be(17);
        createdResult.Value.Should().BeSameAs(created);
        _mockMediator.Verify(
            x => x.Send(
                It.Is<CreateSpecialOfferCommand>(c => c.UserName == "sales@example.com" && c.RowGuid != Guid.Empty),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
