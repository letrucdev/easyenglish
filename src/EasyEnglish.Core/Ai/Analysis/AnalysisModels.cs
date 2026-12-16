using System.ComponentModel;

namespace EasyEnglish.Core.Ai.Analysis;

public sealed record WordInContext(
    [property: Description("Dictionary form of the selected word or phrase (lemma), in English, e.g. 'take off' for 'took off'.")] string Lemma,
    [property: Description("Part of speech in Vietnamese, e.g. 'tính từ', 'cụm động từ'.")] string PartOfSpeech,
    [property: Description("Up to three common Vietnamese meanings of the lemma, most common first.")] IReadOnlyList<string> Meanings,
    [property: Description("Short Vietnamese meaning of the word exactly as used in the given sentence.")] string MeaningInContext,
    [property: Description("Vietnamese translation of the given sentence.")] string SentenceTranslation,
    [property: Description("One short Vietnamese memory hook: word roots or a vivid association. Empty if none fits.")] string MemoryHook);

public enum SegmentRole
{
    Subject,
    Verb,
    GrammaticalObject,
    Complement,
    Adverbial,
    Conjunction,
    Other,
}

public sealed record WordMeaning(
    [property: Description("The word or multi-word unit exactly as it appears in the sentence.")] string Text,
    [property: Description("Dictionary form (lemma) in English.")] string Lemma,
    [property: Description("Vietnamese meaning in this sentence.")] string Meaning,
    [property: Description("Part of speech in Vietnamese; for verbs, add the base, past and past participle forms when irregular.")] string PartOfSpeech);

public sealed record StructureSegment(
    [property: Description("Consecutive part of the sentence, copied exactly.")] string Text,
    [property: Description("Grammatical role of this part.")] SegmentRole Role);

public sealed record SentenceStructure(
    [property: Description("Abstract pattern of the sentence, e.g. 'If + S + had + V3/ed, S + would have + V3/ed'.")] string Pattern,
    [property: Description("The whole sentence split into consecutive segments in order, covering every word.")] IReadOnlyList<StructureSegment> Segments);

public sealed record GrammarPoint(
    [property: Description("Name of the grammar point in Vietnamese, e.g. 'Câu điều kiện loại 3'.")] string Name,
    [property: Description("Vietnamese explanation of what it expresses in this sentence.")] string Explanation,
    [property: Description("An equivalent English rewording using another structure, or empty.")] string AlternativeForm);

public sealed record TenseUse(
    [property: Description("Verb phrase copied from the sentence, e.g. 'had known'.")] string VerbPhrase,
    [property: Description("Tense name in Vietnamese with the English name in parentheses.")] string TenseName,
    [property: Description("Form and reason for this tense, in Vietnamese.")] string Explanation);

public sealed record SentenceAnalysis(
    [property: Description("Natural Vietnamese translation of the sentence.")] string Translation,
    [property: Description("Meaning of each word or multi-word unit, in sentence order.")] IReadOnlyList<WordMeaning> Words,
    [property: Description("Sentence structure.")] SentenceStructure Structure,
    [property: Description("Grammar points used in the sentence.")] IReadOnlyList<GrammarPoint> Grammar,
    [property: Description("Tenses of the finite verb phrases.")] IReadOnlyList<TenseUse> Tenses);

public sealed record ParagraphTranslation(
    [property: Description("Natural Vietnamese translation of the whole text, keeping its sentence order.")] string Translation);

public sealed record HookExample(
    [property: Description("Short English example sentence using the item.")] string English,
    [property: Description("Vietnamese translation of the example.")] string Vietnamese);

public sealed record MemoryHook(
    [property: Description("One short Vietnamese memory hook for the item, from a different angle than the previous hook: word roots, a vivid image, a Vietnamese sound-alike or a contrast with a similar word.")] string Hook,
    [property: Description("Two short example sentences close to the learner's goals.")] IReadOnlyList<HookExample> Examples);