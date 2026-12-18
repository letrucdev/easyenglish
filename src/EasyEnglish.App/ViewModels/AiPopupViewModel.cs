using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Settings;
using EasyEnglish.App.Speech;
using EasyEnglish.Core.Ai;
using EasyEnglish.Core.Ai.Analysis;

namespace EasyEnglish.App.ViewModels;

// What the word, sentence and paragraph popups share: asking the AI on request (D7 revised) with a busy ring and an
// error to retry, "Simpler" and "More detail" (D3), the footnote naming the level and the source, and reading aloud.
public abstract partial class AiPopupViewModel(SpeechService speech, SettingsStore settings) : ObservableObject
{
    private ExplanationDepth depth = ExplanationDepth.Standard;

    public event EventHandler? ContentChanged;

    [ObservableProperty]
    public partial string ErrorMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Footnote { get; set; } = string.Empty;

    // D92: shown under an answer that brought the month's AI spending near the limit.
    [ObservableProperty]
    public partial string LimitWarning { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsAskingAi { get; set; }

    [ObservableProperty]
    public partial bool HasAiResult { get; set; }

    public bool CanAskAi => !IsAskingAi && !HasAiResult;

    protected PopupRequest? Request { get; set; }

    protected SettingsStore Settings => settings;

    protected void ResetAi()
    {
        depth = ExplanationDepth.Standard;
        ErrorMessage = Footnote = LimitWarning = string.Empty;
        HasAiResult = false;
    }

    protected void RaiseContentChanged() => ContentChanged?.Invoke(this, EventArgs.Empty);

    // The value of one AI request, or null after showing why it failed.
    protected async Task<AnalysisResult<T>?> AskAsync<T>(Func<string, AnalysisOptions, Task<AnalysisResult<T>>> ask)
        where T : class
    {
        if (Request is null)
        {
            return null;
        }

        IsAskingAi = true;
        ErrorMessage = string.Empty;
        RaiseContentChanged();
        AnalysisResult<T> response;
        try
        {
            response = await ask(Request.Text, new AnalysisOptions(depth, Request.PrivateSource));
        }
        finally
        {
            IsAskingAi = false;
        }

        if (response.Value is null)
        {
            ErrorMessage = Texts.AnalysisError(response.Status);
            RaiseContentChanged();
            return null;
        }

        Footnote = Texts.Sentences(
            Texts.LevelNote(settings.Current.Level),
            response.FromCache ? Texts.FromCacheNote : Texts.ProviderNote(Texts.ProviderAndModel(response.Provider!)));
        LimitWarning = response.NearMonthlyLimit ? Texts.NearLimitWarning : string.Empty;
        HasAiResult = true;
        return response;
    }

    protected async Task SpeakAsync(string text, Accent accent)
    {
        if (!await speech.SpeakAsync(text, accent))
        {
            ErrorMessage = Texts.MissingVoice;
        }
    }

    protected abstract Task AnalyzeAsync();

    protected virtual void OnAiResultChanged()
    {
    }

    [RelayCommand]
    private Task AskAiAsync() => AnalyzeAsync();

    [RelayCommand]
    private Task RetryAsync() => AnalyzeAsync();

    [RelayCommand]
    private Task SimplerAsync() => ReanalyzeAsync(ExplanationDepth.Simpler);

    [RelayCommand]
    private Task MoreDetailAsync() => ReanalyzeAsync(ExplanationDepth.MoreDetail);

    private Task ReanalyzeAsync(ExplanationDepth newDepth)
    {
        depth = newDepth;
        return AnalyzeAsync();
    }

    partial void OnIsAskingAiChanged(bool value) => OnPropertyChanged(nameof(CanAskAi));

    partial void OnHasAiResultChanged(bool value)
    {
        OnPropertyChanged(nameof(CanAskAi));
        OnAiResultChanged();
    }
}