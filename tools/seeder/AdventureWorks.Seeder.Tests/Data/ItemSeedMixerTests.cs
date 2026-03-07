using AdventureWorks.Seeder.Data;
using FluentAssertions;
using Xunit;

namespace AdventureWorks.Seeder.Tests.Data;

public sealed class ItemSeedMixerTests
{
    // Computed with a separate implementation of SplitMix64, so a change to Mix cannot move them unnoticed.
    [Theory]
    [InlineData(1, 2, -1806667742)]
    [InlineData(2, 1, -443245495)]
    [InlineData(42, 7, 425796879)]
    public void Mix_KnownSeedAndIndex_ReturnsPinnedValue(int seed, int index, int expected)
    {
        ItemSeedMixer.Mix(seed, index).Should().Be(expected);
    }

    [Fact]
    public void Mix_SameSeedAndIndex_ReturnsSameValue()
    {
        ItemSeedMixer.Mix(7, 3).Should().Be(ItemSeedMixer.Mix(7, 3));
    }

    [Fact]
    public void Mix_NeighbouringSeeds_DoNotOverlap()
    {
        var pairs = from s in Enumerable.Range(0, 100)
                    from i in Enumerable.Range(0, 100)
                    select (Seed: s, Index: i);

        pairs.Where(p => ItemSeedMixer.Mix(p.Seed, p.Index + 1) == ItemSeedMixer.Mix(p.Seed + 1, p.Index))
            .Should().BeEmpty();
    }
}
