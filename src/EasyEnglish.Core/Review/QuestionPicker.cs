using EasyEnglish.Core.Notebook;

namespace EasyEnglish.Core.Review;

// One card per item; the question type rotates between reviews (phase 2, Q2 and Q3).
public static class QuestionPicker
{
    public static IReadOnlyList<QuestionType> Available(ItemKind kind, string meaning, bool hasCloze)
    {
        if (kind is not (ItemKind.Word or ItemKind.Phrase))
        {
            // Sentences, structures, grammar points and tenses are reviewed by recalling their meaning.
            return [QuestionType.Meaning];
        }

        List<QuestionType> types = [QuestionType.Meaning];
        if (hasCloze)
        {
            types.Add(QuestionType.Cloze);
        }

        if (!string.IsNullOrWhiteSpace(meaning))
        {
            types.Add(QuestionType.TypeWord);
        }

        return types;
    }

    public static ReviewQuestion Build(NotebookItem item, ReviewCard card, string? memoryHook)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(card);

        // Newest sentence first: it is the one the learner met most recently.
        List<ItemContext> contexts = item.Contexts.OrderByDescending(c => c.CapturedAt).ThenByDescending(c => c.Id).ToList();
        (Cloze Cloze, ItemContext Context)? cloze = null;
        if (item.Kind is ItemKind.Word or ItemKind.Phrase)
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

        IReadOnlyList<QuestionType> types = Available(item.Kind, item.Meaning, cloze is not null);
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
            _ => Question(item, card, memoryHook, QuestionType.Meaning, item.Term, string.Empty, sentence),
        };
    }

    private static ReviewQuestion Question(NotebookItem item, ReviewCard card, string? memoryHook, QuestionType type, string prompt, string expected, string? sentence) =>
        new(item.Id, item.Kind, item.Term, item.Meaning, type, prompt, expected, sentence, memoryHook, card.Memory, card.Lapses, card.IsLeech);
}