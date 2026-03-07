using System.Collections.ObjectModel;

namespace AdventureWorks.Seeder.Mangling;

/// <summary>
/// Leaves every value unchanged, for runs without mangling.
/// </summary>
public sealed class DisabledMangler : IManglerService
{
    public IReadOnlyDictionary<string, string> MangledValuesByOriginal => ReadOnlyDictionary<string, string>.Empty;

    public string Mangle(string value, int maxLength)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value;
    }
}
