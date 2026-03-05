using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;

namespace AdventureWorks.DatabaseSafety;

/// <summary>
/// Checks a target with <see cref="DualRoleSafetyValidator"/>, but lets a caller opt in to writing
/// to the <see cref="DatabaseSafetyOptions.SnapshotSource"/> database.
/// </summary>
/// <remarks>
/// The opt-in does not check which server the connection string names. A tool that must never write
/// to the source database calls <see cref="DualRoleSafetyValidator"/> directly.
/// </remarks>
public sealed class DatabaseTargetGuard
{
    private readonly DualRoleSafetyValidator _validator;
    private readonly DatabaseSafetyOptions _options;
    private readonly ILogger<DatabaseTargetGuard> _logger;

    /// <summary>
    /// Initializes a guard around <paramref name="validator"/>.
    /// </summary>
    /// <param name="validator">Runs the rules when the opt-in does not apply.</param>
    /// <param name="options">The same safety settings <paramref name="validator"/> was built with.</param>
    /// <param name="logger">Receives the warning for an opted-in run.</param>
    /// <exception cref="ArgumentNullException">Any argument is <c>null</c>.</exception>
    public DatabaseTargetGuard(
        DualRoleSafetyValidator validator,
        DatabaseSafetyOptions options,
        ILogger<DatabaseTargetGuard> logger)
    {
        ArgumentNullException.ThrowIfNull(validator);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        _validator = validator;
        _options = options;
        _logger = logger;
    }

    /// <summary>
    /// Decides whether the caller may write to the target. When
    /// <see cref="DatabaseSafetyOptions.AllowDevDatabase"/> and <paramref name="allowDevDatabaseForRun"/>
    /// are both <c>true</c> and the target is the <see cref="DatabaseSafetyOptions.SnapshotSource"/> key,
    /// only Rule #3 applies, and the connection string must also name a database. Every other target must pass all five rules.
    /// </summary>
    /// <param name="effectiveTargetName">The target <c>ConnectionStrings</c> key to write to.</param>
    /// <param name="connectionStrings">Snapshot of the <c>ConnectionStrings</c> section. Keys are case-sensitive.</param>
    /// <param name="allowDevDatabaseForRun">The per-run half of the opt-in, such as a CLI flag.</param>
    /// <param name="ct">Cancels the Rule #5 query.</param>
    /// <returns>The outcome of the check. Callers must not write to the target on failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="effectiveTargetName"/> or <paramref name="connectionStrings"/> is <c>null</c>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="ct"/> was cancelled during the Rule #5 query.</exception>
    public async Task<SafetyOutcome> CheckAsync(
        string effectiveTargetName,
        IReadOnlyDictionary<string, string?> connectionStrings,
        bool allowDevDatabaseForRun,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(effectiveTargetName);
        ArgumentNullException.ThrowIfNull(connectionStrings);

        var isDevDatabase = string.Equals(
            _options.SnapshotSource, effectiveTargetName, StringComparison.OrdinalIgnoreCase);

        if (isDevDatabase && _options.AllowDevDatabase && allowDevDatabaseForRun)
        {
            return AcceptDevDatabase(effectiveTargetName, connectionStrings);
        }

        return await _validator.ValidateAsync(_options, effectiveTargetName, connectionStrings, ct);
    }

    private SafetyOutcome AcceptDevDatabase(
        string targetName,
        IReadOnlyDictionary<string, string?> connectionStrings)
    {
        var catalog = DualRoleSafetyValidator.BuildCatalog(connectionStrings);
        if (!DualRoleSafetyValidator.TryGetNonEmptyConnection(catalog, targetName, out var connectionString))
        {
            return SafetyOutcome.Fail(
                DualRoleSafetyMessages.Rule3_MissingTargetKey,
                string.Format(DualRoleSafetyMessages.Rule3_ReasonFormat, targetName));
        }

        var target = new SqlConnectionStringBuilder(connectionString);

        // Without a database name, SQL Server opens the login's default database, which can be master.
        if (string.IsNullOrWhiteSpace(target.InitialCatalog))
        {
            return SafetyOutcome.Fail(
                DualRoleSafetyMessages.Rule3_MissingTargetDatabase,
                string.Format(DualRoleSafetyMessages.Rule3_MissingTargetDatabaseReasonFormat, targetName));
        }

        // Log only these two parts: the full connection string can hold a password.
        _logger.LogWarning(
            "Dev database opt-in is active for {Server} / {Database}. This run changes the data DbReset snapshots.",
            target.DataSource,
            target.InitialCatalog);

        return SafetyOutcome.Success();
    }
}
