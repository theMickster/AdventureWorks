using FluentAssertions;
using Moq;
using Xunit;

namespace AdventureWorks.DatabaseSafety.Tests;

public sealed class DualRoleSafetyValidatorTests
{
    private const string PermissivePattern = ".*";
    private const string TestTargetPattern = "^AdventureWorks_(E2E|Test)$";

    private static DatabaseSafetyOptions BuildOptions(
        string snapshotSource = "AdventureWorks",
        string targetNamePattern = PermissivePattern)
    {
        return new DatabaseSafetyOptions
        {
            SnapshotSource = snapshotSource,
            TargetNamePattern = targetNamePattern,
            SourceMarker = new SourceMarkerOptions
            {
                Property = "dbreset.role",
                Value = "source",
            },
        };
    }

    private static DualRoleSafetyValidator BuildValidator(DatabaseSafetyOptions options, bool markerReturns = false)
    {
        var probe = new Mock<ISourceMarkerProbe>();
        probe.Setup(p => p.HasMarker(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(markerReturns);
        return new DualRoleSafetyValidator(probe.Object, options);
    }

    [Fact]
    public void Validate_WhenSourceAndTargetUseSameKey_ReturnsRule1Failure()
    {
        var options = BuildOptions(snapshotSource: "X");
        var connectionStrings = new Dictionary<string, string?>
        {
            ["X"] = "Server=localhost;Database=AdventureWorks_E2E;Trusted_Connection=True;TrustServerCertificate=True;",
        };

        var outcome = BuildValidator(options).Validate(options, "X", connectionStrings);

        outcome.Ok.Should().BeFalse();
        outcome.FailedRule.Should().Be(DualRoleSafetyMessages.Rule1_SameKey);
    }

    [Fact]
    public void Validate_WhenSourceAndTargetResolveToSameServerAndDatabase_ReturnsRule2Failure()
    {
        var options = BuildOptions(snapshotSource: "A");
        var connectionStrings = new Dictionary<string, string?>
        {
            ["A"] = "Server=localhost;Database=AW;Trusted_Connection=True;TrustServerCertificate=True;",
            ["B"] = "Server=localhost;Database=AW;Trusted_Connection=True;TrustServerCertificate=True;",
        };

        var outcome = BuildValidator(options).Validate(options, "B", connectionStrings);

        outcome.Ok.Should().BeFalse();
        outcome.FailedRule.Should().Be(DualRoleSafetyMessages.Rule2_SameServerDatabase);
    }

    [Fact]
    public void Validate_WhenTargetKeyMissingFromConnectionStrings_ReturnsRule3Failure()
    {
        var options = BuildOptions(snapshotSource: "AdventureWorks");
        var connectionStrings = new Dictionary<string, string?>
        {
            ["AdventureWorks"] = "Server=localhost;Database=AdventureWorks;Trusted_Connection=True;TrustServerCertificate=True;",
        };

        var outcome = BuildValidator(options).Validate(options, "NotInDict", connectionStrings);

        outcome.Ok.Should().BeFalse();
        outcome.FailedRule.Should().Be(DualRoleSafetyMessages.Rule3_MissingTargetKey);
    }

    [Fact]
    public void Validate_WhenSourceKeyMissingFromConnectionStrings_ReturnsRule3SourceFailure()
    {
        // Target is present, source key is not. Must surface the distinct source-missing rule label.
        var options = BuildOptions(snapshotSource: "MissingSource");
        var connectionStrings = new Dictionary<string, string?>
        {
            ["AdventureWorksE2E"] = "Server=otherhost;Database=AdventureWorks_E2E;Trusted_Connection=True;TrustServerCertificate=True;",
        };

        var outcome = BuildValidator(options).Validate(options, "AdventureWorksE2E", connectionStrings);

        outcome.Ok.Should().BeFalse();
        outcome.FailedRule.Should().Be("Rule3_SourceKeyMissing");
        outcome.Reason.Should().Contain("MissingSource");
    }

    [Fact]
    public void Validate_WhenTargetDatabaseNameDoesNotMatchPattern_ReturnsRule4Failure()
    {
        var options = BuildOptions(
            snapshotSource: "AdventureWorks",
            targetNamePattern: TestTargetPattern);
        var connectionStrings = new Dictionary<string, string?>
        {
            ["AdventureWorks"] = "Server=localhost;Database=AdventureWorks;Trusted_Connection=True;TrustServerCertificate=True;",
            ["AdventureWorksProd"] = "Server=otherhost;Database=AdventureWorks;Trusted_Connection=True;TrustServerCertificate=True;",
        };

        var outcome = BuildValidator(options).Validate(options, "AdventureWorksProd", connectionStrings);

        outcome.Ok.Should().BeFalse();
        outcome.FailedRule.Should().Be(DualRoleSafetyMessages.Rule4_TargetNamePatternViolation);
    }

    [Fact]
    public void Validate_WhenSourceMarkerProbeReportsTrueOnTarget_ReturnsRule5Failure()
    {
        var options = BuildOptions(
            snapshotSource: "AdventureWorks",
            targetNamePattern: TestTargetPattern);
        var connectionStrings = new Dictionary<string, string?>
        {
            ["AdventureWorks"] = "Server=localhost;Database=AdventureWorks;Trusted_Connection=True;TrustServerCertificate=True;",
            ["AdventureWorksE2E"] = "Server=otherhost;Database=AdventureWorks_E2E;Trusted_Connection=True;TrustServerCertificate=True;",
        };

        var outcome = BuildValidator(options, markerReturns: true)
            .Validate(options, "AdventureWorksE2E", connectionStrings);

        outcome.Ok.Should().BeFalse();
        outcome.FailedRule.Should().Be(DualRoleSafetyMessages.Rule5_SourceMarkerPresent);
    }

    [Fact]
    public void Validate_WhenAllRulesPass_ReturnsSuccess()
    {
        var options = BuildOptions(
            snapshotSource: "AdventureWorks",
            targetNamePattern: TestTargetPattern);
        var connectionStrings = new Dictionary<string, string?>
        {
            ["AdventureWorks"] = "Server=localhost;Database=AdventureWorks;Trusted_Connection=True;TrustServerCertificate=True;",
            ["AdventureWorksE2E"] = "Server=otherhost;Database=AdventureWorks_E2E;Trusted_Connection=True;TrustServerCertificate=True;",
        };

        var outcome = BuildValidator(options).Validate(options, "AdventureWorksE2E", connectionStrings);

        outcome.Ok.Should().BeTrue();
        outcome.FailedRule.Should().BeNull();
    }
}
