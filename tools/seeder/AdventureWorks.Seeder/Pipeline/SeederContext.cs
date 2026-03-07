using AdventureWorks.Domain.Entities;
using AdventureWorks.Seeder.Mangling;

namespace AdventureWorks.Seeder.Pipeline;

/// <summary>
/// The state of one run. Each run gets a new one. It is not thread-safe, so steps never run in parallel.
/// </summary>
public sealed class SeederContext
{
    private readonly List<BaseEntity> _pendingEntities = [];

    public SeederContext(int seed, IManglerService mangler)
    {
        ArgumentNullException.ThrowIfNull(mangler);
        Seed = seed;
        Mangler = mangler;
    }

    public int Seed { get; }

    public IManglerService Mangler { get; }

    public IReadOnlyList<BaseEntity> PendingEntities => _pendingEntities.AsReadOnly();

    public void AddPendingEntity(BaseEntity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        _pendingEntities.Add(entity);
    }
}
