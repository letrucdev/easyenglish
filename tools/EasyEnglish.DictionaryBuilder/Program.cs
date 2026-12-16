using System.Text.Json;
using System.Text.RegularExpressions;

using EasyEnglish.Core.Dictionary;

// Converts the kaikki.org extract of English entries in Vietnamese Wiktionary (CC BY-SA) and the ECDICT
// lemma list (MIT) into the read-only dictionary file the app ships with. See tools/build-dictionary.ps1.
if (args.Length != 3)
{
    Console.Error.WriteLine("Usage: EasyEnglish.DictionaryBuilder <kaikki-english.jsonl> <lemma.en.txt> <output.db>");
    return 1;
}

(string wiktionaryFile, string lemmaFile, string outputFile) = (args[0], args[1], args[2]);
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputFile))!);

int entries = 0;
int forms = 0;
using (DictionaryWriter writer = new(outputFile))
{
    foreach (string line in File.ReadLines(wiktionaryFile))
    {
        using JsonDocument document = JsonDocument.Parse(line);
        WiktionaryEntry entry = WiktionaryEntry.Parse(document.RootElement);
        foreach ((string form, string lemma) in entry.Redirects)
        {
            writer.AddForm(form, lemma);
            forms++;
        }

        if (entry.Senses.Count > 0)
        {
            writer.AddEntry(entry.Word, entry.PartOfSpeech, entry.IpaUs, entry.IpaUk, entry.Senses);
            entries++;
        }
    }

    foreach ((string form, string lemma) in LemmaList.Read(lemmaFile))
    {
        writer.AddForm(form, lemma);
        forms++;
    }

    writer.Commit();
}

Console.WriteLine($"Wrote {entries} entries and {forms} word forms to {outputFile} ({new FileInfo(outputFile).Length / 1024 / 1024} MB).");
return 0;

internal sealed partial record WiktionaryEntry(string Word, string PartOfSpeech, string? IpaUs, string? IpaUk, List<string> Senses, List<(string Form, string Lemma)> Redirects)
{
    private static readonly string[] UsTags = ["US", "General-American"];
    private static readonly string[] UkTags = ["UK", "Received-Pronunciation"];
    private static readonly string[] UsRawTags = ["Mỹ", "Hoa Kỳ"];
    private static readonly string[] RedirectTags = ["form-of", "alt-of"];

    public static WiktionaryEntry Parse(JsonElement root)
    {
        string word = root.GetProperty("word").GetString()!;
        string partOfSpeech = Text(root, "pos_title") ?? Text(root, "pos") ?? string.Empty;
        List<string> senses = [];
        List<(string, string)> redirects = [];

        foreach (JsonElement form in Array(root, "forms"))
        {
            // Inflections such as "runs" or "children"; multi-word forms ("more beautiful") are not looked up.
            string? value = Text(form, "form");
            if (value is not null && !value.Contains(' ', StringComparison.Ordinal))
            {
                redirects.Add((value, word));
            }
        }

        foreach (JsonElement sense in Array(root, "senses"))
        {
            string? gloss = Array(sense, "glosses").Select(g => g.GetString()).LastOrDefault();
            string? target = Array(sense, "form_of").Concat(Array(sense, "alt_of")).Select(t => Text(t, "word")).FirstOrDefault();
            bool taggedRedirect = Array(sense, "tags").Any(t => RedirectTags.Contains(t.GetString()));
            if (target is null && gloss is not null && FormOfGloss().Match(gloss) is { Success: true } match)
            {
                target = match.Groups["lemma"].Value;
            }

            if (target is not null || taggedRedirect)
            {
                if (target is not null)
                {
                    redirects.Add((word, target));
                }

                continue;
            }

            string cleaned = CleanGloss(gloss);
            if (cleaned.Length > 0 && !senses.Contains(cleaned))
            {
                senses.Add(cleaned);
            }
        }

        (string? us, string? uk) = Ipa(root);
        return new WiktionaryEntry(word, partOfSpeech, us, uk, senses, redirects);
    }

    // US and UK IPA; an untagged transcription is used for both only when neither accent is tagged.
    private static (string? Us, string? Uk) Ipa(JsonElement root)
    {
        string? us = null;
        string? uk = null;
        string? general = null;
        foreach (JsonElement sound in Array(root, "sounds"))
        {
            string? ipa = CleanIpa(Text(sound, "ipa"));
            if (ipa is null)
            {
                continue;
            }

            string[] tags = Array(sound, "tags").Select(t => t.GetString()!).ToArray();
            string[] rawTags = Array(sound, "raw_tags").Select(t => t.GetString()!).ToArray();
            if (tags.Any(UsTags.Contains) || rawTags.Any(r => UsRawTags.Any(r.StartsWith)))
            {
                us ??= ipa;
            }
            else if (tags.Any(UkTags.Contains))
            {
                uk ??= ipa;
            }
            else if (tags.Length == 0 && rawTags.Length == 0)
            {
                general ??= ipa;
            }
        }

        return us is null && uk is null ? (general, general) : (us, uk);
    }

    // Wiktionary also carries American dictionary respellings (enPR) in the IPA field; they are skipped.
    private static string? CleanIpa(string? ipa)
    {
        if (string.IsNullOrWhiteSpace(ipa) || RespellingMarks().IsMatch(ipa))
        {
            return null;
        }

        string value = ipa.Trim();
        return value[0] is '/' or '[' ? value : $"/{value}/";
    }

    private static string CleanGloss(string? gloss)
    {
        if (string.IsNullOrWhiteSpace(gloss))
        {
            return string.Empty;
        }

        string value = gloss.Trim().TrimStart(',', ' ').Trim();
        return value.EndsWith('.') && !value.EndsWith("...", StringComparison.Ordinal) ? value[..^1] : value;
    }

    private static string? Text(JsonElement element, string property) =>
        element.TryGetProperty(property, out JsonElement value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static List<JsonElement> Array(JsonElement element, string property) =>
        element.TryGetProperty(property, out JsonElement value) && value.ValueKind == JsonValueKind.Array ? [.. value.EnumerateArray()] : [];

    // Glosses such as "Quá khứ của take" or "động từ chia ở ngôi thứ ba số ít của run" point to another headword.
    [GeneratedRegex(@"^[^.;]{0,50}?(ngôi thứ|quá khứ|phân từ|số nhiều|viết khác|chính tả|dạng thay thế|past|tiếp diễn)[^.;]{0,30}?\s+của\s+(?<lemma>[A-Za-z][A-Za-z' -]*?)\.?$", RegexOptions.IgnoreCase)]
    private static partial Regex FormOfGloss();

    [GeneratedRegex("[͞ʹĭĕăŏŭāēīōūô]")]
    private static partial Regex RespellingMarks();
}

internal static class LemmaList
{
    private const char CommentMark = ';';

    // Lines look like "sweep/3544 -> swept,sweeping,sweeps".
    public static IEnumerable<(string Form, string Lemma)> Read(string path)
    {
        foreach (string line in File.ReadLines(path))
        {
            if (line.Length == 0 || line[0] == CommentMark)
            {
                continue;
            }

            string[] sides = line.Split("->", 2, StringSplitOptions.TrimEntries);
            if (sides.Length != 2)
            {
                continue;
            }

            string lemma = sides[0].Split('/')[0];
            foreach (string form in sides[1].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (form.Length > 1 && char.IsLetter(form[0]))
                {
                    yield return (form, lemma);
                }
            }
        }
    }
}