using AdventureWorks.Application.PersistenceContracts.Repositories;
using AdventureWorks.Common.Attributes;
using AdventureWorks.Domain.Entities.Person;
using AdventureWorks.Infrastructure.Persistence.DbContexts;
using Microsoft.EntityFrameworkCore;

namespace AdventureWorks.Infrastructure.Persistence.Repositories;

[ServiceLifetimeScoped]
public sealed class AddressRepository(AdventureWorksDbContext dbContext)
    : EfRepository<AddressEntity>(dbContext), IAddressRepository
{
    private static readonly string[] LocationDefiningProperties =
    [
        nameof(AddressEntity.AddressLine1),
        nameof(AddressEntity.City),
        nameof(AddressEntity.StateProvinceId),
        nameof(AddressEntity.PostalCode)
    ];

    public async Task<AddressEntity?> GetAddressByIdAsync(int addressId)
    {
        return await DbContext.Addresses

            .Include(a => a.StateProvince)
            .ThenInclude(b => b.CountryRegion)
            .Where(x => x.AddressId == addressId)
            .FirstOrDefaultAsync();
    }

    /// <summary>
    /// Saves a tracked address. Clears its location when the street, city, state or postal code changed,
    /// because the stored coordinates then point at the old address.
    /// </summary>
    public override async Task UpdateAsync(AddressEntity entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        // Read the change flags first: the base method marks every column modified.
        var entry = DbContext.Entry(entity);
        if (LocationDefiningProperties.Any(name => entry.Property(name).IsModified))
        {
            entity.SpatialLocation = null;
        }

        await base.UpdateAsync(entity, cancellationToken);
    }

    /// <summary>
    /// Returns true if an address with the given id exists.
    /// </summary>
    public async Task<bool> ExistsAsync(int addressId, CancellationToken cancellationToken = default)
    {
        return await DbContext.Addresses.AnyAsync(x => x.AddressId == addressId, cancellationToken);
    }

    /// <summary>
    /// Returns true if the address is linked to any employee, current or terminated.
    /// </summary>
    public async Task<bool> BelongsToEmployeeAsync(int addressId, CancellationToken cancellationToken = default)
    {
        return await DbContext.BusinessEntityAddresses.AnyAsync(
            link => link.AddressId == addressId
                && DbContext.Employees.Any(employee => employee.BusinessEntityId == link.BusinessEntityId),
            cancellationToken);
    }
}
