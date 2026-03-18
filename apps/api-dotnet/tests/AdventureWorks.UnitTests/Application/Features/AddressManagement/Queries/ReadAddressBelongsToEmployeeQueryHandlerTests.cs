using AdventureWorks.Application.Features.AddressManagement.Queries;
using AdventureWorks.Application.PersistenceContracts.Repositories;

namespace AdventureWorks.UnitTests.Application.Features.AddressManagement.Queries;

[ExcludeFromCodeCoverage]
public sealed class ReadAddressBelongsToEmployeeQueryHandlerTests : UnitTestBase
{
    private readonly Mock<IAddressRepository> _mockRepository = new();
    private readonly ReadAddressBelongsToEmployeeQueryHandler _sut;

    public ReadAddressBelongsToEmployeeQueryHandlerTests()
    {
        _sut = new ReadAddressBelongsToEmployeeQueryHandler(_mockRepository.Object);
    }

    [Fact]
    public void Constructor_throws_correct_exceptions()
    {
        _ = ((Action)(() => _ = new ReadAddressBelongsToEmployeeQueryHandler(null!)))
            .Should().Throw<ArgumentNullException>().And.ParamName.Should().Be("repository");
    }

    [Fact]
    public async Task Handle_throws_ArgumentNullException_when_request_is_nullAsync()
    {
        var act = async () => await _sut.Handle(null!, CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("request");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Handle_returns_the_repository_answerAsync(bool belongs)
    {
        _mockRepository.Setup(x => x.BelongsToEmployeeAsync(11, It.IsAny<CancellationToken>()))
            .ReturnsAsync(belongs);

        var result = await _sut.Handle(
            new ReadAddressBelongsToEmployeeQuery { AddressId = 11 }, CancellationToken.None);

        result.Should().Be(belongs);
    }
}
