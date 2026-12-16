namespace EasyEnglish.Core.Dictionary;

// Read-only EN-VI dictionary file built by tools/EasyEnglish.DictionaryBuilder (decision D35).
public static class DictionarySchema
{
    public const string FileName = "en-vi.db";

    // Version 2: English part-of-speech codes next to the Vietnamese labels (D77).
    public const int Version = 2;

    // NormalizedHeadword is a lookup key made by DictionaryText.Normalize, which SQL cannot compute (D76).
    // PartOfSpeech holds kaikki's English code, compared in code; PartOfSpeechLabel is the Vietnamese label shown (D77).
    public const string CreateSql = """
        CREATE TABLE Entries (
            Id INTEGER PRIMARY KEY,
            Headword TEXT NOT NULL,
            NormalizedHeadword TEXT NOT NULL,
            PartOfSpeech TEXT NOT NULL,
            PartOfSpeechLabel TEXT NOT NULL,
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

    public const string VersionQuery = "PRAGMA user_version;";
}

// Part-of-speech codes as kaikki.org writes them (https://kaikki.org/dictionary/rawdata.html); only those compared in code.
public static class PartOfSpeechCodes
{
    public const string Verb = "verb";
}