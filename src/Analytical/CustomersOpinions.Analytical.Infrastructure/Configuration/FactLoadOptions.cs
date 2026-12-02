using System.ComponentModel.DataAnnotations;

namespace CustomersOpinions.Analytical.Infrastructure.Configuration;

public sealed class FactLoadOptions
{
    public const string SectionName = "FactLoad";

    [Range(1, 3600)]
    public int CommandTimeoutSeconds { get; set; } = 120;

    [Range(1, 100_000)]
    public int BatchSize { get; set; } = 1000;
}
