using Microsoft.Data.SqlClient;

namespace AdventureWorks.DatabaseSafety;

/// <summary>
/// Seam between <see cref="SqlSourceMarkerProbe"/> and <c>Microsoft.Data.SqlClient</c>, so the
/// probe can be tested without a live SQL Server.
/// </summary>
internal interface ISqlScalarReader
{
    /// <summary>
    /// Open, read a single value, dispose. May return <c>null</c> or <see cref="DBNull"/>.
    /// </summary>
    Task<object?> ScalarAsync(
        string connectionString,
        string sql,
        IReadOnlyList<SqlParameter> parameters,
        int commandTimeoutSeconds,
        CancellationToken ct);
}
