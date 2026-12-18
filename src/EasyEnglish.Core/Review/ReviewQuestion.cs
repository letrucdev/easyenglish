using EasyEnglish.Core.Notebook;

namespace EasyEnglish.Core.Review;

// Prompt: what the learner sees, the term (Meaning), the sentence with a blank (Cloze) or the meaning (TypeWord).
// ExpectedAnswer: what a typed answer is compared with (Cloze, TypeWord); empty for a Meaning question.
// Sentence: a saved sentence, shown with the question (Meaning) or with the answer (Cloze, TypeWord).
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
    public bool NeedsTypedAnswer => Type is QuestionType.Cloze or QuestionType.TypeWord;
}