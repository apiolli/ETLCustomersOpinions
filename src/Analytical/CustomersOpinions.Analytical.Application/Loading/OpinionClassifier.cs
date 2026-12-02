namespace CustomersOpinions.Analytical.Application.Loading;

public static class OpinionClassifier
{
    public const string Positive = "Positiva";
    public const string Neutral = "Neutra";
    public const string Negative = "Negativa";
    public const string Unclassified = "Sin clasificar";

    private static readonly string[] Known = { Positive, Neutral, Negative };

    public static string Classify(string? label, byte? score)
    {
        var match = Known.FirstOrDefault(k => string.Equals(k, label?.Trim(), StringComparison.OrdinalIgnoreCase));
        return match ?? FromScore(score);
    }

    public static string FromScore(byte? score) => score switch
    {
        >= 4 => Positive,
        3 => Neutral,
        1 or 2 => Negative,
        _ => Unclassified
    };
}
