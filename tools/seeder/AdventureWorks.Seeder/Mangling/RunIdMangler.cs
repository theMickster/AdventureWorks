using System.Collections.ObjectModel;
using System.Security.Cryptography;

namespace AdventureWorks.Seeder.Mangling;

/// <summary>
/// Adds a random run ID to each value. For an email address, the ID goes before the <c>@</c>.
/// </summary>
public sealed class RunIdMangler : IManglerService
{
    private const string RunIdCharacters = "abcdefghijklmnopqrstuvwxyz0123456789";

    private const int RunIdLength = 8;

    // The only random value in the seeder; every generator is repeatable.
    private readonly string _runId = RandomNumberGenerator.GetString(RunIdCharacters, RunIdLength);

    private readonly Dictionary<string, string> _mangledValuesByOriginal = new(StringComparer.Ordinal);

    public RunIdMangler()
    {
        MangledValuesByOriginal = new ReadOnlyDictionary<string, string>(_mangledValuesByOriginal);
    }

    public IReadOnlyDictionary<string, string> MangledValuesByOriginal { get; }

    public string Mangle(string value, int maxLength)
    {
        ArgumentNullException.ThrowIfNull(value);

        var at = value.LastIndexOf('@');
        var mangled = value.Insert(at < 0 ? value.Length : at, $"-{_runId}");

        // Cutting the value short could make two values the same.
        if (mangled.Length > maxLength)
        {
            throw new ArgumentException(
                $"The mangled value is {mangled.Length} characters, over the maximum length of {maxLength}.",
                nameof(value));
        }

        _mangledValuesByOriginal[value] = mangled;
        return mangled;
    }
}
