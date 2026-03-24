using AdventureWorks.Connections;
using AdventureWorks.Infrastructure.Persistence.DbContexts;
using AdventureWorks.Infrastructure.Persistence.Repositories;
using AdventureWorks.Models.Features.Production;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Diagnostics.CodeAnalysis;

namespace AdventureWorks.IntegrationTests.Persistence;

/// <summary>
/// Checks the product model description query against the columns and padded culture IDs of SQL Server,
/// using the AdventureWorks sample models. Only reads.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class ProductModelRepositoryDescriptionsSqlTests
{
    private const string SkipReason = "ConnectionStrings:AdventureWorks_Integration is not set.";
    private const int DescribedModelId = 19;
    private const int UndescribedModelId = 128;

    private static readonly string? ConnectionString = new ConfigurationBuilder()
        .AddUserSecrets(typeof(ProductModelRepositoryDescriptionsSqlTests).Assembly, optional: true)
        .AddEnvironmentVariables()
        .Build()
        .GetConnectionString(ConnectionNames.AdventureWorks_Integration);

    public static bool IsConfigured => !string.IsNullOrWhiteSpace(ConnectionString);

    [Fact(Skip = SkipReason, SkipUnless = nameof(IsConfigured))]
    public async Task GetDescriptionsAsync_returns_the_six_cultures_trimmed_and_in_order()
    {
        var result = await GetDescriptionsAsync(DescribedModelId, null);

        result.Select(x => x.Culture).Should().Equal("ar", "en", "fr", "he", "th", "zh-cht");
        result.Should().OnlyContain(x => x.Description.Length > 0);
    }

    [Fact(Skip = SkipReason, SkipUnless = nameof(IsConfigured))]
    public async Task GetDescriptionsAsync_matches_a_trimmed_culture_against_the_padded_column()
    {
        var result = await GetDescriptionsAsync(DescribedModelId, "fr");

        result.Should().ContainSingle().Which.Description.Should().StartWith("VTT de compétition");
    }

    [Fact(Skip = SkipReason, SkipUnless = nameof(IsConfigured))]
    public async Task GetDescriptionsAsync_returns_nothing_for_a_model_without_descriptions()
    {
        await using var context = CreateContext();
        var repository = new ProductModelRepository(context);

        var exists = await repository.ExistsAsync(UndescribedModelId, TestContext.Current.CancellationToken);
        var result = await repository.GetDescriptionsAsync(
            UndescribedModelId, null, TestContext.Current.CancellationToken);

        exists.Should().BeTrue();
        result.Should().BeEmpty();
    }

    private static async Task<IReadOnlyList<ProductModelDescriptionModel>> GetDescriptionsAsync(
        int productModelId,
        string? culture)
    {
        await using var context = CreateContext();

        return await new ProductModelRepository(context).GetDescriptionsAsync(
            productModelId, culture, TestContext.Current.CancellationToken);
    }

    private static AdventureWorksDbContext CreateContext() => new(
        new DbContextOptionsBuilder<AdventureWorksDbContext>()
            .UseSqlServer(ConnectionString, sqlOptions => sqlOptions.UseNetTopologySuite())
            .Options);
}
