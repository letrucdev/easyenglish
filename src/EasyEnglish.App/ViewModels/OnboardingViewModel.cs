using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Settings;
using EasyEnglish.Core.Ai;

namespace EasyEnglish.App.ViewModels;

public sealed record LevelOption(CefrLevel Level, string Label);

public sealed partial class OnboardingViewModel(SettingsStore settings, AnalysisService analysis, IChatClientFactory clients, IModelCatalog catalog) : ObservableObject
{
    public const int LevelStep = 0;
    public const int AiStep = 1;
    public const int DoneStep = 2;

    public event EventHandler? Finished;

    public static IReadOnlyList<LevelOption> Levels { get; } =
        Enum.GetValues<CefrLevel>().Select(l => new LevelOption(l, Texts.Level(l))).ToList();

    public ProviderRowViewModel Provider { get; } = new(new ProviderSetting { Provider = AiProvider.Anthropic, Model = ProviderRowViewModel.DefaultClaudeModel }, catalog);

    [ObservableProperty]
    public partial int Step { get; set; }

    [ObservableProperty]
    public partial int LevelIndex { get; set; } = (int)settings.Current.Level;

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

    public bool IsLevelStep => Step == LevelStep;

    public bool IsAiStep => Step == AiStep;

    public bool IsDoneStep => Step == DoneStep;

    public bool CanGoBack => Step > LevelStep;

    [RelayCommand]
    private void Next()
    {
        if (Step == LevelStep)
        {
            SaveProfile();
        }
        else if (Step == AiStep)
        {
            SaveProvider();
        }

        Step = Math.Min(Step + 1, DoneStep);
    }

    [RelayCommand]
    private void Skip() => Step = DoneStep;

    [RelayCommand]
    private void Back() => Step = Math.Max(Step - 1, LevelStep);

    [RelayCommand]
    private async Task TestConnectionAsync()
    {
        SaveProvider();
        IsTesting = true;
        TestStatus = string.Empty;
        AnalysisResult<Core.Ai.Analysis.ParagraphTranslation> result =
            await analysis.TranslateParagraphAsync(Texts.Get("ConnectionTestSample"), new AnalysisOptions(ExplanationDepth.Standard, PrivateSource: false));
        IsTesting = false;
        TestStatus = result.Value is null ? Texts.AnalysisError(result.Status) : $"{Texts.Get("ConnectionOk")} {result.Value.Translation}";
    }

    [RelayCommand]
    private void Finish()
    {
        settings.Update(s => s.OnboardingCompleted = true);
        Finished?.Invoke(this, EventArgs.Empty);
    }

    partial void OnStepChanged(int value)
    {
        OnPropertyChanged(nameof(IsLevelStep));
        OnPropertyChanged(nameof(IsAiStep));
        OnPropertyChanged(nameof(IsDoneStep));
        OnPropertyChanged(nameof(CanGoBack));
    }

    private void SaveProfile()
    {
        LearningGoals goals = LearningGoals.None;
        goals |= Conversation ? LearningGoals.Conversation : LearningGoals.None;
        goals |= WorkReading ? LearningGoals.WorkReading : LearningGoals.None;
        goals |= Exams ? LearningGoals.Exams : LearningGoals.None;
        goals |= Basics ? LearningGoals.Basics : LearningGoals.None;
        settings.Update(s =>
        {
            s.Level = (CefrLevel)LevelIndex;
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
            s.Providers.RemoveAll(p => p.Provider == setting.Provider);
            s.Providers.Insert(0, setting);
        });
        clients.Reset();
    }
}