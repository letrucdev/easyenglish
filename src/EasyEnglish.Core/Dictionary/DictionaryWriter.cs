using Microsoft.Data.Sqlite;

namespace EasyEnglish.Core.Dictionary;

// Writes a new dictionary file in one transaction; used by the builder tool and by tests.
public sealed class DictionaryWriter : IDisposable
{
    private readonly SqliteConnection connection;
    private readonly SqliteTransaction transaction;
    private readonly SqliteCommand insertEntry;
    private readonly SqliteCommand insertSense;
    private readonly SqliteCommand insertForm;
    private bool committed;

    public DictionaryWriter(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
        connection.Open();
        Execute(DictionarySchema.CreateSql);
        Execute($"PRAGMA user_version = {DictionarySchema.Version};");
        transaction = connection.BeginTransaction();

        insertEntry = Prepare(
            "INSERT INTO Entries (Headword, NormalizedHeadword, PartOfSpeech, IpaUs, IpaUk) VALUES ($headword, $normalized, $pos, $us, $uk) RETURNING Id;",
            "$headword", "$normalized", "$pos", "$us", "$uk");
        insertSense = Prepare("INSERT INTO Senses (EntryId, Position, Gloss) VALUES ($entry, $position, $gloss);", "$entry", "$position", "$gloss");
        insertForm = Prepare("INSERT OR IGNORE INTO Forms (Form, Lemma) VALUES ($form, $lemma);", "$form", "$lemma");
    }

    public void AddEntry(string headword, string partOfSpeech, string? ipaUs, string? ipaUk, IReadOnlyList<string> senses)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(headword);
        ArgumentNullException.ThrowIfNull(senses);
        insertEntry.Parameters["$headword"].Value = headword;
        insertEntry.Parameters["$normalized"].Value = DictionaryText.Normalize(headword);
        insertEntry.Parameters["$pos"].Value = partOfSpeech;
        insertEntry.Parameters["$us"].Value = (object?)ipaUs ?? DBNull.Value;
        insertEntry.Parameters["$uk"].Value = (object?)ipaUk ?? DBNull.Value;
        long id = (long)insertEntry.ExecuteScalar()!;

        for (int i = 0; i < senses.Count; i++)
        {
            insertSense.Parameters["$entry"].Value = id;
            insertSense.Parameters["$position"].Value = i;
            insertSense.Parameters["$gloss"].Value = senses[i];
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

        insertForm.Parameters["$form"].Value = normalizedForm;
        insertForm.Parameters["$lemma"].Value = normalizedLemma;
        insertForm.ExecuteNonQuery();
    }

    public void Commit()
    {
        transaction.Commit();
        committed = true;
        Execute("VACUUM;");
    }

    public void Dispose()
    {
        if (!committed)
        {
            transaction.Rollback();
        }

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

    private SqliteCommand Prepare(string sql, params string[] parameters)
    {
        SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (string name in parameters)
        {
            command.Parameters.Add(new SqliteParameter { ParameterName = name });
        }

        command.Prepare();
        return command;
    }
}