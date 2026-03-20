namespace AdventureWorks.Seeder.Exceptions;

/// <summary>
/// A preset could not be loaded, so there is no recipe to run.
/// </summary>
public sealed class PresetException : InvalidOperationException
{
    public PresetException(string presetName, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        PresetName = presetName;
    }

    public string PresetName { get; }
}
