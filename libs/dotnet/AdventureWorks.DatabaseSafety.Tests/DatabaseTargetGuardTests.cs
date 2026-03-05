using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace AdventureWorks.DatabaseSafety.Tests;

public sealed class DatabaseTargetGuardTests
{
    private const string DevKey = "AdventureWorks";
    private const string E2EKey = "AdventureWorks_E2E";
    private const string DevConnectionString = "Server=dev-sql;Database=AdventureWorks;User ID=seeder;Password=not-a-real-secret;";

    private static readonly Dictionary<string, string?> ConnectionStrings = new()
    {
        [DevKey] = DevConnectionString,
        [E2EKey] = "Server=dev-sql;Database=AdventureWorks_E2E;Trusted_Connection=True;",
        ["DevAlias"] = "Server=dev-sql;Database=AdventureWorks;Trusted_Connection=True;",
    };

    private readonly Mock<ISourceMarkerProbe> _probe = new();
    private readonly Mock<ILogger<DatabaseTargetGuard>> _logger = new();

    private static DatabaseSafetyOptions BuildOptions() => new()
    {
        SnapshotSource = DevKey,
        TargetNamePattern = "^AdventureWorks_(E2E|Test)$",
    };

    private DatabaseTargetGuard BuildGuard(DatabaseSafetyOptions options) =>
        new(new DualRoleSafetyValidator(_probe.Object, options), options, _logger.Object);

    private DatabaseTargetGuard BuildOptedInGuard() => BuildGuard(BuildOptions() with { AllowDevDatabase = true });

    private void SetupMarker(bool present) =>
        _probe
            .Setup(p => p.HasMarkerAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(present);

    [Fact]
    public async Task CheckAsync_BothOptInsForDevDatabase_AcceptsAndLogsOneWarning()
    {
        SetupMarker(present: true);

        var outcome = await BuildOptedInGuard().CheckAsync(
            DevKey, ConnectionStrings, allowDevDatabaseForRun: true, TestContext.Current.CancellationToken);

        outcome.Ok.Should().BeTrue();
        var invocation = _logger.Invocations.Should().ContainSingle().Subject;
        invocation.Arguments[0].Should().Be(LogLevel.Warning);
        $"{invocation.Arguments[2]}".Should().Be(
            "Dev database opt-in is active for dev-sql / AdventureWorks. This run changes the data DbReset snapshots.");
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public async Task CheckAsync_OptInMissingForDevDatabase_FailsRule1(bool setting, bool runFlag)
    {
        var guard = setting ? BuildOptedInGuard() : BuildGuard(BuildOptions());

        var outcome = await guard.CheckAsync(
            DevKey, ConnectionStrings, runFlag, TestContext.Current.CancellationToken);

        AssertRefused(outcome, "Rule1_SameConnectionStringKey");
    }

    [Fact]
    public async Task CheckAsync_BothOptInsForAliasOfDevDatabase_FailsRule2()
    {
        var outcome = await BuildOptedInGuard().CheckAsync(
            "DevAlias", ConnectionStrings, allowDevDatabaseForRun: true, TestContext.Current.CancellationToken);

        AssertRefused(outcome, "Rule2_SameServerDatabasePair");
    }

    [Fact]
    public async Task CheckAsync_BothOptInsAndNoDevConnectionString_FailsRule3()
    {
        var outcome = await BuildOptedInGuard().CheckAsync(
            DevKey, new Dictionary<string, string?>(), allowDevDatabaseForRun: true, TestContext.Current.CancellationToken);

        AssertRefused(outcome, "Rule3_TargetKeyMissing");
        outcome.Reason.Should().Contain(DevKey);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task CheckAsync_BothOptInsAndBlankDevConnectionString_FailsRule3(string? connectionString)
    {
        var outcome = await BuildOptedInGuard().CheckAsync(
            DevKey,
            new Dictionary<string, string?> { [DevKey] = connectionString },
            allowDevDatabaseForRun: true,
            TestContext.Current.CancellationToken);

        AssertRefused(outcome, "Rule3_TargetKeyMissing");
    }

    [Theory]
    [InlineData("Server=dev-sql;Trusted_Connection=True;")]
    [InlineData("Server=dev-sql;Database=;Trusted_Connection=True;")]
    [InlineData("Server=dev-sql;Database='  ';Trusted_Connection=True;")]
    public async Task CheckAsync_BothOptInsAndNoDatabaseInConnectionString_FailsRule3(string connectionString)
    {
        var outcome = await BuildOptedInGuard().CheckAsync(
            DevKey,
            new Dictionary<string, string?> { [DevKey] = connectionString },
            allowDevDatabaseForRun: true,
            TestContext.Current.CancellationToken);

        AssertRefused(outcome, "Rule3_TargetDatabaseMissing");
        outcome.Reason.Should().Contain(DevKey);
    }

    [Fact]
    public async Task CheckAsync_BothOptInsAndTargetKeyInDifferentCasing_FailsRule3()
    {
        var outcome = await BuildOptedInGuard().CheckAsync(
            "adventureworks", ConnectionStrings, allowDevDatabaseForRun: true, TestContext.Current.CancellationToken);

        AssertRefused(outcome, "Rule3_TargetKeyMissing");
    }

    [Fact]
    public async Task CheckAsync_BothOptInsForMarkedTestTarget_FailsRule5()
    {
        SetupMarker(present: true);

        var outcome = await BuildOptedInGuard().CheckAsync(
            E2EKey, ConnectionStrings, allowDevDatabaseForRun: true, TestContext.Current.CancellationToken);

        AssertRefused(outcome, "Rule5_SourceMarkerOnTarget");
    }

    [Fact]
    public async Task CheckAsync_NoOptInForValidTestTarget_AcceptsWithoutWarning()
    {
        SetupMarker(present: false);

        var outcome = await BuildGuard(BuildOptions()).CheckAsync(
            E2EKey, ConnectionStrings, allowDevDatabaseForRun: false, TestContext.Current.CancellationToken);

        outcome.Ok.Should().BeTrue();
        _logger.Invocations.Should().BeEmpty();
    }

    private void AssertRefused(SafetyOutcome outcome, string expectedRule)
    {
        outcome.Ok.Should().BeFalse();
        outcome.FailedRule.Should().Be(expectedRule);
        _logger.Invocations.Should().BeEmpty();
    }
}
