using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Settings;
using EasyEnglish.App.Speech;
using EasyEnglish.Core.Ai;
using EasyEnglish.Core.Ai.Analysis;

namespace EasyEnglish.App.ViewModels;

// Paragraph popup: the sentences are listed at once; the whole text is translated only when the user asks the AI (D9).
public sealed partial class ParagraphPopupViewModel(AnalysisService analysis, SpeechService speech, SettingsStore settings)
    : AiPopupViewModel(speech, settings)
{
    public ObservableCollection<string> Sentences { get; } = [];

    [ObservableProperty]
    public partial string Title { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Translation { get; set; } = string.Empty;

    public string ClipboardText => Translation.Length > 0 ? Translation : Request?.Text ?? string.Empty;

    public void Load(PopupRequest popupRequest, IReadOnlyList<string> sentences)
    {
        ArgumentNullException.ThrowIfNull(popupRequest);
        ArgumentNullException.ThrowIfNull(sentences);
        Request = popupRequest;
        Title = Texts.ParagraphTitle(sentences.Count);
        Sentences.Fill(sentences);
        Translation = string.Empty;
        ResetAi();
        RaiseContentChanged();
    }

    protected override async Task AnalyzeAsync()
    {
        if (await AskAsync<ParagraphTranslation>((text, options) => analysis.TranslateParagraphAsync(text, options)) is { Value: ParagraphTranslation value })
        {
            Translation = value.Translation;
        }

        RaiseContentChanged();
    }

    [RelayCommand]
    private Task SpeakAsync() => Request is null ? Task.CompletedTask : SpeakAsync(Request.Text, Settings.Current.DefaultAccent);
}