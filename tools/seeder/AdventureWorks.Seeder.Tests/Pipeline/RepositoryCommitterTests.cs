using AdventureWorks.Application.PersistenceContracts.Repositories;
using AdventureWorks.Domain.Entities;
using AdventureWorks.Domain.Entities.Person;
using AdventureWorks.Seeder.Exceptions;
using AdventureWorks.Seeder.Mangling;
using AdventureWorks.Seeder.Pipeline;
using AdventureWorks.Seeder.Registration;
using AdventureWorks.Seeder.Tests.Support;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace AdventureWorks.Seeder.Tests.Pipeline;

public sealed class RepositoryCommitterTests
{
    private readonly List<BaseEntity> _saved = [];
    private readonly Mock<IAsyncRepository<AddressEntity>> _addresses = new();
    private readonly Mock<IAsyncRepository<PersonPhone>> _phones = new();

    public RepositoryCommitterTests()
    {
        _addresses
            .Setup(r => r.AddAsync(It.IsAny<AddressEntity>(), It.IsAny<CancellationToken>()))
            .Callback<AddressEntity, CancellationToken>((entity, _) => _saved.Add(entity))
            .ReturnsAsync((AddressEntity entity, CancellationToken _) => entity);
        _phones
            .Setup(r => r.AddAsync(It.IsAny<PersonPhone>(), It.IsAny<CancellationToken>()))
            .Callback<PersonPhone, CancellationToken>((entity, _) => _saved.Add(entity))
            .ReturnsAsync((PersonPhone entity, CancellationToken _) => entity);
    }

    private async Task<IReadOnlyDictionary<Type, int>> CommitAsync(CancellationToken ct, params BaseEntity[] entities)
    {
        var services = new ServiceCollection().AddSeeder(
            SeederTestConfiguration.Build(),
            new SeederRunOptions { TargetConnectionStringName = SeederTestConfiguration.E2EKey });
        services.AddSingleton(_addresses.Object);
        services.AddSingleton(_phones.Object);

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        var context = new SeederContext(seed: 0, new DisabledMangler());
        foreach (var entity in entities)
        {
            context.AddPendingEntity(entity);
        }

        return await scope.ServiceProvider.GetRequiredService<ICommitter>().CommitAsync(context, ct);
    }

    [Fact]
    public async Task CommitAsync_TwoTypes_SavesInTheOrderAddedAndCountsEachType()
    {
        BaseEntity[] entities = [new AddressEntity(), new PersonPhone(), new AddressEntity()];

        var counts = await CommitAsync(TestContext.Current.CancellationToken, entities);

        _saved.Should().Equal(entities);
        counts.Should().BeEquivalentTo(new Dictionary<Type, int>
        {
            [typeof(AddressEntity)] = 2,
            [typeof(PersonPhone)] = 1,
        });
    }

    [Fact]
    public async Task CommitAsync_SecondTypeHasNoRepository_ThrowsNamingItAndSavesNothing()
    {
        var act = () => CommitAsync(TestContext.Current.CancellationToken, new AddressEntity(), new PersonEntity());

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage($"*{nameof(PersonEntity)}*");
        _saved.Should().BeEmpty();
    }

    [Fact]
    public async Task CommitAsync_ThirdSaveFails_ThrowsTypeAndCountsAndStops()
    {
        var failing = new AddressEntity();
        var failure = new FormatException("boom");
        _addresses.Setup(r => r.AddAsync(failing, It.IsAny<CancellationToken>())).ThrowsAsync(failure);

        var act = () => CommitAsync(
            TestContext.Current.CancellationToken, new AddressEntity(), new PersonPhone(), failing, new PersonPhone());

        var thrown = (await act.Should().ThrowAsync<CommitException>()).Which;
        thrown.EntityType.Should().Be<AddressEntity>();
        thrown.SavedCounts.Should().BeEquivalentTo(new Dictionary<Type, int>
        {
            [typeof(AddressEntity)] = 1,
            [typeof(PersonPhone)] = 1,
        });
        thrown.Message.Should().Contain("AddressEntity 1").And.Contain("PersonPhone 1");
        thrown.InnerException.Should().BeSameAs(failure);
        _saved.Should().HaveCount(2);
    }

    [Fact]
    public async Task CommitAsync_CancelledDuringASaveThatThrowsAnotherException_ThrowsCancellationWithCounts()
    {
        using var cts = new CancellationTokenSource();
        var failing = new AddressEntity();
        var failure = new FormatException("cancelled command");
        _addresses
            .Setup(r => r.AddAsync(failing, It.IsAny<CancellationToken>()))
            .Callback(cts.Cancel)
            .ThrowsAsync(failure);

        var act = () => CommitAsync(cts.Token, new PersonPhone(), failing);

        var thrown = (await act.Should().ThrowAsync<OperationCanceledException>()).Which;
        thrown.Message.Should().Contain("PersonPhone 1");
        thrown.InnerException.Should().BeSameAs(failure);
        thrown.CancellationToken.Should().Be(cts.Token);
    }
}
