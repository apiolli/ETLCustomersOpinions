using System.Diagnostics;
using CustomersOpinions.Analytical.Application.Abstractions.Loading;
using CustomersOpinions.Analytical.Application.Reporting;
using Microsoft.Extensions.Logging;

namespace CustomersOpinions.Analytical.Application.Loading;

public sealed class FactLoadPipeline : IFactLoadPipeline
{
    private readonly IReadOnlyList<IFactLoader> _loaders;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<FactLoadPipeline> _logger;

    public FactLoadPipeline(IEnumerable<IFactLoader> loaders, TimeProvider timeProvider, ILogger<FactLoadPipeline> logger)
    {
        _loaders = loaders.OrderBy(l => l.Order).ToList();
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<FactLoadReport> RunAsync(CancellationToken cancellationToken)
    {
        var startedAt = _timeProvider.GetLocalNow().DateTime;
        var stopwatch = Stopwatch.StartNew();
        _logger.LogInformation("Loading {Count} fact tables...", _loaders.Count);

        var results = new List<FactLoadResult>(_loaders.Count);
        foreach (var loader in _loaders)
        {
            var result = await RunLoaderAsync(loader, cancellationToken);
            results.Add(result);
            if (result.Status == SourceStatus.Failed)
            {
                _logger.LogWarning("Remaining fact tables skipped because {Table} failed", loader.TableName);
                break;
            }
        }

        stopwatch.Stop();
        var report = new FactLoadReport(startedAt, stopwatch.Elapsed, results);
        _logger.LogDebug("Fact load finished in {Elapsed}: read {Read}, inserted {Inserted}, already loaded {AlreadyLoaded}, rejected {Rejected}",
            report.Elapsed, report.TotalRead, report.TotalInserted, report.TotalAlreadyLoaded, report.TotalRejected);
        return report;
    }

    private async Task<FactLoadResult> RunLoaderAsync(IFactLoader loader, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            var result = await loader.LoadAsync(cancellationToken);
            if (result.Status == SourceStatus.Failed)
                _logger.LogError("{Table} failed: {Message}", loader.TableName, result.Message);
            else
                _logger.LogDebug("{Table}: read {Read}, inserted {Inserted}, already loaded {AlreadyLoaded}, rejected {Rejected}",
                    loader.TableName, result.Read, result.Inserted, result.AlreadyLoaded, result.Rejected);
            return result;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Table} failed with an unexpected error", loader.TableName);
            return FactLoadResult.Failed(loader.FactName, loader.TableName, stopwatch.Elapsed,
                $"Unexpected error: {ex.Message}");
        }
    }
}
