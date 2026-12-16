namespace EasyEnglish.Core.Notebook;

public enum ItemKind
{
    Word,
    Phrase,
    Sentence,
    Structure,
    Grammar,
    Tense,
}
public static class ItemKinds
{
    // D8: a saved lemma of several words ("take off", "look forward to") is a phrase.
    public static ItemKind ForTerm(string term)
    {
        ArgumentNullException.ThrowIfNull(term);
        return term.Trim().Contains(' ', StringComparison.Ordinal) ? ItemKind.Phrase : ItemKind.Word;
    }

    // Single English answers (D53): only words and phrases have one to type or read aloud.
    public static bool HasSingleAnswer(this ItemKind kind) => kind is ItemKind.Word or ItemKind.Phrase;

    // Words, phrases and sentences are English text a voice can read; structures, grammar points and tenses are names.
    public static bool CanBeReadAloud(this ItemKind kind) => kind is ItemKind.Word or ItemKind.Phrase or ItemKind.Sentence;
}