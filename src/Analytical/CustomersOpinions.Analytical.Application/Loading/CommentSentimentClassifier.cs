using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace CustomersOpinions.Analytical.Application.Loading;

public static partial class CommentSentimentClassifier
{
    private static readonly string[] NegativePhrases =
    {
        "no lo recomiendo", "no recomiendo", "no volveria", "no cumple", "no funciona",
        "no era lo que esperaba", "dejo de funcionar", "no resolvio"
    };

    private static readonly string[] NeutralPhrases =
    {
        "nada excepcional", "nada especial", "sin mayor novedad", "sin comentarios adicionales",
        "ni malo ni excelente", "lo basico"
    };

    private static readonly HashSet<string> PositiveWords = new(StringComparer.Ordinal)
    {
        "excelente", "encanta", "satisfecho", "satisfecha", "contento", "contenta", "recomiendo", "recomendable",
        "perfecto", "perfecta", "gran", "superior", "supero", "eficiente", "genial", "increible", "feliz"
    };

    private static readonly HashSet<string> NegativeWords = new(StringComparer.Ordinal)
    {
        "mala", "malo", "mal", "pesima", "pesimo", "danado", "danada", "decepcionado", "decepcionada",
        "insatisfecho", "insatisfecha", "rompio", "tardio", "lento", "defectuoso", "horrible", "terrible"
    };

    public static string Classify(string? comment)
    {
        if (string.IsNullOrWhiteSpace(comment))
            return OpinionClassifier.Unclassified;

        var text = Normalize(comment);
        var balance = 0;

        foreach (var phrase in NegativePhrases)
        {
            var padded = $" {phrase} ";
            balance -= Occurrences(text, padded);
            text = text.Replace(padded, " ", StringComparison.Ordinal);
        }

        foreach (var phrase in NeutralPhrases)
            text = text.Replace($" {phrase} ", " ", StringComparison.Ordinal);

        foreach (Match match in Word().Matches(text))
        {
            if (PositiveWords.Contains(match.Value))
                balance++;
            else if (NegativeWords.Contains(match.Value))
                balance--;
        }

        return balance switch
        {
            > 0 => OpinionClassifier.Positive,
            < 0 => OpinionClassifier.Negative,
            _ => OpinionClassifier.Neutral
        };
    }

    private static string Normalize(string comment)
    {
        var decomposed = comment.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                builder.Append(char.IsLetter(c) ? c : ' ');
        }

        return " " + Whitespace().Replace(builder.ToString(), " ").Trim() + " ";
    }

    private static int Occurrences(string text, string phrase)
    {
        var count = 0;
        var index = text.IndexOf(phrase, StringComparison.Ordinal);
        while (index >= 0)
        {
            count++;
            index = text.IndexOf(phrase, index + phrase.Length - 1, StringComparison.Ordinal);
        }

        return count;
    }

    [GeneratedRegex(@"\p{L}+")]
    private static partial Regex Word();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
