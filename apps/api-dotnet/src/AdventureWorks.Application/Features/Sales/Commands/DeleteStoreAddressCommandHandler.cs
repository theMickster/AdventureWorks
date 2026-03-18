using AdventureWorks.Application.PersistenceContracts.Repositories.Person;
using AdventureWorks.Application.PersistenceContracts.Repositories.Sales;
using MediatR;

namespace AdventureWorks.Application.Features.Sales.Commands;

/// <summary>
/// Handler for <see cref="DeleteStoreAddressCommand"/>.
/// Locates the address by composite key and deletes it. Throws <see cref="KeyNotFoundException"/> if the store
/// or the address is missing.
/// </summary>
public sealed class DeleteStoreAddressCommandHandler(
    IBusinessEntityAddressRepository businessEntityAddressRepository,
    IStoreRepository storeRepository)
        : IRequestHandler<DeleteStoreAddressCommand, Unit>
{
    private readonly IBusinessEntityAddressRepository _businessEntityAddressRepository = businessEntityAddressRepository ?? throw new ArgumentNullException(nameof(businessEntityAddressRepository));
    private readonly IStoreRepository _storeRepository = storeRepository ?? throw new ArgumentNullException(nameof(storeRepository));

    public async Task<Unit> Handle(DeleteStoreAddressCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!await _storeRepository.ExistsAsync(request.StoreId, cancellationToken))
        {
            throw new KeyNotFoundException($"Store with ID {request.StoreId} not found.");
        }

        var existing = await _businessEntityAddressRepository.GetByCompositeKeyAsync(
            request.StoreId, request.AddressId, request.AddressTypeId, cancellationToken);

        if (existing is null)
        {
            throw new KeyNotFoundException(
                $"Store address not found for StoreId={request.StoreId}, AddressId={request.AddressId}, AddressTypeId={request.AddressTypeId}.");
        }

        await _businessEntityAddressRepository.DeleteAsync(existing, cancellationToken);

        return Unit.Value;
    }
}
