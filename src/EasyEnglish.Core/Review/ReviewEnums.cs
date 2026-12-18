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

// Which questions need sound, and which of them this computer can ask now (a voice, a speech recognizer, the
// learner's settings). Notifications ask none of them.
[Flags]
public enum AudioQuestions
{
    None = 0,
    Listening = 1,
    Speaking = 2,
}

public enum QuestionType
{
    // Show the English item, recall its meaning.
    Meaning,

    // Fill the blank in a saved sentence.
    Cloze,

    // Type the English word or phrase from its Vietnamese meaning.
    TypeWord,

    // Listen to the item read by a Windows voice and type it (D19, D115).
    Dictation,

    // Read the item aloud; Windows speech recognition says what it heard (D19, D20, D115).
    Speak,

    // Not a question: the item was looked up again in a popup, which counts as a lapse (decision D11).
    Lookup,
}