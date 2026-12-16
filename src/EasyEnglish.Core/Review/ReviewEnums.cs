namespace EasyEnglish.Core.Review;

// Names match FSRS; New means the item was saved but never reviewed.
public enum CardState
{
    New,
    Learning,
    Review,
    Relearning,
}

public enum ReviewRating
{
    Again,
    Hard,
    Good,
    Easy,
}

public enum QuestionType
{
    // Show the English item, recall its meaning.
    Meaning,

    // Fill the blank in a saved sentence.
    Cloze,

    // Type the English word or phrase from its Vietnamese meaning.
    TypeWord,

    // Not a question: the item was looked up again in a popup, which counts as a lapse (decision D11).
    Lookup,
}