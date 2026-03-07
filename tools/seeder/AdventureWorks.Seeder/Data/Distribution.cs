namespace AdventureWorks.Seeder.Data;

/// <summary>
/// Splits a number of items between values by share, so that the same index always gets the same value.
/// </summary>
/// <typeparam name="T">The type of the values being distributed.</typeparam>
public sealed class Distribution<T>
{
    private readonly (T Value, decimal Share)[] _buckets;

    /// <summary>
    /// Creates a distribution from value and share pairs, where 50% is <c>0.5m</c>.
    /// </summary>
    /// <exception cref="ArgumentException">A share is negative, or the shares do not total exactly 1.</exception>
    public Distribution(params (T Value, decimal Share)[] buckets)
    {
        ArgumentNullException.ThrowIfNull(buckets);

        if (buckets.Any(b => b.Share < 0))
        {
            throw new ArgumentException("Shares must not be negative.", nameof(buckets));
        }

        var total = buckets.Sum(b => b.Share);
        if (total != 1m)
        {
            throw new ArgumentException($"Shares must total 1, but total {total}.", nameof(buckets));
        }

        _buckets = [.. buckets];
    }

    /// <summary>
    /// Returns the value for the item at <paramref name="index"/> out of <paramref name="total"/> items.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is outside 0 to <paramref name="total"/> - 1.</exception>
    public T Select(int index, int total)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(total);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, total);

        var end = 0;
        return GetCounts(total).First(bucket => index < (end += bucket.Count)).Value;
    }

    /// <summary>
    /// Returns how many of <paramref name="total"/> items each value gets, in the order the pairs were given.
    /// Items left over from rounding go to the largest fractions, and ties go to the pair listed first.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="total"/> is negative.</exception>
    public IReadOnlyList<(T Value, int Count)> GetCounts(int total)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(total);

        var exact = _buckets.Select(b => total * b.Share).ToArray();
        var counts = exact.Select(e => (int)decimal.Floor(e)).ToArray();
        var leftOver = total - counts.Sum();

        // OrderByDescending is stable, which is what settles ties.
        foreach (var i in Enumerable.Range(0, exact.Length).OrderByDescending(i => exact[i] - counts[i]).Take(leftOver))
        {
            counts[i]++;
        }

        return _buckets.Select((b, i) => (b.Value, counts[i])).ToArray();
    }
}
