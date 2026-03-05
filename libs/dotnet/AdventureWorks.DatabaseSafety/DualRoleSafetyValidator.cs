using System.Text.RegularExpressions;
using AdventureWorks.Connections;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace AdventureWorks.DatabaseSafety;

/// <summary>
/// Enforces the dual-role safety contract that prevents a tool from ever writing to a
/// source-of-truth database. Runs five independent rules against the resolved target before any
/// destructive verb (restore, migrate, snapshot, reset) is allowed to proceed.
/// </summary>
/// <remarks>
/// <para>
/// Implements the safety model defined for ADO Feature #923 / Story #924. The five rules:
/// </para>
/// <list type="number">
///   <item><description><b>Rule #1</b> — <c>SnapshotSource</c> and the resolved target must reference different <c>ConnectionStrings</c> keys.</description></item>
///   <item><description><b>Rule #2</b> — Source and target must not resolve to the same <c>(Server, Database)</c> pair (catches aliased keys pointing at the same physical DB).</description></item>
///   <item><description><b>Rule #3</b> — Both the source and target <c>ConnectionStrings</c> entries must exist and be non-empty.</description></item>
///   <item><description><b>Rule #4</b> — The target's <c>InitialCatalog</c> must match <see cref="DatabaseSafetyOptions.TargetNamePattern"/> (e.g. opt-in names like <c>AdventureWorks_E2E</c>).</description></item>
///   <item><description><b>Rule #5</b> — The target database must NOT carry the configured <see cref="SourceMarkerOptions"/> extended property; if it does, it has been branded as a source.</description></item>
/// </list>
/// <para>
/// Rules are evaluated in the order above; the first failure short-circuits and is reported via
/// <see cref="SafetyOutcome"/>. Rule keys and reason strings live in <c>DualRoleSafetyMessages</c>.
/// </para>
/// </remarks>
public sealed class DualRoleSafetyValidator
{
    private readonly ISourceMarkerProbe _markerProbe;

    // Compiled once from the singleton DatabaseSafetyOptions injected at ctor time.
    // ValidateAsync() also receives DatabaseSafetyOptions for back-compat with tests; in production
    // the runtime singleton's TargetNamePattern is identical to what's passed in.
    private readonly Lazy<Regex> _targetNameRegex;

    /// <summary>
    /// Initializes a validator bound to the runtime <see cref="DatabaseSafetyOptions"/> singleton.
    /// The configured <see cref="DatabaseSafetyOptions.TargetNamePattern"/> is compiled lazily on first
    /// <see cref="ValidateAsync"/> call and reused for the lifetime of the instance.
    /// </summary>
    /// <param name="markerProbe">Probe used to evaluate Rule #5 against the target database.</param>
    /// <param name="options">Safety settings; supplies the regex pattern.</param>
    /// <exception cref="ArgumentNullException">Either argument is <c>null</c>.</exception>
    public DualRoleSafetyValidator(ISourceMarkerProbe markerProbe, DatabaseSafetyOptions options)
    {
        ArgumentNullException.ThrowIfNull(markerProbe);
        ArgumentNullException.ThrowIfNull(options);
        _markerProbe = markerProbe;
        _targetNameRegex = new Lazy<Regex>(
            () => new Regex(options.TargetNamePattern, RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1)),
            LazyThreadSafetyMode.ExecutionAndPublication);
    }

    /// <summary>
    /// Runs Rules #1–#5 against the supplied target. Returns on the first failure; only an
    /// all-rules-pass run yields <see cref="SafetyOutcome.Success"/>.
    /// </summary>
    /// <param name="options">Safety settings. Tests pass an instance directly; in production this is the same singleton supplied to the constructor.</param>
    /// <param name="effectiveTargetName">The target <c>ConnectionStrings</c> key to write to — such as a CLI <c>--target</c> override or a configured default.</param>
    /// <param name="connectionStrings">Snapshot of the <c>ConnectionStrings</c> section. Keys are case-sensitive matches against <c>SnapshotSource</c> / <paramref name="effectiveTargetName"/>.</param>
    /// <param name="ct">Cancels the Rule #5 query.</param>
    /// <returns>
    /// <see cref="SafetyOutcome.Success"/> when every rule passes; otherwise
    /// <see cref="SafetyOutcome.Fail"/> populated with the first failed rule key and a human
    /// readable reason. Callers must not write to the target on failure.
    /// </returns>
    /// <exception cref="ArgumentNullException">Any argument is <c>null</c>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="ct"/> was cancelled during the Rule #5 query.</exception>
    public async Task<SafetyOutcome> ValidateAsync(
        DatabaseSafetyOptions options,
        string effectiveTargetName,
        IReadOnlyDictionary<string, string?> connectionStrings,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(effectiveTargetName);
        ArgumentNullException.ThrowIfNull(connectionStrings);

        // Rule #1 — same ConnectionStrings key for source and target.
        if (string.Equals(options.SnapshotSource, effectiveTargetName, StringComparison.OrdinalIgnoreCase))
        {
            return SafetyOutcome.Fail(
                DualRoleSafetyMessages.Rule1_SameKey,
                DualRoleSafetyMessages.Rule1_Reason);
        }

        // Rule #3 — target key missing or empty. Run before Rule #2 so we can parse both strings.
        var catalog = BuildCatalog(connectionStrings);

        if (!TryGetNonEmptyConnection(catalog, effectiveTargetName, out var targetCs))
        {
            return SafetyOutcome.Fail(
                DualRoleSafetyMessages.Rule3_MissingTargetKey,
                string.Format(DualRoleSafetyMessages.Rule3_ReasonFormat, effectiveTargetName));
        }

        // Source CS must also be resolvable to even consider Rule #2.
        if (!TryGetNonEmptyConnection(catalog, options.SnapshotSource, out var sourceCs))
        {
            return SafetyOutcome.Fail(
                DualRoleSafetyMessages.Rule3_MissingSourceKey,
                string.Format(DualRoleSafetyMessages.Rule3_MissingSourceReasonFormat, options.SnapshotSource));
        }

        var sourceBuilder = new SqlConnectionStringBuilder(sourceCs);
        var targetBuilder = new SqlConnectionStringBuilder(targetCs);

        // Rule #2 — same (Server, Database) pair.
        if (string.Equals(sourceBuilder.DataSource, targetBuilder.DataSource, StringComparison.OrdinalIgnoreCase)
            && string.Equals(sourceBuilder.InitialCatalog, targetBuilder.InitialCatalog, StringComparison.OrdinalIgnoreCase))
        {
            return SafetyOutcome.Fail(
                DualRoleSafetyMessages.Rule2_SameServerDatabase,
                string.Format(
                    DualRoleSafetyMessages.Rule2_ReasonFormat,
                    targetBuilder.DataSource,
                    targetBuilder.InitialCatalog));
        }

        // Rule #4 — target database NAME (not key) must match the configured pattern.
        if (!_targetNameRegex.Value.IsMatch(targetBuilder.InitialCatalog))
        {
            return SafetyOutcome.Fail(
                DualRoleSafetyMessages.Rule4_TargetNamePatternViolation,
                string.Format(
                    DualRoleSafetyMessages.Rule4_ReasonFormat,
                    targetBuilder.InitialCatalog,
                    options.TargetNamePattern));
        }

        // Rule #5 — target carries the source-role extended property.
        if (await _markerProbe.HasMarkerAsync(targetCs, options.SourceMarker.Property, options.SourceMarker.Value, ct))
        {
            return SafetyOutcome.Fail(
                DualRoleSafetyMessages.Rule5_SourceMarkerPresent,
                string.Format(
                    DualRoleSafetyMessages.Rule5_ReasonFormat,
                    effectiveTargetName,
                    options.SourceMarker.Property,
                    options.SourceMarker.Value));
        }

        return SafetyOutcome.Success();
    }

    /// <summary>
    /// Wraps the resolved <c>ConnectionStrings</c> snapshot in an <see cref="IConnectionCatalog"/>
    /// so Rule #3's existence/non-empty check runs through the shared connection-catalog library
    /// instead of a hand-rolled dictionary lookup.
    /// </summary>
    internal static IConnectionCatalog BuildCatalog(IReadOnlyDictionary<string, string?> connectionStrings)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(connectionStrings.Select(
                pair => new KeyValuePair<string, string?>($"ConnectionStrings:{pair.Key}", pair.Value)))
            .Build();

        var builder = new ConnectionCatalogBuilder();
        foreach (var name in connectionStrings.Keys)
        {
            builder.Add(name, ConnectionKind.Sql);
        }

        return builder.Build(configuration);
    }

    /// <summary>
    /// Resolves <paramref name="name"/> via <paramref name="catalog"/> and validates it is
    /// non-empty using <see cref="ConnectionValidation.EnsureNonEmpty"/>. Returns <c>false</c>
    /// when the entry is missing or empty; <paramref name="value"/> is populated only on success.
    /// </summary>
    internal static bool TryGetNonEmptyConnection(
        IConnectionCatalog catalog,
        string name,
        out string value)
    {
        if (!catalog.TryGet(name, out var connection) || connection is null)
        {
            value = string.Empty;
            return false;
        }

        try
        {
            ConnectionValidation.EnsureNonEmpty(connection);
        }
        catch (InvalidOperationException)
        {
            value = string.Empty;
            return false;
        }

        value = connection.Value;
        return true;
    }
}
