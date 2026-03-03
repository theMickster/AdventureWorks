namespace AdventureWorks.DatabaseSafety;

/// <summary>
/// Result of a <see cref="DualRoleSafetyValidator.ValidateAsync"/> call. On failure, carries the
/// failing rule key (suitable for log aggregation / metrics) and an operator-facing reason.
/// </summary>
/// <remarks>
/// Shape parallels DbReset's <c>ConfigurationValidationResult</c>. The two are deliberately not unified
/// because they serve different layers (config vs. safety) and consolidating into a generic
/// <c>Result&lt;T&gt;</c> would obscure that. If a third validator type lands, reconsider.
/// </remarks>
public sealed class SafetyOutcome
{
    /// <summary>
    /// <c>true</c> when every rule passed; <c>false</c> when one rule failed.
    /// </summary>
    public bool Ok { get; private init; }

    /// <summary>
    /// Stable identifier of the rule that failed (e.g. <c>Rule1_SameConnectionStringKey</c>).
    /// Null on success. See <c>DualRoleSafetyMessages</c> for the full set.
    /// </summary>
    public string? FailedRule { get; private init; }

    /// <summary>
    /// Human-readable explanation of the failure, suitable for stderr / log output. Null on success.
    /// </summary>
    public string? Reason { get; private init; }

    /// <summary>
    /// Convenience factory for the all-rules-passed case.
    /// </summary>
    internal static SafetyOutcome Success() => new() { Ok = true };

    /// <summary>
    /// Convenience factory for a rule failure.
    /// </summary>
    /// <param name="rule">Stable rule identifier from <c>DualRoleSafetyMessages</c>.</param>
    /// <param name="reason">Operator-facing reason string.</param>
    internal static SafetyOutcome Fail(string rule, string reason) => new()
    {
        Ok = false,
        FailedRule = rule,
        Reason = reason,
    };
}
