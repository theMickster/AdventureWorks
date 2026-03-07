namespace AdventureWorks.Seeder.Exceptions;

/// <summary>
/// The safety guard refused the target, so nothing ran and nothing was written.
/// </summary>
public sealed class UnsafeTargetException : InvalidOperationException
{
    public UnsafeTargetException(string targetConnectionStringName, string ruleKey, string reason)
        : base($"Target '{targetConnectionStringName}' failed the safety rule {ruleKey}. {reason}")
    {
        TargetConnectionStringName = targetConnectionStringName;
        RuleKey = ruleKey;
        Reason = reason;
    }

    public string TargetConnectionStringName { get; }

    public string RuleKey { get; }

    public string Reason { get; }
}
