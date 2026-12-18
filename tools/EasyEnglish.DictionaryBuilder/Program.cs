using System.Text.Json;
using System.Text.RegularExpressions;

using EasyEnglish.Core.Dictionary;

// Converts the kaikki.org extract of English entries in Vietnamese Wiktionary (CC BY-SA) and the ECDICT
// lemma list (MIT) into the read-only dictionary file the app ships with. See tools/build-dictionary.ps1.
if (args.Length != 3)
{
    Console.Error.WriteLine("Usage: EasyEnglish.DictionaryBuilder <kaikki-english.jsonl> <lemma.en.txt> <output folder>");
    return 1;
}

const long BytesPerMegabyte = 1024 * 1024;
(string wiktionaryFile, string lemmaFile, string outputFolder) = (args[0], args[1], args[2]);
Directory.CreateDirectory(outputFolder);
string outputFile = Path.Combine(outputFolder, DictionarySchema.FileName);
JsonSerializerOptions kaikki = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

int entries = 0;
int forms = 0;
using (DictionaryWriter writer = new(outputFile))
{
    foreach (string line in File.ReadLines(wiktionaryFile))
    {
        WiktionaryEntry entry = WiktionaryEntry.From(JsonSerializer.Deserialize<KaikkiEntry>(line, kaikki)!);
        foreach ((string form, string lemma) in entry.Redirects)
        {
            writer.AddForm(form, lemma);
            forms++;
        }

        if (entry.Senses.Count > 0)
        {
            writer.AddEntry(entry.Word, entry.PartOfSpeech, entry.PartOfSpeechLabel, entry.IpaUs, entry.IpaUk, entry.Senses);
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

Console.WriteLine($"Wrote {entries} entries and {forms} word forms to {outputFile} ({new FileInfo(outputFile).Length / BytesPerMegabyte} MB).");
return 0;

// The fields of a kaikki.org record this builder reads: https://kaikki.org/dictionary/rawdata.html
internal sealed record KaikkiEntry(string Word, string? Pos, string? PosTitle, List<KaikkiForm>? Forms, List<KaikkiSense>? Senses, List<KaikkiSound>? Sounds);

internal sealed record KaikkiForm(string? Form);

internal sealed record KaikkiSense(List<string>? Glosses, List<KaikkiWord>? FormOf, List<KaikkiWord>? AltOf, List<string>? Tags);

internal sealed record KaikkiWord(string? Word);

internal sealed record KaikkiSound(string? Ipa, List<string>? Tags, List<string>? RawTags);

internal sealed partial record WiktionaryEntry(
    string Word,
    string PartOfSpeech,
    string PartOfSpeechLabel,
    string? IpaUs,
    string? IpaUk,
    List<string> Senses,
    List<(string Form, string Lemma)> Redirects)
{
    private static readonly string[] UsTags = ["US", "General-American"];
    private static readonly string[] UkTags = ["UK", "Received-Pronunciation"];
    private static readonly string[] UsRawTags = ["Mỹ", "Hoa Kỳ"];
    private static readonly string[] RedirectTags = ["form-of", "alt-of"];

    public static WiktionaryEntry From(KaikkiEntry record)
    {
        string code = record.Pos ?? string.Empty;
        string label = record.PosTitle ?? code;
        List<string> senses = [];
        List<(string, string)> redirects = [];

        foreach (KaikkiForm form in record.Forms ?? [])
        {
            // Inflections such as "runs" or "children"; multi-word forms ("more beautiful") are not looked up.
            if (form.Form is string value && !value.Contains(' ', StringComparison.Ordinal))
            {
                redirects.Add((value, record.Word));
            }
        }

        foreach (KaikkiSense sense in record.Senses ?? [])
        {
            string? gloss = sense.Glosses?.LastOrDefault();
            string? target = (sense.FormOf ?? []).Concat(sense.AltOf ?? []).Select(t => t.Word).FirstOrDefault(w => w is not null);
            bool taggedRedirect = (sense.Tags ?? []).Any(RedirectTags.Contains);
            if (target is null && gloss is not null && FormOfGloss().Match(gloss) is { Success: true } match)
            {
                target = match.Groups["lemma"].Value;
            }

            if (target is not null || taggedRedirect)
            {
                if (target is not null)
                {
                    redirects.Add((record.Word, target));
                }

                continue;
            }

            string cleaned = CleanGloss(gloss);
            if (cleaned.Length > 0 && !senses.Contains(cleaned))
            {
                senses.Add(cleaned);
            }
        }

        (string? us, string? uk) = Ipa(record.Sounds ?? []);
        return new WiktionaryEntry(record.Word, code, label, us, uk, senses, redirects);
    }

    // US and UK IPA; an untagged transcription is used for both only when neither accent is tagged.
    private static (string? Us, string? Uk) Ipa(List<KaikkiSound> sounds)
    {
        string? us = null;
        string? uk = null;
        string? general = null;
        foreach (KaikkiSound sound in sounds)
        {
            string? ipa = CleanIpa(sound.Ipa);
            if (ipa is null)
            {
                continue;
            }

            List<string> tags = sound.Tags ?? [];
            List<string> rawTags = sound.RawTags ?? [];
            if (tags.Any(UsTags.Contains) || rawTags.Any(r => UsRawTags.Any(r.StartsWith)))
            {
                us ??= ipa;
            }
            else if (tags.Any(UkTags.Contains))
            {
                uk ??= ipa;
            }
            else if (tags.Count == 0 && rawTags.Count == 0)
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

    // Glosses such as "Quá khứ của take" or "động từ chia ở ngôi thứ ba số ít của run" point to another headword.
    // The length bounds keep the match to a short lead-in before "của", so ordinary glosses that mention a word form
    // further on are not taken for form-of entries.
    [GeneratedRegex(@"^[^.;]{0,50}?(ngôi thứ|quá khứ|phân từ|số nhiều|viết khác|chính tả|dạng thay thế|past|tiếp diễn)[^.;]{0,30}?\s+của\s+(?<lemma>[A-Za-z][A-Za-z' -]*?)\.?$", RegexOptions.IgnoreCase)]
    private static partial Regex FormOfGloss();

    [GeneratedRegex("[͞ʹĭĕăŏŭāēīōūô]")]
    private static partial Regex RespellingMarks();
}

internal static class LemmaList
{
    private const char CommentMark = ';';
    private const string FormsArrow = "->";
    private const char CountMark = '/';
    private const char FormSeparator = ',';
    // One-letter entries are abbreviations or noise in the list, never inflections worth looking up.
    private const int MinFormLength = 2;

    // Lines look like "sweep/3544 -> swept,sweeping,sweeps".
    public static IEnumerable<(string Form, string Lemma)> Read(string path)
    {
        foreach (string line in File.ReadLines(path))
        {
            if (line.Length == 0 || line[0] == CommentMark)
            {
                continue;
            }

            string[] sides = line.Split(FormsArrow, 2, StringSplitOptions.TrimEntries);
            if (sides.Length != 2)
            {
                continue;
            }

            string lemma = sides[0].Split(CountMark)[0];
            foreach (string form in sides[1].Split(FormSeparator, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (form.Length >= MinFormLength && char.IsLetter(form[0]))
                {
                    yield return (form, lemma);
                }
            }
        }
    }
}