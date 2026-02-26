using System.Globalization;

namespace AdventureWorks.API.libs.InternalHelpers;

/// <summary>
/// Reads date query values strictly, because <see cref="DateOnly"/> model binding also accepts other
/// formats and silently drops a time part.
/// </summary>
internal static class QueryDateParser
{
    /// <summary>
    /// Parses a <c>yyyy-MM-dd</c> query value.
    /// </summary>
    /// <param name="value">the raw query value; null means the filter was not supplied</param>
    /// <param name="date">the parsed date, or null when no value was supplied</param>
    /// <returns>false when a value was supplied in any other form</returns>
    internal static bool TryParse(string? value, out DateOnly? date)
    {
        date = null;

        if (value is null)
        {
            return true;
        }

        if (!DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            return false;
        }

        date = parsed;
        return true;
    }
}
