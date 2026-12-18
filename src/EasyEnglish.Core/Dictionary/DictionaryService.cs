using Microsoft.Data.Sqlite;

namespace EasyEnglish.Core.Dictionary;

// Looks up words and phrases in the bundled EN-VI dictionary file, without any network call (decision D7).
public sealed class DictionaryService(string path)
{
    // Longest multi-word unit tried when scanning a sentence, e.g. "look forward to".
    public const int MaxPhraseWords = 3;

    private const string HeadwordParameter = "$headword";
    private const string FormParameter = "$form";

    private const string EntriesQuery = $"""
        SELECT e.Headword, e.PartOfSpeech, e.PartOfSpeechLabel, e.IpaUs, e.IpaUk, s.Gloss
        FROM Entries e JOIN Senses s ON s.EntryId = e.Id
        WHERE e.NormalizedHeadword = {HeadwordParameter}
        ORDER BY e.Id, s.Position;
        """;

    private const string LemmasQuery = $"SELECT Lemma FROM Forms WHERE Form = {FormParameter} ORDER BY Lemma;";

    private readonly string connectionString = new SqliteConnectionStringBuilder
    {
        DataSource = path,
        Mode = SqliteOpenMode.ReadOnly,
    }.ToString();

    private readonly Lazy<bool> available = new(() => HasCurrentVersion(path));

    // A missing file, or one from an older builder, counts as no dictionary: the app then says so (D46).
    public bool IsAvailable => available.Value;

    public Task<DictionaryEntry?> LookupAsync(string text, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (!IsAvailable)
        {
            return Task.FromResult<DictionaryEntry?>(null);
        }

        return Task.Run(
            () =>
            {
                using SqliteConnection connection = Open();
                return Lookup(connection, DictionaryText.Words(text));
            },
            cancellationToken);
    }

    public Task<IReadOnlyList<DictionaryWord>> LookupWordsAsync(string sentence, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sentence);
        if (!IsAvailable)
        {
            return Task.FromResult<IReadOnlyList<DictionaryWord>>([]);
        }

        return Task.Run<IReadOnlyList<DictionaryWord>>(() => LookupWords(sentence, cancellationToken), cancellationToken);
    }

    private List<DictionaryWord> LookupWords(string sentence, CancellationToken cancellationToken)
    {
        using SqliteConnection connection = Open();
        IReadOnlyList<string> words = DictionaryText.Words(sentence);
        List<DictionaryWord> found = [];
        HashSet<string> seen = new(StringComparer.Ordinal);
        int index = 0;
        while (index < words.Count)
        {
            cancellationToken.ThrowIfCancellationRequested();
            (DictionaryEntry? entry, int length) = MatchAt(connection, words, index);
            string text = string.Join(' ', words.Skip(index).Take(length));
            index += length;
            if (entry is not null && seen.Add(DictionaryText.Normalize(entry.Headword)))
            {
                DictionaryPart part = PreferredPart(entry, text);
                found.Add(new DictionaryWord(text, entry.Headword, part.PartOfSpeech, part.Senses[0]));
            }
        }

        return found;
    }

    // An inflected form not ending in -s ("took", "ran") is a verb form, so its verb sense is shown.
    private static DictionaryPart PreferredPart(DictionaryEntry entry, string surface)
    {
        bool verbForm = surface != DictionaryText.Normalize(entry.Headword) && !surface.EndsWith('s');
        DictionaryPart? verb = entry.Parts.FirstOrDefault(p => p.Code == PartOfSpeechCodes.Verb);
        return verbForm && verb is not null ? verb : entry.Parts[0];
    }

    // The longest phrase starting at index wins; single function words are skipped.
    private static (DictionaryEntry? Entry, int Length) MatchAt(SqliteConnection connection, IReadOnlyList<string> words, int index)
    {
        for (int length = Math.Min(MaxPhraseWords, words.Count - index); length > 1; length--)
        {
            DictionaryEntry? phrase = Lookup(connection, words.Skip(index).Take(length).ToList());
            if (phrase is not null)
            {
                return (phrase, length);
            }
        }

        string word = words[index];
        return (DictionaryText.IsFunctionWord(word) ? null : Lookup(connection, [word]), 1);
    }

    private static DictionaryEntry? Lookup(SqliteConnection connection, IReadOnlyList<string> words)
    {
        foreach (string candidate in Candidates(connection, words))
        {
            DictionaryEntry? entry = ReadEntry(connection, candidate);
            if (entry is not null)
            {
                return entry;
            }
        }

        return null;
    }

    // The text as selected first, then with the first or the last word reduced to a base form
    // ("took off" -> "take off", "ice creams" -> "ice cream").
    private static IEnumerable<string> Candidates(SqliteConnection connection, IReadOnlyList<string> words)
    {
        if (words.Count == 0)
        {
            yield break;
        }

        yield return string.Join(' ', words);
        foreach (string first in BaseForms(connection, words[0]))
        {
            yield return string.Join(' ', words.Skip(1).Prepend(first));
        }

        if (words.Count > 1)
        {
            foreach (string last in BaseForms(connection, words[^1]))
            {
                yield return string.Join(' ', words.Take(words.Count - 1).Append(last));
            }
        }
    }

    private static IEnumerable<string> BaseForms(SqliteConnection connection, string word)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = LemmasQuery;
        command.Parameters.AddWithValue(FormParameter, word);
        List<string> lemmas = [];
        using (SqliteDataReader reader = command.ExecuteReader())
        {
            while (reader.Read())
            {
                lemmas.Add(reader.GetString(0));
            }
        }

        return lemmas.Concat(DictionaryText.RegularBaseForms(word)).Distinct(StringComparer.Ordinal);
    }

    private static DictionaryEntry? ReadEntry(SqliteConnection connection, string headword)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = EntriesQuery;
        command.Parameters.AddWithValue(HeadwordParameter, headword);
        using SqliteDataReader reader = command.ExecuteReader();

        string? shownHeadword = null;
        string? ipaUs = null;
        string? ipaUk = null;
        List<(string Code, string Label, List<string> Senses)> parts = [];
        while (reader.Read())
        {
            shownHeadword ??= reader.GetString(0);
            ipaUs ??= reader.IsDBNull(3) ? null : reader.GetString(3);
            ipaUk ??= reader.IsDBNull(4) ? null : reader.GetString(4);
            string code = reader.GetString(1);
            string label = reader.GetString(2);
            int part = parts.FindIndex(p => p.Code == code && p.Label == label);
            if (part < 0)
            {
                parts.Add((code, label, []));
                part = parts.Count - 1;
            }

            string gloss = reader.GetString(5);
            if (!parts[part].Senses.Contains(gloss))
            {
                parts[part].Senses.Add(gloss);
            }
        }

        return shownHeadword is null
            ? null
            : new DictionaryEntry(shownHeadword, ipaUs, ipaUk, parts.Select(p => new DictionaryPart(p.Code, p.Label, p.Senses)).ToList());
    }

    private static bool HasCurrentVersion(string path)
    {
        if (!File.Exists(path))
        {
            return false;
        }

        using SqliteConnection connection = new(new SqliteConnectionStringBuilder { DataSource = path, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = DictionarySchema.VersionQuery;
        return Convert.ToInt64(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture) == DictionarySchema.Version;
    }

    private SqliteConnection Open()
    {
        SqliteConnection connection = new(connectionString);
        connection.Open();
        return connection;
    }
}