using AdventureWorks.DatabaseSafety;
using AdventureWorks.DbReset.Console.Configuration;
using AdventureWorks.DbReset.Console.Libs;
using Autofac;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace AdventureWorks.DbReset.Console.Tests.Configuration;

public sealed class AutofacBootstrapperTests
{
    [Fact]
    public void Build_RegistersSafetyOptionsFromTheBoundDbResetOptions()
    {
        var options = new DbResetOptions
        {
            SnapshotSource = "Source",
            TargetNamePattern = "^Target$",
            SourceMarker = new SourceMarkerOptions { Property = "custom.role", Value = "custom-source" },
        };

        using var container = AutofacBootstrapper.Build(
            new ConfigurationBuilder().Build(), options, repoRoot: AppContext.BaseDirectory);

        var safetyOptions = container.Resolve<DatabaseSafetyOptions>();
        safetyOptions.SnapshotSource.Should().Be("Source");
        safetyOptions.TargetNamePattern.Should().Be("^Target$");
        safetyOptions.SourceMarker.Should().BeSameAs(options.SourceMarker);
    }
}
