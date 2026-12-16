namespace EasyEnglish.Core.Dictionary;

// Read-only EN-VI dictionary file built by tools/EasyEnglish.DictionaryBuilder (decision D35).
public static class DictionarySchema
{
    public const string FileName = "en-vi.db";
    public const int Version = 1;

    public const string CreateSql = """
        CREATE TABLE Entries (
            Id INTEGER PRIMARY KEY,
            Headword TEXT NOT NULL,
            NormalizedHeadword TEXT NOT NULL,
            PartOfSpeech TEXT NOT NULL,
            IpaUs TEXT NULL,
            IpaUk TEXT NULL
        );
        CREATE INDEX IX_Entries_NormalizedHeadword ON Entries (NormalizedHeadword);

        CREATE TABLE Senses (
            EntryId INTEGER NOT NULL REFERENCES Entries (Id) ON DELETE CASCADE,
            Position INTEGER NOT NULL,
            Gloss TEXT NOT NULL,
            PRIMARY KEY (EntryId, Position)
        ) WITHOUT ROWID;

        CREATE TABLE Forms (
            Form TEXT NOT NULL,
            Lemma TEXT NOT NULL,
            PRIMARY KEY (Form, Lemma)
        ) WITHOUT ROWID;
        """;
}