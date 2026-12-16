using System.Text;

using EasyEnglish.Core.Language;

namespace EasyEnglish.Core.Notebook;

public static class TermNormalizer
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

        return TextRules.CollapseWhitespace(unified).ToLowerInvariant();
    }
}