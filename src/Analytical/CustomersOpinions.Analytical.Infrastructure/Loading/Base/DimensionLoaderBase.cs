using System.Diagnostics;
using CustomersOpinions.Analytical.Application.Abstractions.Loading;
using CustomersOpinions.Analytical.Application.Reporting;
using CustomersOpinions.Analytical.Infrastructure.Configuration;
using CustomersOpinions.Analytical.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CustomersOpinions.Analytical.Infrastructure.Loading.Base;

public abstract class DimensionLoaderBase : SqlLoaderBase, IDimensionLoader
{
    protected DimensionLoaderBase(IDbConnectionFactory connections, IOptions<DimensionLoadOptions> options, ILogger logger)
        : base(connections, options.Value.CommandTimeoutSeconds, logger) => Options = options.Value;

    public abstract string DimensionName { get; }

    public abstract string TableName { get; }

    public abstract int Order { get; }

    protected DimensionLoadOptions Options { get; }

    public async Task<DimensionLoadResult> LoadAsync(CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            var counts = await InTransactionAsync((connection, transaction) =>
                LoadCoreAsync(connection, transaction, cancellationToken), cancellationToken);
            stopwatch.Stop();

            var status = counts.Rejected > 0 ? SourceStatus.CompletedWithRejections : SourceStatus.Succeeded;
            return new DimensionLoadResult(DimensionName, TableName, status, counts.Read, counts.Inserted,
                counts.Updated, counts.Unchanged, counts.Rejected, stopwatch.Elapsed, counts.Message);
        }
        catch (SqlException ex)
        {
            return DimensionLoadResult.Failed(DimensionName, TableName, stopwatch.Elapsed,
                $"SQL error {ex.Number}: {ex.Message}");
        }
    }

    protected abstract Task<LoadCounts> LoadCoreAsync(SqlConnection connection, SqlTransaction transaction,
        CancellationToken cancellationToken);

    protected Task<int> CountAsync(SqlConnection connection, SqlTransaction transaction, CancellationToken cancellationToken) =>
        CountAsync(connection, transaction, TableName, cancellationToken);
}
