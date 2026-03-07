namespace AdventureWorks.Seeder.Mangling;

/// <summary>
/// Changes values that must be unique, so that one target can be seeded twice.
/// </summary>
public interface IManglerService
{
    IReadOnlyDictionary<string, string> MangledValuesByOriginal { get; }

    /// <summary>
    /// Returns the value to store in a column that holds <paramref name="maxLength"/> characters.
    /// </summary>
    /// <exception cref="ArgumentException">The changed value is longer than <paramref name="maxLength"/>.</exception>
    string Mangle(string value, int maxLength);
}
