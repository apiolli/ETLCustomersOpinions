using System.Data;
using CustomersOpinions.Analytical.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;

namespace CustomersOpinions.Analytical.Infrastructure.Loading.Base;

public abstract class SqlLoaderBase
{
    private readonly IDbConnectionFactory _connections;

    protected SqlLoaderBase(IDbConnectionFactory connections, int commandTimeoutSeconds, ILogger logger)
    {
        _connections = connections;
        CommandTimeoutSeconds = commandTimeoutSeconds;
        Logger = logger;
    }

    protected int CommandTimeoutSeconds { get; }

    protected ILogger Logger { get; }

    protected async Task<T> InTransactionAsync<T>(Func<SqlConnection, SqlTransaction, Task<T>> work,
        CancellationToken cancellationToken)
    {
        await using var connection = (SqlConnection)_connections.Create(ConnectionNames.AnalyticalDb);
        await connection.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);

        var result = await work(connection, transaction);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    protected SqlCommand Procedure(SqlConnection connection, SqlTransaction transaction, string name)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = name;
        command.CommandTimeout = CommandTimeoutSeconds;
        return command;
    }

    protected async Task<List<T>> QueryAsync<T>(SqlConnection connection, SqlTransaction transaction, string sql,
        Func<SqlDataReader, T> map, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.CommandTimeout = CommandTimeoutSeconds;

        var rows = new List<T>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            rows.Add(map(reader));
        return rows;
    }

    protected async Task<int> ExecuteAsync(SqlConnection connection, SqlTransaction transaction, string sql,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.CommandTimeout = CommandTimeoutSeconds;
        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    protected async Task<int> CountAsync(SqlConnection connection, SqlTransaction transaction, string table,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"select count(*) from {table};";
        command.CommandTimeout = CommandTimeoutSeconds;
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
    }

    protected static string? Text(SqlDataReader reader, int ordinal) =>
        reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);

    protected static string Clip(string? value, int maxLength, string fallback)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            return fallback;
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }

    protected static bool Flag(string? value) =>
        value?.Trim() is "1" or "true" or "True" or "TRUE";
}
