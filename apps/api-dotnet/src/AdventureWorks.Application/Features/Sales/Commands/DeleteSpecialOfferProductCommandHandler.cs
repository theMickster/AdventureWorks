using AdventureWorks.Application.Exceptions;
using AdventureWorks.Application.Features.Dashboard.Notifications;
using AdventureWorks.Application.PersistenceContracts.Repositories;
using AdventureWorks.Common.Constants;
using MediatR;

namespace AdventureWorks.Application.Features.Sales.Commands;

public sealed class DeleteSpecialOfferProductCommandHandler(
    ISpecialOfferRepository specialOfferRepository,
    IPublisher publisher)
        : IRequestHandler<DeleteSpecialOfferProductCommand>
{
    private readonly ISpecialOfferRepository _specialOfferRepository = specialOfferRepository ?? throw new ArgumentNullException(nameof(specialOfferRepository));
    private readonly IPublisher _publisher = publisher ?? throw new ArgumentNullException(nameof(publisher));

    public async Task Handle(DeleteSpecialOfferProductCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        // The foreign key would not protect a product that no order line has used yet,
        // and that product could then not be ordered without a discount.
        if (request.SpecialOfferId == SpecialOfferConstants.NoDiscount)
        {
            throw new ConflictException(
                "Products cannot be removed from the No Discount offer, because an order line without a discount needs the pair.");
        }

        var offerProduct = await _specialOfferRepository.GetProductAsync(
            request.SpecialOfferId, request.ProductId, cancellationToken)
            ?? throw new KeyNotFoundException(
                $"Product {request.ProductId} is not assigned to special offer {request.SpecialOfferId}.");

        if (await _specialOfferRepository.HasOrderLinesAsync(request.SpecialOfferId, request.ProductId, cancellationToken))
        {
            throw new ConflictException(
                "The product cannot be removed from the offer, because a sales order line uses the pair.");
        }

        await _specialOfferRepository.RemoveProductAsync(offerProduct, cancellationToken);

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
