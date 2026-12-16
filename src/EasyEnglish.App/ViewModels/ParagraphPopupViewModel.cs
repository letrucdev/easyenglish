using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Settings;
using EasyEnglish.App.Speech;
using EasyEnglish.Core.Ai;
using EasyEnglish.Core.Ai.Analysis;

namespace EasyEnglish.App.ViewModels;

// Paragraph popup: the sentences are listed at once; the whole text is translated only when the user asks the AI.
public sealed partial class ParagraphPopupViewModel(AnalysisService analysis, SpeechService speech, SettingsStore settings) : ObservableObject
{
    private PopupRequest? request;

    public event EventHandler<string>? SentenceSelected;

    public event EventHandler? ContentChanged;

    public ObservableCollection<string> Sentences { get; } = [];

    [ObservableProperty]
    public partial string Title { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Translation { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ErrorMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsAskingAi { get; set; }

    [ObservableProperty]
    public partial bool HasResult { get; set; }

    public string ClipboardText => Translation.Length > 0 ? Translation : request?.Text ?? string.Empty;

    public bool CanAskAi => !IsAskingAi && !HasResult;

    public void Load(PopupRequest popupRequest, IReadOnlyList<string> sentences)
    {
        ArgumentNullException.ThrowIfNull(popupRequest);
        ArgumentNullException.ThrowIfNull(sentences);
        request = popupRequest;
        Title = Texts.ParagraphTitle(sentences.Count);
        Sentences.Clear();
        foreach (string sentence in sentences)
        {
            Sentences.Add(sentence);
        }

        Translation = ErrorMessage = string.Empty;
        HasResult = false;
        ContentChanged?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void OpenSentence(string sentence) => SentenceSelected?.Invoke(this, sentence);

    [RelayCommand]
    private Task AskAiAsync() => TranslateAsync();

    [RelayCommand]
    private Task RetryAsync() => TranslateAsync();

    [RelayCommand]
    private async Task SpeakAsync()
    {
        if (request is not null && !await speech.SpeakAsync(request.Text, settings.Current.DefaultAccent))
        {
            ErrorMessage = Texts.Get("MissingVoice");
        }
    }

    partial void OnIsAskingAiChanged(bool value) => OnPropertyChanged(nameof(CanAskAi));

    partial void OnHasResultChanged(bool value) => OnPropertyChanged(nameof(CanAskAi));

    private async Task TranslateAsync()
    {
        if (request is null)
        {
            return;
        }

        IsAskingAi = true;
        ErrorMessage = string.Empty;
        ContentChanged?.Invoke(this, EventArgs.Empty);
        AnalysisResult<ParagraphTranslation> response = await analysis.TranslateParagraphAsync(request.Text, new AnalysisOptions(ExplanationDepth.Standard, request.PrivateSource));
        IsAskingAi = false;
        HasResult = response.Value is not null;
        Translation = response.Value?.Translation ?? string.Empty;
        ErrorMessage = HasResult ? string.Empty : Texts.AnalysisError(response.Status);
        ContentChanged?.Invoke(this, EventArgs.Empty);
    }
}