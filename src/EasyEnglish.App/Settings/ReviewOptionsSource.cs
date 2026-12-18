using EasyEnglish.App.Speech;
using EasyEnglish.Core.Review;

namespace EasyEnglish.App.Settings;

public sealed class ReviewOptionsSource(SettingsStore settings) : IReviewOptionsSource
{
    public ReviewOptions Current
    {
        get
        {
            AppSettings current = settings.Current;
            return new(current.DesiredRetention, current.NewItemsPerDay, audio: Audio(current));
        }
    }

    // D115: a question that needs sound is asked only when the learner wants it and Windows can play or hear it.
    private static AudioQuestions Audio(AppSettings current)
    {
        AudioQuestions audio = AudioQuestions.None;
        if (current.ListeningQuestions && SpeechService.HasVoice(current.DefaultAccent))
        {
            audio |= AudioQuestions.Listening;
        }

        if (current.SpeakingQuestions && PronunciationListener.IsInstalled)
        {
            audio |= AudioQuestions.Speaking;
        }

        return audio;
    }
}