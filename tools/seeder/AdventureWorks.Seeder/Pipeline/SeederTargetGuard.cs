using AdventureWorks.Connections;
using AdventureWorks.DatabaseSafety;
using AdventureWorks.Seeder.Exceptions;

namespace AdventureWorks.Seeder.Pipeline;

/// <summary>
/// Runs <see cref="DatabaseTargetGuard"/> against the connection the <c>DbContext</c> is built from.
/// </summary>
internal sealed class SeederTargetGuard
{
    private readonly DatabaseTargetGuard _guard;
    private readonly ResolvedConnection _target;
    private readonly ResolvedConnection? _source;
    private readonly bool _allowDevDatabaseForRun;

    public SeederTargetGuard(
        DatabaseTargetGuard guard,
        ResolvedConnection target,
        ResolvedConnection? source,
        bool allowDevDatabaseForRun)
    {
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(target);
        _guard = guard;
        _target = target;
        _source = source;
        _allowDevDatabaseForRun = allowDevDatabaseForRun;
    }

    public async Task EnsureSafeAsync(CancellationToken ct)
    {
        var connectionStrings = new Dictionary<string, string?> { [_target.Name] = _target.Value };

        // The validator loads these keys into configuration, which ignores case and throws on a duplicate.
        if (_source is not null && !string.Equals(_source.Name, _target.Name, StringComparison.OrdinalIgnoreCase))
        {
            connectionStrings[_source.Name] = _source.Value;
        }

        var outcome = await _guard.CheckAsync(_target.Name, connectionStrings, _allowDevDatabaseForRun, ct);

        if (!outcome.Ok)
        {
            throw new UnsafeTargetException(_target.Name, outcome.FailedRule ?? string.Empty, outcome.Reason ?? string.Empty);
        }
    }
}
