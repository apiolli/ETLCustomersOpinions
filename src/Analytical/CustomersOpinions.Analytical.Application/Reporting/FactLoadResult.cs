namespace CustomersOpinions.Analytical.Application.Reporting;

public sealed record FactLoadResult(
    string FactName,
    string TableName,
    SourceStatus Status,
    int Read,
    int Inserted,
    int AlreadyLoaded,
    int Rejected,
    TimeSpan Elapsed,
    string Message)
{
    public static FactLoadResult Failed(string factName, string tableName, TimeSpan elapsed, string message) =>
        new(factName, tableName, SourceStatus.Failed, 0, 0, 0, 0, elapsed, message);
}
