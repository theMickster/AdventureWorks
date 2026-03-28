using AdventureWorks.Application.Exceptions;
using AdventureWorks.Application.Features.Dashboard.Notifications;
using AdventureWorks.Application.PersistenceContracts.Repositories;
using AdventureWorks.Common.Constants;
using AdventureWorks.Models.Features.Sales;
using AutoMapper;
using FluentValidation;
using MediatR;

namespace AdventureWorks.Application.Features.Sales.Commands;

public sealed class UpdateSpecialOfferCommandHandler(
    IMapper mapper,
    ISpecialOfferRepository specialOfferRepository,
    IValidator<SpecialOfferUpdateModel> validator,
    IPublisher publisher)
        : IRequestHandler<UpdateSpecialOfferCommand>
{
    private readonly IMapper _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    private readonly ISpecialOfferRepository _specialOfferRepository = specialOfferRepository ?? throw new ArgumentNullException(nameof(specialOfferRepository));
    private readonly IValidator<SpecialOfferUpdateModel> _validator = validator ?? throw new ArgumentNullException(nameof(validator));
    private readonly IPublisher _publisher = publisher ?? throw new ArgumentNullException(nameof(publisher));

    public async Task Handle(UpdateSpecialOfferCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Model);

        // Checked before validation: "No Discount" has a category the validator rejects,
        // so its own values would otherwise get a 400 instead of the conflict.
        if (request.Model.Id == SpecialOfferConstants.NoDiscount)
        {
            throw new ConflictException(
                "The No Discount offer cannot be changed, because every order line without a discount depends on it.");
        }

        await _validator.ValidateAndThrowAsync(request.Model, cancellationToken);

        var currentEntity = await _specialOfferRepository.GetByIdAsync(request.Model.Id, cancellationToken);

        if (currentEntity is null)
        {
            throw new KeyNotFoundException($"Special offer with ID {request.Model.Id} not found.");
        }

        _mapper.Map(request.Model, currentEntity);
        currentEntity.ModifiedDate = request.ModifiedDate;

        await _specialOfferRepository.UpdateAsync(currentEntity, cancellationToken);

        await _publisher.Publish(new EntityChangedNotification
        {
            EntityType = "SpecialOffer",
            EntityId = request.Model.Id,
            Action = "Updated",
            UserName = request.UserName,
            Timestamp = request.ModifiedDate
        }, cancellationToken);
    }
}
