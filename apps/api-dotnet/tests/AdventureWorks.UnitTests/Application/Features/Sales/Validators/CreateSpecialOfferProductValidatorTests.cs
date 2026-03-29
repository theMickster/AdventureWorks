using AdventureWorks.Application.Features.Sales.Validators;
using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Models.Features.Sales;

namespace AdventureWorks.UnitTests.Application.Features.Sales.Validators;

[ExcludeFromCodeCoverage]
public sealed class CreateSpecialOfferProductValidatorTests : UnitTestBase
{
    private readonly Mock<IProductRepository> _mockProductRepository = new();
    private readonly CreateSpecialOfferProductValidator _sut;

    public CreateSpecialOfferProductValidatorTests()
    {
        _sut = new CreateSpecialOfferProductValidator(_mockProductRepository.Object);
    }

    [Fact]
    public void Constructor_rejects_a_null_repository()
    {
        var act = () => new CreateSpecialOfferProductValidator(null!);

        act.Should().Throw<ArgumentNullException>().And.ParamName.Should().Be("productRepository");
    }

    [Fact]
    public async Task Products_that_exist_are_valid_and_looked_up_once()
    {
        SetupExistingProducts(776, 777);

        var result = await ValidateAsync([776, 777, 776]);

        result.IsValid.Should().BeTrue();
        _mockProductRepository.Verify(
            x => x.ListByIdsAsync(
                It.Is<IReadOnlyCollection<int>>(ids => ids.SequenceEqual(new[] { 776, 777 })),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Every_unknown_product_is_named()
    {
        SetupExistingProducts(776);

        var result = await ValidateAsync([776, 999999, 0, -4, 999999]);

        result.Errors.Should().OnlyContain(x => x.ErrorCode == "Rule-03" && x.PropertyName == "ProductIds");
        result.Errors.Select(x => x.ErrorMessage).Should().Equal(
            "Product 999999 does not exist.",
            "Product 0 does not exist.",
            "Product -4 does not exist.");
    }

    [Fact]
    public async Task Null_list_fails_without_a_query()
    {
        var result = await ValidateAsync(null!);

        result.Errors.Should().ContainSingle().Which.ErrorCode.Should().Be("Rule-01");
        _mockProductRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Empty_list_fails_without_a_query()
    {
        var result = await ValidateAsync([]);

        result.Errors.Should().ContainSingle().Which.ErrorCode.Should().Be("Rule-01");
        _mockProductRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task A_list_at_the_limit_is_valid()
    {
        var productIds = Enumerable.Range(1, CreateSpecialOfferProductValidator.MaxProductIds).ToList();
        SetupExistingProducts([.. productIds]);

        var result = await ValidateAsync(productIds);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task A_list_over_the_limit_fails_without_a_query()
    {
        var productIds = Enumerable.Range(1, CreateSpecialOfferProductValidator.MaxProductIds + 1).ToList();

        var result = await ValidateAsync(productIds);

        result.Errors.Should().ContainSingle().Which.ErrorCode.Should().Be("Rule-02");
        _mockProductRepository.VerifyNoOtherCalls();
    }

    private Task<FluentValidation.Results.ValidationResult> ValidateAsync(List<int> productIds) =>
        _sut.ValidateAsync(
            new SpecialOfferProductCreateModel { ProductIds = productIds },
            TestContext.Current.CancellationToken);

    private void SetupExistingProducts(params int[] productIds) =>
        _mockProductRepository
            .Setup(x => x.ListByIdsAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(productIds.Select(id => new Product { ProductId = id }).ToList());
}
