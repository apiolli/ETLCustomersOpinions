namespace CustomersOpinions.Analytical.Application.Reporting;

public sealed record FactLoadReport(DateTime StartedAt, TimeSpan Elapsed, IReadOnlyList<FactLoadResult> Results)
{
    public int TotalRead => Results.Sum(r => r.Read);
    public int TotalInserted => Results.Sum(r => r.Inserted);
    public int TotalAlreadyLoaded => Results.Sum(r => r.AlreadyLoaded);
    public int TotalRejected => Results.Sum(r => r.Rejected);

    public bool AnyFailed => Results.Any(r => r.Status == SourceStatus.Failed);
}
