using EasyEnglish.Core.Notebook;

namespace EasyEnglish.Core.Ai;

// The angle a new memory hook takes (D119). Roots means word roots for words and phrases, and a short pattern formula
// for sentences, structures, grammar points and tenses.
public enum HookStyle
{
    Auto,
    Roots,
    SoundAlike,
    Story,
}

// What a memory hook is asked for: the item, its saved meaning, the hook it has now (so the new one differs) and the style.
public sealed record MemoryHookRequest(string Term, ItemKind Kind, string Meaning, string? PreviousHook, HookStyle Style);