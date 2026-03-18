using MediatR;

namespace AdventureWorks.Application.Features.AddressManagement.Queries;

/// <summary>
/// Asks whether an address is linked to an employee.
/// </summary>
public sealed class ReadAddressBelongsToEmployeeQuery : IRequest<bool>
{
    public required int AddressId { get; init; }
}
