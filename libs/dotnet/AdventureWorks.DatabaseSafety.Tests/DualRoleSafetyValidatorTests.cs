using FluentAssertions;
using Microsoft.Data.SqlClient;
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
        probe.Setup(p => p.HasMarkerAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(markerReturns);
        return new DualRoleSafetyValidator(probe.Object, options);
    }

    [Fact]
    public async Task Validate_WhenSourceAndTargetUseSameKey_ReturnsRule1Failure()
    {
        var options = BuildOptions(snapshotSource: "X");
        var connectionStrings = new Dictionary<string, string?>
        {
            ["X"] = "Server=localhost;Database=AdventureWorks_E2E;Trusted_Connection=True;TrustServerCertificate=True;",
        };

        var outcome = await BuildValidator(options).ValidateAsync(options, "X", connectionStrings, TestContext.Current.CancellationToken);

        outcome.Ok.Should().BeFalse();
        outcome.FailedRule.Should().Be(DualRoleSafetyMessages.Rule1_SameKey);
    }

    [Fact]
    public async Task Validate_WhenSourceAndTargetResolveToSameServerAndDatabase_ReturnsRule2Failure()
    {
        var options = BuildOptions(snapshotSource: "A");
        var connectionStrings = new Dictionary<string, string?>
        {
            ["A"] = "Server=localhost;Database=AW;Trusted_Connection=True;TrustServerCertificate=True;",
            ["B"] = "Server=localhost;Database=AW;Trusted_Connection=True;TrustServerCertificate=True;",
        };

        var outcome = await BuildValidator(options).ValidateAsync(options, "B", connectionStrings, TestContext.Current.CancellationToken);

        outcome.Ok.Should().BeFalse();
        outcome.FailedRule.Should().Be(DualRoleSafetyMessages.Rule2_SameServerDatabase);
    }

    [Fact]
    public async Task Validate_WhenTargetKeyMissingFromConnectionStrings_ReturnsRule3Failure()
    {
        var options = BuildOptions(snapshotSource: "AdventureWorks");
        var connectionStrings = new Dictionary<string, string?>
        {
            ["AdventureWorks"] = "Server=localhost;Database=AdventureWorks;Trusted_Connection=True;TrustServerCertificate=True;",
        };

        var outcome = await BuildValidator(options).ValidateAsync(options, "NotInDict", connectionStrings, TestContext.Current.CancellationToken);

        outcome.Ok.Should().BeFalse();
        outcome.FailedRule.Should().Be(DualRoleSafetyMessages.Rule3_MissingTargetKey);
    }

    [Fact]
    public async Task Validate_WhenSourceKeyMissingFromConnectionStrings_ReturnsRule3SourceFailure()
    {
        // Target is present, source key is not. Must surface the distinct source-missing rule label.
        var options = BuildOptions(snapshotSource: "MissingSource");
        var connectionStrings = new Dictionary<string, string?>
        {
            ["AdventureWorksE2E"] = "Server=otherhost;Database=AdventureWorks_E2E;Trusted_Connection=True;TrustServerCertificate=True;",
        };

        var outcome = await BuildValidator(options).ValidateAsync(options, "AdventureWorksE2E", connectionStrings, TestContext.Current.CancellationToken);

        outcome.Ok.Should().BeFalse();
        outcome.FailedRule.Should().Be("Rule3_SourceKeyMissing");
        outcome.Reason.Should().Contain("MissingSource");
    }

    [Fact]
    public async Task Validate_WhenTargetDatabaseNameDoesNotMatchPattern_ReturnsRule4Failure()
    {
        var options = BuildOptions(
            snapshotSource: "AdventureWorks",
            targetNamePattern: TestTargetPattern);
        var connectionStrings = new Dictionary<string, string?>
        {
            ["AdventureWorks"] = "Server=localhost;Database=AdventureWorks;Trusted_Connection=True;TrustServerCertificate=True;",
            ["AdventureWorksProd"] = "Server=otherhost;Database=AdventureWorks;Trusted_Connection=True;TrustServerCertificate=True;",
        };

        var outcome = await BuildValidator(options).ValidateAsync(options, "AdventureWorksProd", connectionStrings, TestContext.Current.CancellationToken);

        outcome.Ok.Should().BeFalse();
        outcome.FailedRule.Should().Be(DualRoleSafetyMessages.Rule4_TargetNamePatternViolation);
    }

    [Fact]
    public async Task Validate_WhenSourceMarkerProbeReportsTrueOnTarget_ReturnsRule5Failure()
    {
        var options = BuildOptions(
            snapshotSource: "AdventureWorks",
            targetNamePattern: TestTargetPattern);
        var connectionStrings = new Dictionary<string, string?>
        {
            ["AdventureWorks"] = "Server=localhost;Database=AdventureWorks;Trusted_Connection=True;TrustServerCertificate=True;",
            ["AdventureWorksE2E"] = "Server=otherhost;Database=AdventureWorks_E2E;Trusted_Connection=True;TrustServerCertificate=True;",
        };

        var outcome = await BuildValidator(options, markerReturns: true)
            .ValidateAsync(options, "AdventureWorksE2E", connectionStrings, TestContext.Current.CancellationToken);

        outcome.Ok.Should().BeFalse();
        outcome.FailedRule.Should().Be(DualRoleSafetyMessages.Rule5_SourceMarkerPresent);
    }

    [Fact]
    public async Task Validate_WhenAllRulesPass_ReturnsSuccess()
    {
        var options = BuildOptions(
            snapshotSource: "AdventureWorks",
            targetNamePattern: TestTargetPattern);
        var connectionStrings = new Dictionary<string, string?>
        {
            ["AdventureWorks"] = "Server=localhost;Database=AdventureWorks;Trusted_Connection=True;TrustServerCertificate=True;",
            ["AdventureWorksE2E"] = "Server=otherhost;Database=AdventureWorks_E2E;Trusted_Connection=True;TrustServerCertificate=True;",
        };

        var outcome = await BuildValidator(options).ValidateAsync(options, "AdventureWorksE2E", connectionStrings, TestContext.Current.CancellationToken);

        outcome.Ok.Should().BeTrue();
        outcome.FailedRule.Should().BeNull();
    }

    private static readonly Dictionary<string, string?> PassingConnectionStrings = new()
    {
        ["AdventureWorks"] = "Server=localhost;Database=AdventureWorks;Trusted_Connection=True;TrustServerCertificate=True;",
        ["AdventureWorksE2E"] = "Server=otherhost;Database=AdventureWorks_E2E;Trusted_Connection=True;TrustServerCertificate=True;",
    };

    [Fact]
    public async Task ValidateAsync_PassesCancellationTokenToSqlReader()
    {
        using var cts = new CancellationTokenSource();
        var reader = new Mock<ISqlScalarReader>(MockBehavior.Strict);
        reader
            .Setup(r => r.ScalarAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IReadOnlyList<SqlParameter>>(),
                It.IsAny<int>(),
                cts.Token))
            .ReturnsAsync((object?)null);
        var options = BuildOptions(targetNamePattern: TestTargetPattern);
        var validator = new DualRoleSafetyValidator(new SqlSourceMarkerProbe(reader.Object), options);

        var outcome = await validator.ValidateAsync(options, "AdventureWorksE2E", PassingConnectionStrings, cts.Token);

        outcome.Ok.Should().BeTrue();
        reader.VerifyAll();
    }

    [Fact]
    public async Task ValidateAsync_MarkerQueryFails_ExceptionReachesCaller()
    {
        var reader = new Mock<ISqlScalarReader>();
        reader
            .Setup(r => r.ScalarAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IReadOnlyList<SqlParameter>>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(SqlExceptionFactory.Create(18456, "Login failed."));
        var options = BuildOptions(targetNamePattern: TestTargetPattern);
        var validator = new DualRoleSafetyValidator(new SqlSourceMarkerProbe(reader.Object), options);

        var act = () => validator.ValidateAsync(
            options, "AdventureWorksE2E", PassingConnectionStrings, TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<SqlException>()).Which.Number.Should().Be(18456);
    }
}
