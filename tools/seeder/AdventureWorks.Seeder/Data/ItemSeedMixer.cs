namespace AdventureWorks.Seeder.Data;

/// <summary>
/// Gives each item its own random stream, using the SplitMix64 function.
/// </summary>
public static class ItemSeedMixer
{
    /// <summary>
    /// Builds the seed for the random stream of the item at <paramref name="index"/>.
    /// </summary>
    /// <remarks>
    /// <c>seed + index</c> would give seed 1, item 2 the same stream as seed 2, item 1.
    /// </remarks>
    public static int Mix(int seed, int index)
    {
        unchecked
        {
            var z = (((ulong)(uint)seed << 32) | (uint)index) + 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return (int)(z ^ (z >> 31));
        }
    }
}
