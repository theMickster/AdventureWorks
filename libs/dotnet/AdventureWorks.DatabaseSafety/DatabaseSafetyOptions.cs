namespace AdventureWorks.DatabaseSafety;

/// <summary>
/// The settings the safety rules read. Each tool binds it from its own configuration section.
/// </summary>
public sealed record DatabaseSafetyOptions
{
    /// <summary>
    /// Name of the <c>ConnectionStrings</c> entry that points at the read-only source database.
    /// </summary>
    public string SnapshotSource { get; init; } = string.Empty;

    /// <summary>
    /// Regex matched against the target database name (<c>InitialCatalog</c>), not the
    /// configuration key. Drives Rule #4.
    /// </summary>
    public string TargetNamePattern { get; init; } = string.Empty;

    /// <summary>
    /// Extended property that brands a database as a source. Drives Rule #5.
    /// </summary>
    public SourceMarkerOptions SourceMarker { get; init; } = new();

    /// <summary>
    /// One of the two values <see cref="DatabaseTargetGuard"/> needs before it accepts
    /// <see cref="SnapshotSource"/> as a target. <see cref="DualRoleSafetyValidator"/> ignores it.
    /// </summary>
    public bool AllowDevDatabase { get; init; }
}
