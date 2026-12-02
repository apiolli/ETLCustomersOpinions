using CustomersOpinions.Analytical.Application.Reporting;

namespace CustomersOpinions.Analytical.Application.Abstractions.Loading;

public interface IFactLoader
{
    string FactName { get; }

    string TableName { get; }

    int Order { get; }

    Task<FactLoadResult> LoadAsync(CancellationToken cancellationToken);
}
