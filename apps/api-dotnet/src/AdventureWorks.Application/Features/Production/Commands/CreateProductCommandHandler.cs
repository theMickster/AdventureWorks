using AdventureWorks.Application.Features.Dashboard.Notifications;
using AdventureWorks.Application.PersistenceContracts.Repositories.Production;
using AdventureWorks.Common.Constants;
using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Domain.Entities.Sales;
using AdventureWorks.Models.Features.Production;
using AutoMapper;
using FluentValidation;
using MediatR;

namespace AdventureWorks.Application.Features.Production.Commands;

public sealed class CreateProductCommandHandler(
    IMapper mapper,
    IProductRepository productRepository,
    IValidator<ProductCreateModel> validator,
    IPublisher publisher)
        : IRequestHandler<CreateProductCommand, int>
{
    private readonly IMapper _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    private readonly IProductRepository _productRepository = productRepository ?? throw new ArgumentNullException(nameof(productRepository));
    private readonly IValidator<ProductCreateModel> _validator = validator ?? throw new ArgumentNullException(nameof(validator));
    private readonly IPublisher _publisher = publisher ?? throw new ArgumentNullException(nameof(publisher));

    public async Task<int> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Model);

        await _validator.ValidateAndThrowAsync(request.Model, cancellationToken);

        var inputEntity = _mapper.Map<Product>(request.Model);
        inputEntity.ModifiedDate = request.ModifiedDate;
        inputEntity.Rowguid = request.RowGuid;

        // An order line has to name a product and offer pair, so a product without this row cannot be ordered.
        // One save writes both rows, which keeps a failed offer row from leaving the product behind.
        inputEntity.SpecialOfferProducts =
        [
            new SpecialOfferProduct
            {
                SpecialOfferId = SpecialOfferConstants.NoDiscount,
                Rowguid = Guid.NewGuid(),
                ModifiedDate = request.ModifiedDate
            }
        ];

        var outputEntity = await _productRepository.AddAsync(inputEntity, cancellationToken);

        await _publisher.Publish(new EntityChangedNotification
        {
            EntityType = "Product",
            EntityId = outputEntity.ProductId,
            Action = "Created",
            UserName = request.UserName,
            Timestamp = request.ModifiedDate
        }, cancellationToken);

        return outputEntity.ProductId;
    }
}
