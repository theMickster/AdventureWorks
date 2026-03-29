using AdventureWorks.Application.Features.Dashboard.Notifications;
using AdventureWorks.Application.PersistenceContracts.Repositories;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Models.Features.Sales;
using FluentValidation;
using MediatR;

namespace AdventureWorks.Application.Features.Sales.Commands;

public sealed class CreateSpecialOfferProductCommandHandler(
    ISpecialOfferRepository specialOfferRepository,
    IValidator<SpecialOfferProductCreateModel> validator,
    IPublisher publisher)
        : IRequestHandler<CreateSpecialOfferProductCommand>
{
    private readonly ISpecialOfferRepository _specialOfferRepository = specialOfferRepository ?? throw new ArgumentNullException(nameof(specialOfferRepository));
    private readonly IValidator<SpecialOfferProductCreateModel> _validator = validator ?? throw new ArgumentNullException(nameof(validator));
    private readonly IPublisher _publisher = publisher ?? throw new ArgumentNullException(nameof(publisher));

    public async Task Handle(CreateSpecialOfferProductCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Model);

        await _validator.ValidateAndThrowAsync(request.Model, cancellationToken);

        if (await _specialOfferRepository.GetByIdAsync(request.SpecialOfferId, cancellationToken) is null)
        {
            throw new KeyNotFoundException($"Special offer with ID {request.SpecialOfferId} not found.");
        }

        var productIds = request.Model.ProductIds.Distinct().ToList();
        var assignedIds = await _specialOfferRepository.ListAssignedProductIdsAsync(
            request.SpecialOfferId, productIds, cancellationToken);

        var offerProducts = productIds
            .Except(assignedIds)
            .Select(productId => new SpecialOfferProduct
            {
                SpecialOfferId = request.SpecialOfferId,
                ProductId = productId,
                Rowguid = Guid.NewGuid(),
                ModifiedDate = request.ModifiedDate
            })
            .ToList();

        if (offerProducts.Count == 0)
        {
            return;
        }

        await _specialOfferRepository.AddProductsAsync(offerProducts, cancellationToken);

        await _publisher.Publish(new EntityChangedNotification
        {
            EntityType = "SpecialOffer",
            EntityId = request.SpecialOfferId,
            Action = "Updated",
            UserName = request.UserName,
            Timestamp = request.ModifiedDate
        }, cancellationToken);
    }
}
