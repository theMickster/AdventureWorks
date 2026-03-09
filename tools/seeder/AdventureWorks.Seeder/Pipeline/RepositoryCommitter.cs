using System.Reflection;
using AdventureWorks.Application.PersistenceContracts.Repositories;
using AdventureWorks.Domain.Entities;
using AdventureWorks.Seeder.Exceptions;
using Microsoft.Extensions.DependencyInjection;

namespace AdventureWorks.Seeder.Pipeline;

/// <summary>
/// Saves each entity with <see cref="IAsyncRepository{T}.AddAsync"/>, in the order the steps added them.
/// Each save commits on its own, because some repository methods open a transaction and EF Core does not nest them.
/// </summary>
internal sealed class RepositoryCommitter : ICommitter
{
    private static readonly MethodInfo CreateSaveMethod =
        typeof(RepositoryCommitter).GetMethod(nameof(CreateSave), BindingFlags.NonPublic | BindingFlags.Static)!;

    private readonly IServiceProvider _services;

    public RepositoryCommitter(IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);
        _services = services;
    }

    public async Task<IReadOnlyDictionary<Type, int>> CommitAsync(SeederContext context, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(context);

        // Every repository is found before the first save, so a missing one leaves no rows behind.
        var saves = context.PendingEntities
            .Select(entity => entity.GetType())
            .Distinct()
            .ToDictionary(type => type, FindSave);

        var savedCounts = new Dictionary<Type, int>();

        foreach (var entity in context.PendingEntities)
        {
            var type = entity.GetType();

            try
            {
                ct.ThrowIfCancellationRequested();
                await saves[type](entity, ct);
            }
            catch (Exception ex) when (ct.IsCancellationRequested)
            {
                // SqlClient can report a cancelled command as SqlException, so the token decides.
                throw new OperationCanceledException(
                    $"The commit was cancelled. Rows saved and still in the database: {CommitException.Describe(savedCounts)}.",
                    ex,
                    ct);
            }
            catch (Exception ex)
            {
                throw new CommitException(type, savedCounts, ex);
            }

            savedCounts[type] = savedCounts.GetValueOrDefault(type) + 1;
        }

        return savedCounts;
    }

    private Func<BaseEntity, CancellationToken, Task> FindSave(Type entityType) =>
        // CreateDelegate keeps the repository's own exceptions; MethodInfo.Invoke would wrap them.
        CreateSaveMethod.MakeGenericMethod(entityType)
            .CreateDelegate<Func<IServiceProvider, Func<BaseEntity, CancellationToken, Task>>>()(_services);

    private static Func<BaseEntity, CancellationToken, Task> CreateSave<T>(IServiceProvider services)
        where T : BaseEntity
    {
        var repository = services.GetService<IAsyncRepository<T>>()
            ?? throw new InvalidOperationException(
                $"No IAsyncRepository<{typeof(T).Name}> is registered, so nothing was saved.");

        return (entity, ct) => repository.AddAsync((T)entity, ct);
    }
}
