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
public sealed class UpdateSpecialOfferControllerTests : UnitTestBase
{
    private readonly Mock<ILogger<UpdateSpecialOfferController>> _mockLogger = new();
    private readonly Mock<IMediator> _mockMediator = new();
    private readonly UpdateSpecialOfferController _sut;

    public UpdateSpecialOfferControllerTests()
    {
        _sut = new UpdateSpecialOfferController(_mockLogger.Object, _mockMediator.Object)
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
            _ = ((Action)(() => _ = new UpdateSpecialOfferController(null!, _mockMediator.Object)))
                .Should().Throw<ArgumentNullException>().And.ParamName.Should().Be("logger");

            _ = ((Action)(() => _ = new UpdateSpecialOfferController(_mockLogger.Object, null!)))
                .Should().Throw<ArgumentNullException>().And.ParamName.Should().Be("mediator");
        }
    }

    [Fact]
    public async Task PutAsync_null_input_returns_bad_request()
    {
        var result = await _sut.PutAsync(2, null, TestContext.Current.CancellationToken);

        result.Should().BeOfType<BadRequestObjectResult>()
            .Which.Value.Should().Be("The special offer input model cannot be null.");
        _mockMediator.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(0, 0, "The special offer id must be a positive integer.")]
    [InlineData(-1, -1, "The special offer id must be a positive integer.")]
    [InlineData(2, 3, "The special offer id parameter must match the id of the special offer update request payload.")]
    public async Task PutAsync_bad_id_returns_bad_request(int routeId, int bodyId, string message)
    {
        var result = await _sut.PutAsync(routeId, Model(bodyId), TestContext.Current.CancellationToken);

        result.Should().BeOfType<BadRequestObjectResult>().Which.Value.Should().Be(message);
        _mockMediator.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task PutAsync_returns_the_saved_offer()
    {
        var saved = new SpecialOfferModel { SpecialOfferId = 2, Description = "Spring Sale" };
        _mockMediator
            .Setup(x => x.Send(It.Is<ReadSpecialOfferQuery>(q => q.Id == 2), It.IsAny<CancellationToken>()))
            .ReturnsAsync(saved);

        var result = await _sut.PutAsync(2, Model(2), TestContext.Current.CancellationToken);

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeSameAs(saved);
        _mockMediator.Verify(
            x => x.Send(
                It.Is<UpdateSpecialOfferCommand>(c => c.UserName == "sales@example.com"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static SpecialOfferUpdateModel Model(int id) => new()
    {
        Id = id,
        Description = "Spring Sale",
        Type = "Seasonal Discount",
        Category = "Customer"
    };
}
