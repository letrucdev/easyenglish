using EasyEnglish.Core.Notebook;

namespace EasyEnglish.Core.Review;

// One card per item; the question type rotates between reviews (phase 2, Q2 and Q3; D115 adds listening and speaking).
public static class QuestionPicker
{
    public static IReadOnlyList<QuestionType> Available(ItemKind kind, string meaning, bool hasCloze, AudioQuestions audio = AudioQuestions.None)
    {
        List<QuestionType> types = [QuestionType.Meaning];
        if (kind.HasSingleAnswer())
        {
            if (hasCloze)
            {
                types.Add(QuestionType.Cloze);
            }

            if (!string.IsNullOrWhiteSpace(meaning))
            {
                types.Add(QuestionType.TypeWord);
            }
        }

        // Structures, grammar points and tenses are names, not English a voice can read or a learner can say.
        if (kind.CanBeReadAloud())
        {
            if (audio.HasFlag(AudioQuestions.Listening))
            {
                types.Add(QuestionType.Dictation);
            }

            if (audio.HasFlag(AudioQuestions.Speaking))
            {
                types.Add(QuestionType.Speak);
            }
        }

        return types;
    }

    public static ReviewQuestion Build(NotebookItem item, ReviewCard card, string? memoryHook, AudioQuestions audio = AudioQuestions.None)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(card);

        List<ItemContext> contexts = item.Contexts.NewestFirst().ToList();
        (Cloze Cloze, ItemContext Context)? cloze = null;
        if (item.Kind.HasSingleAnswer())
        {
            foreach (ItemContext context in contexts)
            {
                if (ClozeBuilder.TryBuild(context.Sentence, item.Term, context.SurfaceForm) is Cloze built)
                {
                    cloze = (built, context);
                    break;
                }
            }
        }

        IReadOnlyList<QuestionType> types = Available(item.Kind, item.Meaning, cloze is not null, audio);
        QuestionType type = types[card.Reps % types.Count];
        string? sentence = contexts.FirstOrDefault()?.Sentence;
        // A sentence item is its own context; repeating it under the question adds nothing.
        if (item.Kind == ItemKind.Sentence)
        {
            sentence = null;
        }

        return type switch
        {
            QuestionType.Cloze => Question(item, card, memoryHook, type, cloze!.Value.Cloze.Prompt, cloze.Value.Cloze.Answer, cloze.Value.Context.Sentence),
            QuestionType.TypeWord => Question(item, card, memoryHook, type, item.Meaning, item.Term, sentence),
            // The prompt is the sound itself; the text would give the answer away.
            QuestionType.Dictation => Question(item, card, memoryHook, type, string.Empty, item.Term, sentence),
            QuestionType.Speak => Question(item, card, memoryHook, type, item.Term, item.Term, sentence),
            _ => Question(item, card, memoryHook, QuestionType.Meaning, item.Term, string.Empty, sentence),
        };
    }

    private static ReviewQuestion Question(NotebookItem item, ReviewCard card, string? memoryHook, QuestionType type, string prompt, string expected, string? sentence) =>
        new(item.Id, item.Kind, item.Term, item.Meaning, type, prompt, expected, sentence, memoryHook, card.Memory, card.Reps, card.Lapses, card.IsLeech);
}