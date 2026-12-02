using CustomersOpinions.Analytical.Application.Reporting;

namespace CustomersOpinions.Analytical.Application.Abstractions.Loading;

public interface IFactLoadPipeline
{
    Task<FactLoadReport> RunAsync(CancellationToken cancellationToken);
}
