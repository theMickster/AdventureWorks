using AdventureWorks.Application.Features.Dashboard.Notifications;
using AdventureWorks.Application.PersistenceContracts.Repositories;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Models.Features.Sales;
using AutoMapper;
using FluentValidation;
using MediatR;

namespace AdventureWorks.Application.Features.Sales.Commands;

public sealed class CreateSpecialOfferCommandHandler(
    IMapper mapper,
    ISpecialOfferRepository specialOfferRepository,
    IValidator<SpecialOfferCreateModel> validator,
    IPublisher publisher)
        : IRequestHandler<CreateSpecialOfferCommand, int>
{
    private readonly IMapper _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    private readonly ISpecialOfferRepository _specialOfferRepository = specialOfferRepository ?? throw new ArgumentNullException(nameof(specialOfferRepository));
    private readonly IValidator<SpecialOfferCreateModel> _validator = validator ?? throw new ArgumentNullException(nameof(validator));
    private readonly IPublisher _publisher = publisher ?? throw new ArgumentNullException(nameof(publisher));

    public async Task<int> Handle(CreateSpecialOfferCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Model);

        await _validator.ValidateAndThrowAsync(request.Model, cancellationToken);

        var inputEntity = _mapper.Map<SpecialOffer>(request.Model);
        inputEntity.ModifiedDate = request.ModifiedDate;
        inputEntity.Rowguid = request.RowGuid;

        var outputEntity = await _specialOfferRepository.AddAsync(inputEntity, cancellationToken);

        await _publisher.Publish(new EntityChangedNotification
        {
            EntityType = "SpecialOffer",
            EntityId = outputEntity.SpecialOfferId,
            Action = "Created",
            UserName = request.UserName,
            Timestamp = request.ModifiedDate
        }, cancellationToken);

        return outputEntity.SpecialOfferId;
    }
}
