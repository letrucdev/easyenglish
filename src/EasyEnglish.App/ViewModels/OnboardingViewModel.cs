using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Settings;
using EasyEnglish.Core.Ai;

namespace EasyEnglish.App.ViewModels;

public enum OnboardingStep
{
    Level,
    Ai,
    Done,
}

public sealed partial class OnboardingViewModel(SettingsStore settings, AnalysisService analysis, IChatClientFactory clients, IModelCatalog catalog, DpapiKeyStore keys) : ObservableObject
{
    public event EventHandler? Finished;

    public static IReadOnlyList<ChoiceItem> Levels { get; } =
        Enum.GetValues<CefrLevel>().Select(l => (ChoiceItem)new Choice<CefrLevel>(l, Texts.Level(l))).ToList();

    public ProviderRowViewModel Provider { get; } = ProviderRowViewModel.CreateDefault(catalog, keys, settings);

    [ObservableProperty]
    public partial OnboardingStep Step { get; set; }

    [ObservableProperty]
    public partial int LevelIndex { get; set; } = Choices.IndexOf(Levels, settings.Current.Level);

    [ObservableProperty]
    public partial bool Conversation { get; set; } = settings.Current.Goals.HasFlag(LearningGoals.Conversation);

    [ObservableProperty]
    public partial bool WorkReading { get; set; } = settings.Current.Goals.HasFlag(LearningGoals.WorkReading);

    [ObservableProperty]
    public partial bool Exams { get; set; } = settings.Current.Goals.HasFlag(LearningGoals.Exams);

    [ObservableProperty]
    public partial bool Basics { get; set; } = settings.Current.Goals.HasFlag(LearningGoals.Basics);

    [ObservableProperty]
    public partial string TestStatus { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsTesting { get; set; }

    public bool IsLevelStep => Step == OnboardingStep.Level;

    public bool IsAiStep => Step == OnboardingStep.Ai;

    public bool IsDoneStep => Step == OnboardingStep.Done;

    public bool CanGoBack => Step != OnboardingStep.Level;

    [RelayCommand]
    private void Next()
    {
        if (Step == OnboardingStep.Level)
        {
            SaveProfile();
        }
        else if (Step == OnboardingStep.Ai)
        {
            SaveProvider();
        }

        Step = Step == OnboardingStep.Level ? OnboardingStep.Ai : OnboardingStep.Done;
    }

    [RelayCommand]
    private void Skip() => Step = OnboardingStep.Done;

    [RelayCommand]
    private void Back() => Step = Step == OnboardingStep.Done ? OnboardingStep.Ai : OnboardingStep.Level;

    [RelayCommand]
    private async Task TestConnectionAsync()
    {
        SaveProvider();
        IsTesting = true;
        TestStatus = string.Empty;
        AnalysisResult<Core.Ai.Analysis.ParagraphTranslation> result;
        try
        {
            result = await analysis.TranslateParagraphAsync(Texts.ConnectionTestSample, new AnalysisOptions(ExplanationDepth.Standard, PrivateSource: false));
        }
        finally
        {
            IsTesting = false;
        }

        TestStatus = result.Value is null ? Texts.AnalysisError(result.Status) : Texts.ConnectionOk(result.Value.Translation);
    }

    [RelayCommand]
    private void Finish()
    {
        settings.Update(s => s.OnboardingCompleted = true);
        Finished?.Invoke(this, EventArgs.Empty);
    }

    partial void OnStepChanged(OnboardingStep value)
    {
        OnPropertyChanged(nameof(IsLevelStep));
        OnPropertyChanged(nameof(IsAiStep));
        OnPropertyChanged(nameof(IsDoneStep));
        OnPropertyChanged(nameof(CanGoBack));
    }

    private void SaveProfile()
    {
        LearningGoals goals = GoalChoices.Combine(Conversation, WorkReading, Exams, Basics);
        settings.Update(s =>
        {
            s.Level = Choices.ValueAt(Levels, LevelIndex, s.Level);
            s.Goals = goals;
        });
    }

    private void SaveProvider()
    {
        if (string.IsNullOrWhiteSpace(Provider.Model))
        {
            return;
        }

        Provider.SaveKey();
        ProviderSetting setting = Provider.ToSetting();
        settings.Update(s =>
        {
            // Only this row is replaced: other rows keep their keys, which only a confirmed removal deletes (D50, D70).
            s.Providers.RemoveAll(p => p.Id == setting.Id);
            s.Providers.Insert(0, setting);
        });
        clients.Reset();
    }
}