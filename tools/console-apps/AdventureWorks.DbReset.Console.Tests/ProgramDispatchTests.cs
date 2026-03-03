using AdventureWorks.DatabaseSafety;
using AdventureWorks.DatabaseSafety.Tests;
using AdventureWorks.DbReset.Console.Configuration;
using AdventureWorks.DbReset.Console.Resolution;
using AdventureWorks.DbReset.Console.Verbs;
using AdventureWorks.DbReset.Console.Verbs.Handlers;
using Autofac;
using FluentAssertions;
using Moq;
using Xunit;

namespace AdventureWorks.DbReset.Console.Tests;

/// <summary>
/// Covers how <see cref="Program.Dispatch{TVerb}"/> runs the safety check ahead of a verb.
/// </summary>
public sealed class ProgramDispatchTests
{
    private const string Source = "AdventureWorks";
    private const string Target = "AdventureWorks_E2E";

    private static readonly Dictionary<string, string?> ConnectionStrings = new(StringComparer.OrdinalIgnoreCase)
    {
        [Source] = "Server=localhost;Database=AdventureWorks;",
        [Target] = "Server=localhost;Database=AdventureWorks_E2E;",
    };

    private readonly Mock<ISourceMarkerProbe> _probe = new();
    private readonly Mock<IRestoreHandler> _restore = new(MockBehavior.Strict);
    private readonly Mock<IMigrateHandler> _migrate = new(MockBehavior.Strict);

    private IContainer BuildContainer()
    {
        var safetyOptions = new DatabaseSafetyOptions
        {
            SnapshotSource = Source,
            TargetNamePattern = "^AdventureWorks_E2E$",
            SourceMarker = new SourceMarkerOptions(),
        };

        var builder = new ContainerBuilder();
        builder.RegisterInstance(safetyOptions);
        builder.RegisterInstance(new DualRoleSafetyValidator(_probe.Object, safetyOptions));
        builder.RegisterType<TargetResolver>();
        builder.RegisterInstance(_restore.Object);
        builder.RegisterInstance(_migrate.Object);
        return builder.Build();
    }

    private int Dispatch<TVerb>(TVerb verb, CancellationToken ct)
        where TVerb : class
    {
        using var container = BuildContainer();
        return Program.Dispatch(container, new DbResetOptions { DefaultTarget = Target }, ConnectionStrings, verb, ct);
    }

    [Fact]
    public void Dispatch_CancelledDuringMarkerQuery_Returns130AndRunsNoVerb()
    {
        using var cts = new CancellationTokenSource();
        _probe
            .Setup(p => p.HasMarkerAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), cts.Token))
            .Returns(() =>
            {
                cts.Cancel();
                return Task.FromCanceled<bool>(cts.Token);
            });

        var exitCode = Dispatch(new RestoreVerb(), cts.Token);

        exitCode.Should().Be(DbResetDefaults.ExitCancelled);
        _restore.VerifyNoOtherCalls();
    }

    [Fact]
    public void Dispatch_CancelledAfterMarkerQueryAnswered_Returns130AndRunsNoVerb()
    {
        using var cts = new CancellationTokenSource();
        _probe
            .Setup(p => p.HasMarkerAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), cts.Token))
            .ReturnsAsync(() =>
            {
                cts.Cancel();
                return false;
            });

        var exitCode = Dispatch(new MigrateVerb(), cts.Token);

        exitCode.Should().Be(DbResetDefaults.ExitCancelled);
        _migrate.VerifyNoOtherCalls();
    }

    [Fact]
    public void Dispatch_TargetIsSnapshotSource_Returns3AndRunsNoVerb()
    {
        var exitCode = Dispatch(new RestoreVerb { Target = Source }, TestContext.Current.CancellationToken);

        exitCode.Should().Be(DbResetDefaults.ExitSafetyRefused);
        _restore.VerifyNoOtherCalls();
    }

    [Fact]
    public void Dispatch_MarkerQueryFails_ExceptionReachesCaller()
    {
        _probe
            .Setup(p => p.HasMarkerAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(SqlExceptionFactory.Create(18456, "Login failed."));

        var act = () => Dispatch(new RestoreVerb(), TestContext.Current.CancellationToken);

        act.Should().Throw<Microsoft.Data.SqlClient.SqlException>().Which.Number.Should().Be(18456);
        _restore.VerifyNoOtherCalls();
    }
}
