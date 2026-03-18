using AdventureWorks.API.Controllers.v1.Address;
using AdventureWorks.Application.Features.AddressManagement.Commands;
using AdventureWorks.Application.Features.AddressManagement.Queries;
using AdventureWorks.Common.Constants;
using AdventureWorks.Models.Features.AddressManagement;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Security.Claims;

namespace AdventureWorks.UnitTests.API.Controllers.v1.Address;

[ExcludeFromCodeCoverage]
public sealed class UpdateAddressControllerTests : UnitTestBase
{
    private readonly Mock<ILogger<UpdateAddressController>> _mockLogger = new();
    private readonly Mock<IMediator> _mockMediator = new();
    private readonly Mock<IAuthorizationService> _mockAuthorizationService = new();
    private readonly UpdateAddressController _sut;

    public UpdateAddressControllerTests()
    {
        _sut = new UpdateAddressController(
            _mockLogger.Object, _mockMediator.Object, _mockAuthorizationService.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        SetCallerHasHrRole(false);
    }

    [Fact]
    public void Controller_throws_correct_exceptions()
    {
        using (new AssertionScope())
        {
            _ = ((Action)(() => _ = new UpdateAddressController(
                    null!, _mockMediator.Object, _mockAuthorizationService.Object)))
                .Should().Throw<ArgumentNullException>("because we expect a null argument exception.")
                .And.ParamName.Should().Be("logger");

            _ = ((Action)(() => _ = new UpdateAddressController(
                    _mockLogger.Object, null!, _mockAuthorizationService.Object)))
                .Should().Throw<ArgumentNullException>("because we expect a null argument exception.")
                .And.ParamName.Should().Be("mediator");

            _ = ((Action)(() => _ = new UpdateAddressController(_mockLogger.Object, _mockMediator.Object, null!)))
                .Should().Throw<ArgumentNullException>("because we expect a null argument exception.")
                .And.ParamName.Should().Be("authorizationService");
        }
    }

    [Fact]
    public async Task PutAsync_null_input_returns_bad_requestAsync()
    {
        var result = await _sut.PutAsync(1, null, TestContext.Current.CancellationToken);

        var objectResult = result as BadRequestObjectResult;

        using (new AssertionScope())
        {
            objectResult.Should().NotBeNull();
            objectResult!.StatusCode.Should().Be((int)HttpStatusCode.BadRequest);
            objectResult!.Value!.ToString().Should().NotBeNullOrWhiteSpace();
        }
    }

    [Fact]
    public async Task PutAsync_invalid_id_returns_bad_requestAsync()
    {
        var result = await _sut.PutAsync(-1, new AddressUpdateModel(), TestContext.Current.CancellationToken);

        var objectResult = result as BadRequestObjectResult;

        using (new AssertionScope())
        {
            objectResult.Should().NotBeNull();
            objectResult!.StatusCode.Should().Be((int)HttpStatusCode.BadRequest);
            objectResult!.Value!.ToString().Should().NotBeNullOrWhiteSpace();
        }
    }

    [Fact]
    public async Task PutAsync_mismatched_ids_returns_bad_requestAsync()
    {
        var result = await _sut.PutAsync(11, new AddressUpdateModel{Id = 15}, TestContext.Current.CancellationToken);

        var objectResult = result as BadRequestObjectResult;

        using (new AssertionScope())
        {
            objectResult.Should().NotBeNull();
            objectResult!.StatusCode.Should().Be((int)HttpStatusCode.BadRequest);
            objectResult!.Value!.ToString().Should().NotBeNullOrWhiteSpace();
        }
    }

    [Fact]
    public void PutAsync_invalid_input_handles_exception()
    {

        _mockMediator
            .Setup(x => x.Send(It.IsAny<CreateAddressCommand>(), CancellationToken.None))
            .ThrowsAsync(new ValidationException(new List<ValidationFailure>
                { new() { PropertyName = "Id", ErrorCode = "00010", ErrorMessage = "Hello Validation Error" } }));

        Func<Task> act = async () => await _sut.PutAsync(11, new AddressUpdateModel { Id = 11 });

        _ = act.Should().ThrowAsync<ValidationException>();
    }


    [Fact]
    public async Task PutAsync_succeeds_Async()
    {
        var addressModel = new AddressModel
        {
            Id = 11,
            AddressLine1 = "hello World",
            PostalCode = "123"
        };

        _mockMediator.Setup(x => x.Send(It.IsAny<UpdateAddressCommand>(), It.IsAny<CancellationToken>()));

        _mockMediator.Setup(x => x.Send(It.IsAny<ReadAddressQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(addressModel);

        var result = await _sut.PutAsync(11, new AddressUpdateModel { Id = 11 }, TestContext.Current.CancellationToken);

        var objectResult = result as OkObjectResult;
        var outputModel = objectResult!.Value! as AddressModel;

        using (new AssertionScope())
        {
            objectResult.Should().NotBeNull();
            objectResult!.StatusCode.Should().Be((int)HttpStatusCode.OK);
            objectResult!.Value!.ToString().Should().NotBeNullOrWhiteSpace();

            outputModel.Should().NotBeNull();
            outputModel!.Id.Should().Be(11);
        }
    }

    [Fact]
    public async Task PutAsync_non_hr_on_employee_address_is_forbidden_and_sends_no_updateAsync()
    {
        SetAddressBelongsToEmployee(11, true);

        var result = await _sut.PutAsync(11, new AddressUpdateModel { Id = 11 }, TestContext.Current.CancellationToken);

        using (new AssertionScope())
        {
            result.Should().BeOfType<ForbidResult>();
            _mockMediator.Verify(
                x => x.Send(It.IsAny<UpdateAddressCommand>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }

    [Fact]
    public async Task PutAsync_non_hr_on_other_address_updatesAsync()
    {
        SetAddressBelongsToEmployee(11, false);

        var result = await _sut.PutAsync(11, new AddressUpdateModel { Id = 11 }, TestContext.Current.CancellationToken);

        using (new AssertionScope())
        {
            result.Should().BeOfType<OkObjectResult>();
            _mockMediator.Verify(
                x => x.Send(It.IsAny<UpdateAddressCommand>(), It.IsAny<CancellationToken>()), Times.Once);
        }
    }

    [Fact]
    public async Task PutAsync_hr_updates_without_looking_up_the_ownerAsync()
    {
        SetCallerHasHrRole(true);

        var result = await _sut.PutAsync(11, new AddressUpdateModel { Id = 11 }, TestContext.Current.CancellationToken);

        using (new AssertionScope())
        {
            result.Should().BeOfType<OkObjectResult>();
            _mockMediator.Verify(
                x => x.Send(It.IsAny<ReadAddressBelongsToEmployeeQuery>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }
    }

    private void SetCallerHasHrRole(bool hasHrRole) =>
        _mockAuthorizationService
            .Setup(x => x.AuthorizeAsync(
                It.IsAny<ClaimsPrincipal>(), It.IsAny<object?>(), AuthorizationConstants.HrPolicy))
            .ReturnsAsync(hasHrRole ? AuthorizationResult.Success() : AuthorizationResult.Failed());

    private void SetAddressBelongsToEmployee(int addressId, bool belongs) =>
        _mockMediator
            .Setup(x => x.Send(
                It.Is<ReadAddressBelongsToEmployeeQuery>(q => q.AddressId == addressId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(belongs);
}