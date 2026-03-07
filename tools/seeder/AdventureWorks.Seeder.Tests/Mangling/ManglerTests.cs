using AdventureWorks.Seeder.Mangling;
using FluentAssertions;
using Xunit;

namespace AdventureWorks.Seeder.Tests.Mangling;

public sealed class ManglerTests
{
    private const string Domain = "@adventure-works.example";
    private const string Email = "ana" + Domain;

    [Fact]
    public void Mangle_TwoRuns_GiveDifferentAddressesAtTheSameDomain()
    {
        var first = new RunIdMangler().Mangle(Email, 50);
        var second = new RunIdMangler().Mangle(Email, 50);

        first.Should().NotBe(second);
        first.Should().MatchRegex("^ana-[a-z0-9]{8}@adventure-works\\.example$");
        second.Should().MatchRegex("^ana-[a-z0-9]{8}@adventure-works\\.example$");
    }

    [Fact]
    public void Mangle_SameValueTwiceInOneRun_IsConsistentAndMappedOnce()
    {
        var mangler = new RunIdMangler();

        var first = mangler.Mangle(Email, 50);
        var second = mangler.Mangle(Email, 50);

        second.Should().Be(first);
        mangler.MangledValuesByOriginal.Should().ContainSingle().Which.Should().Be(new KeyValuePair<string, string>(Email, first));
    }

    [Fact]
    public void Mangle_ValueWithoutAt_AppendsTheRunId()
    {
        new RunIdMangler().Mangle("Bike Shop", 50).Should().MatchRegex("^Bike Shop-[a-z0-9]{8}$");
    }

    [Fact]
    public void Mangle_ResultTooLong_ThrowsWithTheMaximumAndMapsNothing()
    {
        var email = new string('a', 48 - Domain.Length) + Domain;
        var mangler = new RunIdMangler();

        var act = () => mangler.Mangle(email, 50);

        act.Should().Throw<ArgumentException>().WithMessage("*maximum length of 50*");
        mangler.MangledValuesByOriginal.Should().BeEmpty();
    }

    [Fact]
    public void Mangle_SameValueForAShorterColumn_Throws()
    {
        var mangler = new RunIdMangler();
        mangler.Mangle(Email, 50);

        var act = () => mangler.Mangle(Email, 20);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Mangle_ManglingOff_ReturnsTheValueAndMapsNothing()
    {
        var mangler = new DisabledMangler();

        mangler.Mangle(Email, 50).Should().Be(Email);
        mangler.MangledValuesByOriginal.Should().BeEmpty();
    }
}
