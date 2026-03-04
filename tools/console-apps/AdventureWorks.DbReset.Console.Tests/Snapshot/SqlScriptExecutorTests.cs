using AdventureWorks.DatabaseSafety.Tests;
using AdventureWorks.DbReset.Console.Snapshot.Internal;
using FluentAssertions;
using Xunit;

namespace AdventureWorks.DbReset.Console.Tests.Snapshot;

public sealed class SqlScriptExecutorTests
{
    public static TheoryData<string> CancellationExceptionKinds => new() { "Sql", "InvalidOperation" };

    [Theory]
    [MemberData(nameof(CancellationExceptionKinds))]
    public async Task TranslateCancellationAsync_TokenCancelled_ThrowsOperationCanceledWithOriginalInside(string kind)
    {
        var original = BuildException(kind);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        Func<Task> act = () => SqlScriptExecutor.TranslateCancellationAsync<int>(
            () => Task.FromException<int>(original),
            cts.Token);

        var thrown = await act.Should().ThrowAsync<OperationCanceledException>();
        thrown.Which.InnerException.Should().BeSameAs(original);
        thrown.Which.CancellationToken.Should().Be(cts.Token);
    }

    [Theory]
    [MemberData(nameof(CancellationExceptionKinds))]
    public async Task TranslateCancellationAsync_TokenNotCancelled_PropagatesOriginal(string kind)
    {
        var original = BuildException(kind);

        Func<Task> act = () => SqlScriptExecutor.TranslateCancellationAsync<int>(
            () => Task.FromException<int>(original),
            CancellationToken.None);

        var thrown = await act.Should().ThrowAsync<Exception>();
        thrown.Which.Should().BeSameAs(original);
    }

    private static Exception BuildException(string kind)
        => kind == "Sql"
            ? SqlExceptionFactory.Create(0, "Operation cancelled by user.")
            : new InvalidOperationException("Operation cancelled by user.");
}
