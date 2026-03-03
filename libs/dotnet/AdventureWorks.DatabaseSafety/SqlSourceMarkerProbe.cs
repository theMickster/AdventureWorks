using Microsoft.Data.SqlClient;

namespace AdventureWorks.DatabaseSafety;

/// <summary>
/// Real (non-stub) implementation of <see cref="ISourceMarkerProbe"/>. Reads
/// <c>sys.extended_properties</c> on the target database and reports whether the configured
/// source-role property is present.
/// </summary>
/// <remarks>
/// <para>
/// <b>Fail-closed:</b> a <see cref="SqlException"/> propagates to the caller — except for SQL
/// error 4060 ("cannot open database"), which means the target database does not yet exist on
/// this instance. A non-existent database cannot carry the source marker, so the method returns
/// <c>false</c> and lets the restore proceed to create it. All other <see cref="SqlException"/>
/// values propagate so the validator never silently degrades to "no marker" for ambiguous
/// failures (network, permissions, timeouts).
/// </para>
/// <para>
/// <b>Cancellation:</b> once the caller's token is cancelled, a <see cref="SqlException"/> or
/// <see cref="InvalidOperationException"/> from the query is rethrown as
/// <see cref="OperationCanceledException"/> with the original as the inner exception.
/// </para>
/// </remarks>
public sealed class SqlSourceMarkerProbe : ISourceMarkerProbe
{
    private const int CommandTimeoutSeconds = 30;
    private readonly ISqlScalarReader _reader;

    public SqlSourceMarkerProbe()
        : this(new SqlScalarReader())
    {
    }

    internal SqlSourceMarkerProbe(ISqlScalarReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        _reader = reader;
    }

    public async Task<bool> HasMarkerAsync(
        string connectionString,
        string property,
        string value,
        CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentException.ThrowIfNullOrWhiteSpace(property);
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        const string sql = """
            SELECT 1
            FROM sys.extended_properties
            WHERE class = 0 AND major_id = 0 AND minor_id = 0
              AND [name] = @property
              AND CAST([value] AS NVARCHAR(MAX)) = @value
            """;

        var parameters = new[]
        {
            new SqlParameter("@property", property),
            new SqlParameter("@value", value),
        };

        object? scalar;
        try
        {
            scalar = await _reader.ScalarAsync(connectionString, sql, parameters, CommandTimeoutSeconds, ct);
        }
        // SqlClient can report a cancelled call as either type: https://github.com/dotnet/SqlClient/issues/26
        // Must precede the 4060 filter so a cancelled check never answers "no marker".
        catch (Exception ex) when (ct.IsCancellationRequested && ex is SqlException or InvalidOperationException)
        {
            throw new OperationCanceledException("The source marker query was cancelled.", ex, ct);
        }
        catch (SqlException ex) when (ex.Number == 4060)
        {
            // Target database does not exist on this instance. A non-existent DB cannot carry
            // the source marker — return false so the validator clears Rule #5 and the restore
            // proceeds to create the database.
            return false;
        }

        return scalar is not null and not DBNull;
    }
}
