using AdventureWorks.API.Controllers.v1.SpecialOffer;
using AdventureWorks.Application.Exceptions;
using AdventureWorks.Application.Features.Sales.Commands;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace AdventureWorks.UnitTests.API.Controllers.v1.SpecialOffer;

[ExcludeFromCodeCoverage]
public sealed class DeleteSpecialOfferProductControllerTests : UnitTestBase
{
    private readonly Mock<ILogger<DeleteSpecialOfferProductController>> _mockLogger = new();
    private readonly Mock<IMediator> _mockMediator = new();
    private readonly DeleteSpecialOfferProductController _sut;

    public DeleteSpecialOfferProductControllerTests()
    {
        _sut = new DeleteSpecialOfferProductController(_mockLogger.Object, _mockMediator.Object)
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
            _ = ((Action)(() => _ = new DeleteSpecialOfferProductController(null!, _mockMediator.Object)))
                .Should().Throw<ArgumentNullException>().And.ParamName.Should().Be("logger");

            _ = ((Action)(() => _ = new DeleteSpecialOfferProductController(_mockLogger.Object, null!)))
                .Should().Throw<ArgumentNullException>().And.ParamName.Should().Be("mediator");
        }
    }

    [Theory]
    [InlineData(0, 776, "The special offer id must be a positive integer.")]
    [InlineData(-1, 776, "The special offer id must be a positive integer.")]
    [InlineData(7, 0, "The product id must be a positive integer.")]
    [InlineData(7, -1, "The product id must be a positive integer.")]
    public async Task DeleteAsync_invalid_id_returns_bad_request(int specialOfferId, int productId, string message)
    {
        var result = await _sut.DeleteAsync(specialOfferId, productId, TestContext.Current.CancellationToken);

        result.Should().BeOfType<BadRequestObjectResult>().Which.Value.Should().Be(message);
        _mockMediator.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DeleteAsync_sends_the_command_and_returns_no_content()
    {
        using var source = new CancellationTokenSource();

        var result = await _sut.DeleteAsync(7, 776, source.Token);

        result.Should().BeOfType<NoContentResult>();
        _mockMediator.Verify(
            x => x.Send(
                It.Is<DeleteSpecialOfferProductCommand>(c =>
                    c.SpecialOfferId == 7
                    && c.ProductId == 776
                    && c.UserName == "sales@example.com"
                    && c.ModifiedDate != default),
                source.Token),
            Times.Once);
    }

    [Theory]
    [InlineData(typeof(KeyNotFoundException))]
    [InlineData(typeof(ConflictException))]
    public async Task DeleteAsync_passes_handler_exceptions_to_the_middleware(Type exceptionType)
    {
        _mockMediator
            .Setup(x => x.Send(It.IsAny<DeleteSpecialOfferProductCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync((Exception)Activator.CreateInstance(exceptionType)!);

        var act = () => _sut.DeleteAsync(7, 776, TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<Exception>()).Which.Should().BeOfType(exceptionType);
    }
}
