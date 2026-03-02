using Microsoft.Data.SqlClient;

namespace AdventureWorks.DatabaseSafety;

internal sealed class SqlScalarReader : ISqlScalarReader
{
    public async Task<object?> ScalarAsync(
        string connectionString,
        string sql,
        IReadOnlyList<SqlParameter> parameters,
        int commandTimeoutSeconds,
        CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);
        ArgumentNullException.ThrowIfNull(parameters);

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        cmd.CommandTimeout = commandTimeoutSeconds;
        foreach (var parameter in parameters)
        {
            cmd.Parameters.Add(parameter);
        }

        return await cmd.ExecuteScalarAsync(ct);
    }
}
