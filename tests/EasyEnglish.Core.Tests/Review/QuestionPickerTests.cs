using EasyEnglish.Core.Notebook;
using EasyEnglish.Core.Review;

namespace EasyEnglish.Core.Tests.Review;

[TestClass]
public sealed class QuestionPickerTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public void Build_WordWithSentence_RotatesMeaningClozeTypeWord()
    {
        NotebookItem item = Item(ItemKind.Phrase, "take off", "cất cánh", ("The plane took off late.", "took off"));

        List<ReviewQuestion> questions = Enumerable.Range(0, 4).Select(reps => QuestionPicker.Build(item, Card(reps), null)).ToList();

        CollectionAssert.AreEqual(
            new[] { QuestionType.Meaning, QuestionType.Cloze, QuestionType.TypeWord, QuestionType.Meaning },
            questions.Select(q => q.Type).ToArray());
        Assert.AreEqual("take off", questions[0].Prompt);
        Assert.AreEqual("The plane _____ late.", questions[1].Prompt);
        Assert.AreEqual("took off", questions[1].ExpectedAnswer);
        Assert.AreEqual("cất cánh", questions[2].Prompt);
        Assert.AreEqual("take off", questions[2].ExpectedAnswer);
    }

    [TestMethod]
    public void Build_WordWithoutUsableSentence_SkipsCloze()
    {
        NotebookItem item = Item(ItemKind.Word, "run", "chạy", ("They were running late.", null));

        ReviewQuestion question = QuestionPicker.Build(item, Card(1), null);

        Assert.AreEqual(QuestionType.TypeWord, question.Type);
        Assert.AreEqual("They were running late.", question.Sentence);
    }

    [TestMethod]
    [DataRow(ItemKind.Sentence)]
    [DataRow(ItemKind.Structure)]
    [DataRow(ItemKind.Grammar)]
    [DataRow(ItemKind.Tense)]
    public void Build_NonWordItems_AlwaysAskTheMeaning(ItemKind kind)
    {
        NotebookItem item = Item(kind, "If I had known, I would have come.", "Nếu tôi biết...", ("If I had known, I would have come.", null));

        Assert.IsTrue(Enumerable.Range(0, 3).All(reps => QuestionPicker.Build(item, Card(reps), null).Type == QuestionType.Meaning));
    }

    [TestMethod]
    public void Build_WordWithListeningAndSpeaking_AddsDictationThenSpeakToTheRotation()
    {
        NotebookItem item = Item(ItemKind.Phrase, "take off", "cất cánh", ("The plane took off late.", "took off"));
        const AudioQuestions Audio = AudioQuestions.Listening | AudioQuestions.Speaking;

        List<ReviewQuestion> questions = Enumerable.Range(3, 2).Select(reps => QuestionPicker.Build(item, Card(reps), null, Audio)).ToList();

        Assert.AreEqual(QuestionType.Dictation, questions[0].Type);
        Assert.AreEqual(string.Empty, questions[0].Prompt);
        Assert.AreEqual("take off", questions[0].ExpectedAnswer);
        Assert.IsTrue(questions[0].NeedsTypedAnswer);
        Assert.AreEqual(QuestionType.Speak, questions[1].Type);
        Assert.AreEqual("take off", questions[1].Prompt);
        Assert.IsFalse(questions[1].NeedsTypedAnswer);
    }

    [TestMethod]
    public void Available_SentenceWithListeningOnly_IsMeaningAndDictation()
    {
        IReadOnlyList<QuestionType> types = QuestionPicker.Available(ItemKind.Sentence, "Nghĩa", hasCloze: false, AudioQuestions.Listening);

        CollectionAssert.AreEqual(new[] { QuestionType.Meaning, QuestionType.Dictation }, types.ToArray());
    }

    [TestMethod]
    [DataRow(ItemKind.Structure)]
    [DataRow(ItemKind.Grammar)]
    [DataRow(ItemKind.Tense)]
    public void Available_NamesOfGrammar_AreNeverHeardOrSpoken(ItemKind kind) =>
        CollectionAssert.AreEqual(
            new[] { QuestionType.Meaning },
            QuestionPicker.Available(kind, "Nghĩa", hasCloze: false, AudioQuestions.Listening | AudioQuestions.Speaking).ToArray());

    private static NotebookItem Item(ItemKind kind, string term, string meaning, params (string Sentence, string? Surface)[] contexts)
    {
        NotebookItem item = new() { Id = 1, Kind = kind, Term = term, NormalizedTerm = TermNormalizer.Normalize(term), Meaning = meaning, CreatedAt = Start };
        foreach ((string sentence, string? surface) in contexts)
        {
            item.Contexts.Add(new ItemContext { Sentence = sentence, SurfaceForm = surface, CapturedAt = Start });
        }

        return item;
    }

    private static ReviewCard Card(int reps)
    {
        ReviewCard card = new() { ItemId = 1, Reps = reps };
        card.Apply(CardMemory.New(Start));
        return card;
    }
}