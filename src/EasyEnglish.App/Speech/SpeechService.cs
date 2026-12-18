using EasyEnglish.App.Settings;

using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Media.SpeechSynthesis;

namespace EasyEnglish.App.Speech;

// Uses the voices installed in Windows, so pronunciation works offline (decision D12).
public sealed class SpeechService : IDisposable
{
    private const string AmericanLanguage = "en-US";
    private const string BritishLanguage = "en-GB";

    private readonly SpeechSynthesizer synthesizer = new();
    private readonly MediaPlayer player = new();
    private MediaSource? current;

    // "Nghe chậm" in dictation (D115); the documented range is 0.5-6.0, and some voices cannot go below their own minimum:
    // https://learn.microsoft.com/uwp/api/windows.media.speechsynthesis.speechsynthesizeroptions.speakingrate
    private const double SlowRate = 0.6;
    private const double NormalRate = 1.0;

    public static bool HasVoice(Accent accent) => FindVoice(accent) is not null;

    // Returns false when no voice for the accent is installed, so the caller can tell the user how to add one.
    public async Task<bool> SpeakAsync(string text, Accent accent, bool slowly = false)
    {
        VoiceInformation? voice = FindVoice(accent);
        if (voice is null || string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        synthesizer.Voice = voice;
        synthesizer.Options.SpeakingRate = slowly ? SlowRate : NormalRate;
        SpeechSynthesisStream stream = await synthesizer.SynthesizeTextToStreamAsync(text);
        MediaSource next = MediaSource.CreateFromStream(stream, stream.ContentType);
        player.Source = next;
        current?.Dispose();
        current = next;
        player.Play();
        return true;
    }

    public void Dispose()
    {
        synthesizer.Dispose();
        player.Dispose();
        current?.Dispose();
    }

    private static VoiceInformation? FindVoice(Accent accent)
    {
        string language = accent == Accent.British ? BritishLanguage : AmericanLanguage;
        return SpeechSynthesizer.AllVoices.FirstOrDefault(v => string.Equals(v.Language, language, StringComparison.OrdinalIgnoreCase));
    }
}