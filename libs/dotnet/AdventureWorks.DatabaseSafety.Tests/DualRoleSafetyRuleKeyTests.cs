using FluentAssertions;
using Xunit;

namespace AdventureWorks.DatabaseSafety.Tests;

/// <summary>
/// Rule keys are emitted to operators and logs, so their text must never change.
/// </summary>
public sealed class DualRoleSafetyRuleKeyTests
{
    [Theory]
    [InlineData(DualRoleSafetyMessages.Rule1_SameKey, "Rule1_SameConnectionStringKey")]
    [InlineData(DualRoleSafetyMessages.Rule2_SameServerDatabase, "Rule2_SameServerDatabasePair")]
    [InlineData(DualRoleSafetyMessages.Rule3_MissingTargetKey, "Rule3_TargetKeyMissing")]
    [InlineData(DualRoleSafetyMessages.Rule3_MissingSourceKey, "Rule3_SourceKeyMissing")]
    [InlineData(DualRoleSafetyMessages.Rule3_MissingTargetDatabase, "Rule3_TargetDatabaseMissing")]
    [InlineData(DualRoleSafetyMessages.Rule4_TargetNamePatternViolation, "Rule4_TargetNamePatternViolation")]
    [InlineData(DualRoleSafetyMessages.Rule5_SourceMarkerPresent, "Rule5_SourceMarkerOnTarget")]
    public void RuleKey_KeepsItsPublishedText(string key, string expected)
    {
        key.Should().Be(expected);
    }
}
