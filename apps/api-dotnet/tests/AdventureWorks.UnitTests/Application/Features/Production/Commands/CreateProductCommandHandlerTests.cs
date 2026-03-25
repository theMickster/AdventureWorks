using AdventureWorks.Application.Features.Dashboard.Notifications;
using AdventureWorks.Application.Features.Production.Commands;
using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using AdventureWorks.Common.Constants;
using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Models.Features.Production;
using AdventureWorks.Test.Common.Extensions;
using AdventureWorks.UnitTests.Setup.Fakes;
using FluentValidation;
using MediatR;

namespace AdventureWorks.UnitTests.Application.Features.Production.Commands;

[ExcludeFromCodeCoverage]
public sealed class CreateProductCommandHandlerTests : UnitTestBase
{
    private readonly IMapper _mapper;
    private readonly Mock<IProductRepository> _mockProductRepository = new();
    private readonly Mock<IValidator<ProductCreateModel>> _mockValidator = new();
    private readonly Mock<IPublisher> _mockPublisher = new();
    private CreateProductCommandHandler _sut;

    public CreateProductCommandHandlerTests()
    {
        _mapper = SharedMapper;
        _sut = new CreateProductCommandHandler(_mapper, _mockProductRepository.Object, _mockValidator.Object, _mockPublisher.Object);
    }

    [Fact]
    public void constructor_throws_correct_exceptions()
    {
        _sut.GetType().ConstructorNullExceptions();
        Assert.True(true);
    }

    [Fact]
    public void Handle_throws_correct_exception()
    {
        ((Func<Task>)(async () => await _sut.Handle(null!, CancellationToken.None))).Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task Handle_throws_correct_validation_errorsAsync()
    {
        var command = new CreateProductCommand
        {
            Model = new ProductCreateModel
            {
                Name = "       ",
                ProductNumber = "TP-001",
                SafetyStockLevel = 100,
                ReorderPoint = 75,
                StandardCost = 10m,
                ListPrice = 25m,
                SellStartDate = new DateTime(2024, 1, 1)
            },
            ModifiedDate = DefaultAuditDate,
            RowGuid = Guid.NewGuid()
        };

        var validator = new FakeFailureValidator<ProductCreateModel>("Name", "Product name is required");

        _sut = new CreateProductCommandHandler(_mapper, _mockProductRepository.Object, validator, _mockPublisher.Object);

        var act = async () => await _sut.Handle(command, CancellationToken.None);

        var exceptionAssertion = await act.Should().ThrowAsync<ValidationException>();
        exceptionAssertion.Which.Errors.Count(x => x.ErrorMessage == "Product name is required").Should().Be(1);
        VerifyNothingPublished();
    }

    [Fact]
    public async Task Handle_returns_successAsync()
    {
        var command = new CreateProductCommand
        {
            Model = new ProductCreateModel
            {
                Name = "Test Product",
                ProductNumber = "TP-001",
                SafetyStockLevel = 100,
                ReorderPoint = 75,
                StandardCost = 10m,
                ListPrice = 25m,
                SellStartDate = new DateTime(2024, 1, 1)
            },
            ModifiedDate = DefaultAuditDate,
            RowGuid = Guid.NewGuid()
        };

        _mockValidator.Setup(x => x.ValidateAsync(It.IsAny<ProductCreateModel>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FluentValidation.Results.ValidationResult { Errors = [] });

        _mockProductRepository.Setup(x => x.AddAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Product
            {
                ProductId = 999,
                Name = "Test Product",
                ProductNumber = "TP-001",
                ModifiedDate = DefaultAuditDate,
                Rowguid = command.RowGuid
            });

        var result = await _sut.Handle(command, CancellationToken.None);

        result.Should().Be(999);
    }

    [Fact]
    public async Task Handle_saves_the_product_with_a_No_Discount_offer_rowAsync()
    {
        var command = ValidCommand();
        Product? savedProduct = null;
        SetUpSuccessfulSave(product => savedProduct = product);

        await _sut.Handle(command, CancellationToken.None);

        var offer = savedProduct!.SpecialOfferProducts.Should().ContainSingle().Subject;

        using (new AssertionScope())
        {
            offer.SpecialOfferId.Should().Be(SpecialOfferConstants.NoDiscount);
            offer.Rowguid.Should().NotBeEmpty().And.NotBe(command.RowGuid);
            offer.ModifiedDate.Should().Be(DefaultAuditDate);
        }
    }

    [Fact]
    public async Task Handle_publishes_notification_on_successAsync()
    {
        SetUpSuccessfulSave();

        await _sut.Handle(ValidCommand(), CancellationToken.None);

        _mockPublisher.Verify(
            x => x.Publish(It.Is<EntityChangedNotification>(n =>
                n.EntityType == "Product" &&
                n.EntityId == 999 &&
                n.Action == "Created" &&
                n.UserName == "test@example.com" &&
                n.Timestamp == DefaultAuditDate),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_publishes_nothing_when_the_save_failsAsync()
    {
        SetUpValidModel();
        _mockProductRepository.Setup(x => x.AddAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("The save failed."));

        var act = async () => await _sut.Handle(ValidCommand(), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
        VerifyNothingPublished();
    }

    private static CreateProductCommand ValidCommand() => new()
    {
        Model = new ProductCreateModel
        {
            Name = "Test Product",
            ProductNumber = "TP-001",
            SafetyStockLevel = 100,
            ReorderPoint = 75,
            StandardCost = 10m,
            ListPrice = 25m,
            SellStartDate = new DateTime(2024, 1, 1)
        },
        ModifiedDate = DefaultAuditDate,
        RowGuid = new Guid("0b1f3c52-6a0a-4a3e-9c1e-2d6a8d0f1a11"),
        UserName = "test@example.com"
    };

    private void SetUpValidModel() =>
        _mockValidator.Setup(x => x.ValidateAsync(It.IsAny<ProductCreateModel>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FluentValidation.Results.ValidationResult { Errors = [] });

    private void SetUpSuccessfulSave(Action<Product>? onSave = null)
    {
        SetUpValidModel();
        _mockProductRepository.Setup(x => x.AddAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
            .Callback<Product, CancellationToken>((product, _) => onSave?.Invoke(product))
            .ReturnsAsync(new Product { ProductId = 999 });
    }

    private void VerifyNothingPublished() =>
        _mockPublisher.Verify(
            x => x.Publish(It.IsAny<EntityChangedNotification>(), It.IsAny<CancellationToken>()),
            Times.Never);
}
