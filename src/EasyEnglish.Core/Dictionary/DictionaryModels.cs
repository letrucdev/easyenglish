namespace EasyEnglish.Core.Dictionary;

// One part of speech of a headword with its Vietnamese senses, most common first. Code is kaikki's English code
// (PartOfSpeechCodes); PartOfSpeech is the Vietnamese label shown to the learner.
public sealed record DictionaryPart(string Code, string PartOfSpeech, IReadOnlyList<string> Senses);

public sealed record DictionaryEntry(string Headword, string? IpaUs, string? IpaUk, IReadOnlyList<DictionaryPart> Parts)
{
    public string FirstSense => Parts.Count > 0 && Parts[0].Senses.Count > 0 ? Parts[0].Senses[0] : string.Empty;
}

// A word or multi-word unit found in a sentence, with the first dictionary sense.
public sealed record DictionaryWord(string Text, string Headword, string PartOfSpeech, string Meaning);