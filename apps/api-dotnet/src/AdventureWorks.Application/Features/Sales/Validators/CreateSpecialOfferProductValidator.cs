using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using AdventureWorks.Models.Features.Sales;
using FluentValidation;
using FluentValidation.Results;

namespace AdventureWorks.Application.Features.Sales.Validators;

public sealed class CreateSpecialOfferProductValidator : AbstractValidator<SpecialOfferProductCreateModel>
{
    /// <summary>
    /// The catalog has about 500 products, so one request can name all of them.
    /// </summary>
    public const int MaxProductIds = 1000;

    public CreateSpecialOfferProductValidator(IProductRepository productRepository)
    {
        ArgumentNullException.ThrowIfNull(productRepository);

        RuleFor(x => x.ProductIds)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode("Rule-01").WithMessage(MessageProductIdsRequired)
            .Must(ids => ids.Count <= MaxProductIds)
            .WithErrorCode("Rule-02").WithMessage(MessageTooManyProductIds)
            .CustomAsync(async (ids, context, cancellationToken) =>
            {
                var distinctIds = ids.Distinct().ToList();
                var existing = (await productRepository.ListByIdsAsync(distinctIds, cancellationToken))
                    .Select(x => x.ProductId)
                    .ToHashSet();

                foreach (var id in distinctIds.Where(id => !existing.Contains(id)))
                {
                    context.AddFailure(
                        new ValidationFailure(context.PropertyPath, MessageProductNotFound(id)) { ErrorCode = "Rule-03" });
                }
            });
    }

    public static string MessageProductIdsRequired => "At least one product ID is required.";

    public static string MessageTooManyProductIds => $"A request can have at most {MaxProductIds} product IDs.";

    public static string MessageProductNotFound(int productId) => $"Product {productId} does not exist.";
}
