using AdventureWorks.Application.PersistenceContracts.Repositories;
using MediatR;

namespace AdventureWorks.Application.Features.AddressManagement.Queries;

/// <summary>
/// Handler for <see cref="ReadAddressBelongsToEmployeeQuery"/>.
/// </summary>
public sealed class ReadAddressBelongsToEmployeeQueryHandler(IAddressRepository repository)
    : IRequestHandler<ReadAddressBelongsToEmployeeQuery, bool>
{
    private readonly IAddressRepository _repository = repository ?? throw new ArgumentNullException(nameof(repository));

    public Task<bool> Handle(ReadAddressBelongsToEmployeeQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return _repository.BelongsToEmployeeAsync(request.AddressId, cancellationToken);
    }
}
