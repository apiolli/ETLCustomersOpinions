using System.Diagnostics;
using CustomersOpinions.Analytical.Application.Abstractions.Loading;
using CustomersOpinions.Analytical.Application.Reporting;
using CustomersOpinions.Analytical.Infrastructure.Configuration;
using CustomersOpinions.Analytical.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CustomersOpinions.Analytical.Infrastructure.Loading.Base;

public sealed record FactCounts(int Read, int Inserted, int AlreadyLoaded, int Rejected, string Message = "");

public abstract class FactLoaderBase : SqlLoaderBase, IFactLoader
{
    private const int RejectionsLoggedOneByOne = 20;

    private int _loggedRejections;

    protected FactLoaderBase(IDbConnectionFactory connections, IOptions<FactLoadOptions> options, ILogger logger)
        : base(connections, options.Value.CommandTimeoutSeconds, logger) => Options = options.Value;

    public abstract string FactName { get; }

    public abstract string TableName { get; }

    public abstract int Order { get; }

    protected FactLoadOptions Options { get; }

    public async Task<FactLoadResult> LoadAsync(CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        _loggedRejections = 0;
        try
        {
            var counts = await InTransactionAsync((connection, transaction) =>
                LoadCoreAsync(connection, transaction, cancellationToken), cancellationToken);
            stopwatch.Stop();

            if (_loggedRejections > RejectionsLoggedOneByOne)
                Logger.LogWarning("{Table}: {Count} rows rejected in total", TableName, counts.Rejected);

            var status = counts.Rejected > 0 ? SourceStatus.CompletedWithRejections : SourceStatus.Succeeded;
            return new FactLoadResult(FactName, TableName, status, counts.Read, counts.Inserted,
                counts.AlreadyLoaded, counts.Rejected, stopwatch.Elapsed, counts.Message);
        }
        catch (SqlException ex)
        {
            return FactLoadResult.Failed(FactName, TableName, stopwatch.Elapsed, $"SQL error {ex.Number}: {ex.Message}");
        }
    }

    protected abstract Task<FactCounts> LoadCoreAsync(SqlConnection connection, SqlTransaction transaction,
        CancellationToken cancellationToken);

    protected void LogRejection(string sourceId, string reason)
    {
        if (++_loggedRejections <= RejectionsLoggedOneByOne)
            Logger.LogWarning("{Table}: opinion {Id} rejected ({Reason})", TableName, sourceId, reason);
    }
}
