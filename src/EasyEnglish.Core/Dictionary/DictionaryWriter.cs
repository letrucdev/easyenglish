using System.Globalization;

using Microsoft.Data.Sqlite;

namespace EasyEnglish.Core.Dictionary;

// Writes a new dictionary file in one transaction; used by the builder tool and by tests. The file is built next to
// its target and moved into place only after it is complete, so a failed build never leaves a half-empty dictionary
// that the app would take for a working one (D46).
public sealed class DictionaryWriter : IDisposable
{
    private const string TemporarySuffix = ".tmp";

    private readonly string path;
    private readonly string temporaryPath;
    private readonly SqliteConnection connection;
    private readonly SqliteTransaction transaction;
    private readonly SqliteCommand insertEntry;
    private readonly SqliteCommand insertSense;
    private readonly SqliteCommand insertForm;
    private readonly SqliteParameter entryHeadword;
    private readonly SqliteParameter entryNormalized;
    private readonly SqliteParameter entryPartOfSpeech;
    private readonly SqliteParameter entryPartOfSpeechLabel;
    private readonly SqliteParameter entryIpaUs;
    private readonly SqliteParameter entryIpaUk;
    private readonly SqliteParameter senseEntry;
    private readonly SqliteParameter sensePosition;
    private readonly SqliteParameter senseGloss;
    private readonly SqliteParameter formForm;
    private readonly SqliteParameter formLemma;
    private bool committed;

    public DictionaryWriter(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        this.path = path;
        temporaryPath = path + TemporarySuffix;
        File.Delete(temporaryPath);

        connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = temporaryPath, Pooling = false }.ToString());
        connection.Open();
        Execute(DictionarySchema.CreateSql);
        Execute(string.Create(CultureInfo.InvariantCulture, $"PRAGMA user_version = {DictionarySchema.Version};"));
        transaction = connection.BeginTransaction();

        insertEntry = Command("INSERT INTO Entries (Headword, NormalizedHeadword, PartOfSpeech, PartOfSpeechLabel, IpaUs, IpaUk) VALUES ($headword, $normalized, $pos, $posLabel, $us, $uk) RETURNING Id;");
        entryHeadword = Parameter(insertEntry, "$headword");
        entryNormalized = Parameter(insertEntry, "$normalized");
        entryPartOfSpeech = Parameter(insertEntry, "$pos");
        entryPartOfSpeechLabel = Parameter(insertEntry, "$posLabel");
        entryIpaUs = Parameter(insertEntry, "$us");
        entryIpaUk = Parameter(insertEntry, "$uk");
        insertEntry.Prepare();

        insertSense = Command("INSERT INTO Senses (EntryId, Position, Gloss) VALUES ($entry, $position, $gloss);");
        senseEntry = Parameter(insertSense, "$entry");
        sensePosition = Parameter(insertSense, "$position");
        senseGloss = Parameter(insertSense, "$gloss");
        insertSense.Prepare();

        insertForm = Command("INSERT OR IGNORE INTO Forms (Form, Lemma) VALUES ($form, $lemma);");
        formForm = Parameter(insertForm, "$form");
        formLemma = Parameter(insertForm, "$lemma");
        insertForm.Prepare();
    }

    public void AddEntry(string headword, string partOfSpeech, string partOfSpeechLabel, string? ipaUs, string? ipaUk, IReadOnlyList<string> senses)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(headword);
        ArgumentNullException.ThrowIfNull(senses);
        entryHeadword.Value = headword;
        entryNormalized.Value = DictionaryText.Normalize(headword);
        entryPartOfSpeech.Value = partOfSpeech;
        entryPartOfSpeechLabel.Value = partOfSpeechLabel;
        entryIpaUs.Value = (object?)ipaUs ?? DBNull.Value;
        entryIpaUk.Value = (object?)ipaUk ?? DBNull.Value;
        long id = (long)insertEntry.ExecuteScalar()!;

        for (int i = 0; i < senses.Count; i++)
        {
            senseEntry.Value = id;
            sensePosition.Value = i;
            senseGloss.Value = senses[i];
            insertSense.ExecuteNonQuery();
        }
    }

    public void AddForm(string form, string lemma)
    {
        string normalizedForm = DictionaryText.Normalize(form);
        string normalizedLemma = DictionaryText.Normalize(lemma);
        if (normalizedForm.Length == 0 || normalizedLemma.Length == 0 || normalizedForm == normalizedLemma)
        {
            return;
        }

        formForm.Value = normalizedForm;
        formLemma.Value = normalizedLemma;
        insertForm.ExecuteNonQuery();
    }

    public void Commit()
    {
        transaction.Commit();
        committed = true;
        Execute("VACUUM;");
        DisposeConnection();
        File.Move(temporaryPath, path, overwrite: true);
    }

    public void Dispose()
    {
        if (!committed)
        {
            transaction.Rollback();
            DisposeConnection();
            File.Delete(temporaryPath);
        }
    }

    private void DisposeConnection()
    {
        insertEntry.Dispose();
        insertSense.Dispose();
        insertForm.Dispose();
        transaction.Dispose();
        connection.Dispose();
    }

    private void Execute(string sql)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private SqliteCommand Command(string sql)
    {
        SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        return command;
    }

    private static SqliteParameter Parameter(SqliteCommand command, string name) =>
        command.Parameters.Add(new SqliteParameter { ParameterName = name });
}