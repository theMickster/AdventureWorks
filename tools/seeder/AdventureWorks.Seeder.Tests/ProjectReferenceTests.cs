using FluentAssertions;
using Xunit;

namespace AdventureWorks.Seeder.Tests;

public sealed class ProjectReferenceTests
{
    [Fact]
    public void Seeder_DoesNotReferenceTheApi()
    {
        // The compiler drops unused references from assembly metadata, so GetReferencedAssemblies() can miss a
        // project reference. MSBuild copies every directly or indirectly referenced project here.
        var outputFiles = Directory.GetFiles(AppContext.BaseDirectory, "*.dll").Select(Path.GetFileName).ToList();

        // Without these two, the check below would pass in a folder that receives no referenced projects.
        outputFiles.Should().Contain("AdventureWorks.Seeder.dll");
        outputFiles.Should().Contain("AdventureWorks.Infrastructure.Persistence.dll");

        outputFiles.Should().NotContain("AdventureWorks.API.dll");
    }
}
