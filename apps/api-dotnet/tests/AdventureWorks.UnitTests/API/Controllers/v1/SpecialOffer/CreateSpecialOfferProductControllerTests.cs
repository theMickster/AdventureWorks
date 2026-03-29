using AdventureWorks.API.Controllers.v1.SpecialOffer;
using AdventureWorks.Application.Exceptions;
using AdventureWorks.Application.Features.Sales.Commands;
using AdventureWorks.Models.Features.Sales;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace AdventureWorks.UnitTests.API.Controllers.v1.SpecialOffer;

[ExcludeFromCodeCoverage]
public sealed class CreateSpecialOfferProductControllerTests : UnitTestBase
{
    private readonly Mock<ILogger<CreateSpecialOfferProductController>> _mockLogger = new();
    private readonly Mock<IMediator> _mockMediator = new();
    private readonly CreateSpecialOfferProductController _sut;

    public CreateSpecialOfferProductControllerTests()
    {
        _sut = new CreateSpecialOfferProductController(_mockLogger.Object, _mockMediator.Object)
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
            _ = ((Action)(() => _ = new CreateSpecialOfferProductController(null!, _mockMediator.Object)))
                .Should().Throw<ArgumentNullException>().And.ParamName.Should().Be("logger");

            _ = ((Action)(() => _ = new CreateSpecialOfferProductController(_mockLogger.Object, null!)))
                .Should().Throw<ArgumentNullException>().And.ParamName.Should().Be("mediator");
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task PostAsync_invalid_offer_id_returns_bad_request(int specialOfferId)
    {
        var result = await _sut.PostAsync(specialOfferId, Model(), TestContext.Current.CancellationToken);

        result.Should().BeOfType<BadRequestObjectResult>()
            .Which.Value.Should().Be("The special offer id must be a positive integer.");
        _mockMediator.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task PostAsync_null_input_returns_bad_request()
    {
        var result = await _sut.PostAsync(7, null, TestContext.Current.CancellationToken);

        result.Should().BeOfType<BadRequestObjectResult>()
            .Which.Value.Should().Be("The special offer product input model cannot be null.");
        _mockMediator.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task PostAsync_sends_the_command_and_returns_no_content()
    {
        using var source = new CancellationTokenSource();
        var model = Model();

        var result = await _sut.PostAsync(7, model, source.Token);

        result.Should().BeOfType<NoContentResult>();
        _mockMediator.Verify(
            x => x.Send(
                It.Is<CreateSpecialOfferProductCommand>(c =>
                    c.SpecialOfferId == 7
                    && c.Model == model
                    && c.UserName == "sales@example.com"
                    && c.ModifiedDate != default),
                source.Token),
            Times.Once);
    }

    [Theory]
    [InlineData(typeof(KeyNotFoundException))]
    [InlineData(typeof(ConflictException))]
    public async Task PostAsync_passes_handler_exceptions_to_the_middleware(Type exceptionType)
    {
        _mockMediator
            .Setup(x => x.Send(It.IsAny<CreateSpecialOfferProductCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync((Exception)Activator.CreateInstance(exceptionType)!);

        var act = () => _sut.PostAsync(7, Model(), TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<Exception>()).Which.Should().BeOfType(exceptionType);
    }

    private static SpecialOfferProductCreateModel Model() => new() { ProductIds = [776] };
}
