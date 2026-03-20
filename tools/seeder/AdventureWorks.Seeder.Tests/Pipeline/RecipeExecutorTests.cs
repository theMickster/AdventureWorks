using AdventureWorks.DatabaseSafety;
using AdventureWorks.Domain.Entities;
using AdventureWorks.Domain.Entities.Person;
using AdventureWorks.Seeder.Exceptions;
using AdventureWorks.Seeder.Pipeline;
using AdventureWorks.Seeder.Presets;
using AdventureWorks.Seeder.Registration;
using AdventureWorks.Seeder.Tests.Support;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace AdventureWorks.Seeder.Tests.Pipeline;

public sealed class RecipeExecutorTests
{
    private readonly List<string> _log = [];
    private readonly List<IReadOnlyList<BaseEntity>> _commits = [];
    private readonly List<int> _seeds = [];
    private readonly Mock<ISourceMarkerProbe> _probe = new();
    private readonly Mock<ICommitter> _committer = new();
    private readonly Dictionary<Type, int> _savedCounts = new() { [typeof(AddressEntity)] = 1 };

    public RecipeExecutorTests()
    {
        SetupMarker(present: false);
        _committer
            .Setup(c => c.CommitAsync(It.IsAny<SeederContext>(), It.IsAny<CancellationToken>()))
            .Callback<SeederContext, CancellationToken>((context, _) =>
            {
                _log.Add("commit");
                _commits.Add([.. context.PendingEntities]);
                _seeds.Add(context.Seed);
            })
            .ReturnsAsync(_savedCounts);
    }

    private void SetupMarker(bool present) =>
        _probe
            .Setup(p => p.HasMarkerAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback(() => _log.Add("guard"))
            .ReturnsAsync(present);

    private async Task<IReadOnlyDictionary<Type, int>> RunAsync(
        Recipe recipe,
        string connectionStringName = SeederTestConfiguration.E2EKey,
        bool allowSetting = false,
        bool allowForRun = false,
        int? seed = null,
        CancellationToken? ct = null)
    {
        var services = new ServiceCollection().AddSeeder(
            SeederTestConfiguration.Build(("DatabaseSafety:AllowDevDatabase", $"{allowSetting}")),
            new SeederRunOptions
            {
                TargetConnectionStringName = connectionStringName,
                AllowDevDatabaseForRun = allowForRun,
                Seed = seed,
            });
        services.AddSingleton(_probe.Object);
        services.AddSingleton(_committer.Object);

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<RecipeExecutor>()
            .RunAsync(recipe, ct ?? TestContext.Current.CancellationToken);
    }

    private Step Named(string name, Action<SeederContext>? action = null) => new(_log, name, action);

    private Recipe ThreeSteps(Action<SeederContext>? first = null, Action<SeederContext>? second = null) =>
        new RecipeBuilder("test")
            .AddStep(Named("first", first))
            .AddAsyncStep(Named("second", second))
            .AddStep(Named("third"))
            .Build();

    private static Recipe LoadSmallPreset() =>
        new PresetLoader(typeof(RecipeExecutorTests).Assembly, [FakeRecipe.Registration]).Load("unit-test.small");

    [Fact]
    public async Task RunAsync_MixedSteps_RunsGuardThenStepsInOrderThenCommitter()
    {
        await RunAsync(ThreeSteps());

        _log.Should().Equal("guard", "first", "second", "third", "commit");
    }

    [Fact]
    public async Task RunAsync_Succeeds_ReturnsTheCommittersCounts()
    {
        var counts = await RunAsync(ThreeSteps());

        counts.Should().BeSameAs(_savedCounts);
    }

    [Fact]
    public async Task RunAsync_StepsAddEntities_LaterStepsAndCommitterSeeThemInOrder()
    {
        var address = new AddressEntity();
        var phone = new PersonPhone();
        IReadOnlyList<AddressEntity> seenBySecond = [];

        await RunAsync(ThreeSteps(
            first: context =>
            {
                context.AddPendingEntity(address);
                context.AddPendingEntity(phone);
            },
            second: context => seenBySecond = [.. context.PendingEntities.OfType<AddressEntity>()]));

        seenBySecond.Should().ContainSingle().Which.Should().BeSameAs(address);
        _commits.Should().ContainSingle().Which.Should().Equal(address, phone);
    }

    [Fact]
    public async Task RunAsync_StepAddedAfterBuild_DoesNotRun()
    {
        var builder = new RecipeBuilder("test").AddStep(Named("first"));
        var recipe = builder.Build();
        builder.AddStep(Named("late"));

        await RunAsync(recipe);

        _log.Should().Equal("guard", "first", "commit");
    }

    [Fact]
    public async Task RunAsync_LoadedPreset_CommitsWhatItsRecipeAdds()
    {
        await RunAsync(LoadSmallPreset());

        _commits.Should().ContainSingle().Which.Should().HaveCount(5).And.AllBeOfType<AddressEntity>();
    }

    [Theory]
    [InlineData(7, 7)]
    [InlineData(0, 0)]
    [InlineData(null, 42)]
    public async Task RunAsync_LoadedPreset_RunSeedReplacesTheDefault(int? runSeed, int expected)
    {
        await RunAsync(LoadSmallPreset(), seed: runSeed);

        _seeds.Should().Equal(expected);
    }

    [Fact]
    public async Task RunAsync_MarkedTarget_ThrowsRuleKeyAndRunsNothing()
    {
        SetupMarker(present: true);

        var act = () => RunAsync(ThreeSteps());

        var thrown = await act.Should().ThrowAsync<UnsafeTargetException>();
        thrown.Which.RuleKey.Should().Be("Rule5_SourceMarkerOnTarget");
        thrown.Which.TargetConnectionStringName.Should().Be(SeederTestConfiguration.E2EKey);
        thrown.Which.Message.Should().NotContain("Trusted_Connection");
        _log.Should().Equal("guard");
    }

    [Theory]
    [InlineData(SeederTestConfiguration.DevKey, false, false)]
    [InlineData(SeederTestConfiguration.DevKey, true, false)]
    [InlineData(SeederTestConfiguration.DevKey, false, true)]
    [InlineData("adventureworks", false, false)]
    public async Task RunAsync_DevDatabaseWithoutBothOptIns_FailsRule1AndRunsNothing(
        string connectionStringName, bool allowSetting, bool allowForRun)
    {
        var act = () => RunAsync(ThreeSteps(), connectionStringName, allowSetting, allowForRun);

        (await act.Should().ThrowAsync<UnsafeTargetException>())
            .Which.RuleKey.Should().Be("Rule1_SameConnectionStringKey");
        _log.Should().BeEmpty();
    }

    [Fact]
    public async Task RunAsync_DevDatabaseWithBothOptIns_Runs()
    {
        await RunAsync(ThreeSteps(), SeederTestConfiguration.DevKey, allowSetting: true, allowForRun: true);

        _log.Should().Equal("first", "second", "third", "commit");
    }

    [Fact]
    public async Task RunAsync_SecondStepThrows_StopsAndNamesTheStep()
    {
        var failure = new FormatException("boom");

        var act = () => RunAsync(ThreeSteps(second: _ => throw failure));

        var thrown = (await act.Should().ThrowAsync<RecipeStepException>()).Which;
        thrown.RecipeName.Should().Be("test");
        thrown.StepName.Should().Be(nameof(Step));
        thrown.StepNumber.Should().Be(2);
        thrown.InnerException.Should().BeSameAs(failure);
        _log.Should().Equal("guard", "first", "second");
    }

    [Fact]
    public async Task RunAsync_StepThrowsCancellationOfItsOwn_IsReportedAsAStepFailure()
    {
        var act = () => RunAsync(ThreeSteps(first: _ => throw new OperationCanceledException()));

        await act.Should().ThrowAsync<RecipeStepException>();
        _log.Should().Equal("guard", "first");
    }

    [Fact]
    public async Task RunAsync_CancelledDuringFirstStep_RunsNothingElse()
    {
        using var cts = new CancellationTokenSource();

        var act = () => RunAsync(ThreeSteps(first: _ => cts.Cancel()), ct: cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        _log.Should().Equal("guard", "first");
    }

    [Fact]
    public async Task RunAsync_CancelledDuringLastStep_DoesNotCommit()
    {
        using var cts = new CancellationTokenSource();
        var recipe = new RecipeBuilder("test").AddStep(Named("only", _ => cts.Cancel())).Build();

        var act = () => RunAsync(recipe, ct: cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        _log.Should().Equal("guard", "only");
    }

    /// <summary>
    /// Logs its name, so one list shows the order of a whole run. It works as either kind of step.
    /// </summary>
    private sealed class Step(List<string> log, string name, Action<SeederContext>? action) : IStep, IAsyncStep
    {
        public void Execute(SeederContext context)
        {
            log.Add(name);
            action?.Invoke(context);
        }

        public Task ExecuteAsync(SeederContext context, CancellationToken ct)
        {
            Execute(context);
            return Task.CompletedTask;
        }
    }
}
