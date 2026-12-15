using System.Text;
using System.Text.RegularExpressions;

namespace EasyEnglish.Core.Notebook;

public static partial class TermNormalizer
{
    public static string Normalize(string term)
    {
        ArgumentNullException.ThrowIfNull(term);

        string unified = term
            .Replace('’', '\'')
            .Replace('‘', '\'')
            .Replace('“', '"')
            .Replace('”', '"')
            .Normalize(NormalizationForm.FormC);

        return Whitespace().Replace(unified, " ").Trim().ToLowerInvariant();
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}