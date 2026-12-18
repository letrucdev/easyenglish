using EasyEnglish.Core.Notebook;

namespace EasyEnglish.Core.Review;

// Prompt: what the learner sees, the term (Meaning, Speak), the sentence with a blank (Cloze), the meaning (TypeWord)
// or nothing (Dictation, where the learner only hears the term).
// ExpectedAnswer: what a typed or spoken answer is compared with; empty for a Meaning question.
// Sentence: a saved sentence, shown with the question (Meaning) or with the answer (the other types).
// Reps: the card's answer count when the question was built; an answer names it so it is applied once (D89).
public sealed record ReviewQuestion(
    long ItemId,
    ItemKind Kind,
    string Term,
    string Meaning,
    QuestionType Type,
    string Prompt,
    string ExpectedAnswer,
    string? Sentence,
    string? MemoryHook,
    CardMemory Card,
    int Reps,
    int Lapses,
    bool IsLeech)
{
    public bool NeedsTypedAnswer => Type is QuestionType.Cloze or QuestionType.TypeWord or QuestionType.Dictation;

    // Dictation answers are compared without punctuation, which cannot be heard (D115).
    public bool IgnoresPunctuation => Type is QuestionType.Dictation or QuestionType.Speak;
}