using CustomersOpinions.Analytical.Domain.DataWarehouse.Dimensions;

namespace CustomersOpinions.Analytical.Infrastructure.Loading;

internal static class ChannelCatalog
{
    public const string Survey = "Survey";
    public const string WebReview = "WebReview";
    public const string Social = "Social";

    public static DimChannel For(string kind, string? platform) => kind switch
    {
        Survey => new DimChannel { Channel = "Encuesta interna", Platform = "Formulario interno", SourceType = "Archivo CSV" },
        WebReview => new DimChannel { Channel = "Reseña web", Platform = "Sitio web", SourceType = "BD relacional" },
        _ => new DimChannel { Channel = "Red social", Platform = Normalize(platform), SourceType = "API REST" }
    };

    public static string Key(string channel, string platform, string sourceId) => $"{channel}|{platform}|{sourceId}";

    private static string Normalize(string? platform)
    {
        var trimmed = platform?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            return "Desconocida";
        return trimmed.Length <= 30 ? trimmed : trimmed[..30];
    }
}
