using System.Text.Json.Serialization;

using EasyEnglish.Core.Ai;
using EasyEnglish.Core.Reminders;
using EasyEnglish.Core.Review;

namespace EasyEnglish.App.Settings;

public enum TriggerMode
{
    ButtonFirst,
    AutoPopup,
    HotkeyOnly,
}

public enum Accent
{
    American,
    British,
}

public enum AppTheme
{
    System,
    Light,
    Dark,
}

public sealed class ProviderSetting
{
    // Stable across edits and moves; the row's API key is stored under it (D70). Settings written before D70 have none.
    public string? Id { get; set; }

    public AiProvider Provider { get; set; }

    public string Model { get; set; } = string.Empty;

    public string? Endpoint { get; set; }

    public static string NewId() => Guid.NewGuid().ToString("N");
}

public sealed class AppSettings
{
    public const long DefaultMonthlyLimitMicroUsd = 5 * Pricing.MicroUsdPerUsd;

    public bool OnboardingCompleted { get; set; }

    // The terms of use the user agreed to (D113); see TermsOfUse.
    public DateOnly? AcceptedTermsVersion { get; set; }

    public TriggerMode Trigger { get; set; } = TriggerMode.ButtonFirst;

    public bool AutoPronounce { get; set; }

    public CefrLevel Level { get; set; } = CefrLevel.B1;

    public LearningGoals Goals { get; set; } = LearningGoals.Conversation | LearningGoals.WorkReading | LearningGoals.Exams | LearningGoals.Basics;

    public Accent DefaultAccent { get; set; } = Accent.American;

    public List<ProviderSetting> Providers { get; set; } = [];

    public long? MonthlyLimitMicroUsd { get; set; } = DefaultMonthlyLimitMicroUsd;

    public Dictionary<string, ModelPrice> CustomPrices { get; set; } = [];

    public List<string> PrivateApps { get; set; } = [];

    public List<string> ExcludedApps { get; set; } = [];

    // Where the .exe of each listed app was found, so the list can show its name and icon.
    public Dictionary<string, string> AppPaths { get; set; } = [];

    public AppTheme Theme { get; set; } = AppTheme.System;

    // Review (D18 and phase 2 Q4): FSRS desired retention and new items introduced per day.
    public double DesiredRetention { get; set; } = ReviewOptions.Default.DesiredRetention;

    public int NewItemsPerDay { get; set; } = ReviewOptions.Default.NewItemsPerDay;

    // D115: listen-and-type and say-it-aloud questions, asked only when a voice or speech recognition is installed.
    public bool ListeningQuestions { get; set; } = true;

    public bool SpeakingQuestions { get; set; } = true;

    // Reminders (D62, D63, D67): local times on the ticked weekdays, and the Sunday report.
    public bool RemindersEnabled { get; set; } = ReminderPlan.Default.Enabled;

    public List<TimeOnly> ReminderTimes { get; set; } = [.. ReminderPlan.DefaultTimes];

    public List<DayOfWeek> ReminderDays { get; set; } = [.. ReminderPlan.Default.Days];

    public bool WeeklyReport { get; set; } = ReminderPlan.Default.WeeklyReport;

    public ReminderPlan ToReminderPlan() => new(
        RemindersEnabled,
        ReminderTimes.Distinct().Order().Take(ReminderPlan.MaxTimes).ToList(),
        ReminderDays.Distinct().ToList(),
        WeeklyReport);

    // Returns the rows that had no id yet (settings written before D70).
    public IReadOnlyList<ProviderSetting> AssignMissingProviderIds()
    {
        List<ProviderSetting> assigned = Providers.Where(p => string.IsNullOrEmpty(p.Id)).ToList();
        foreach (ProviderSetting provider in assigned)
        {
            provider.Id = ProviderSetting.NewId();
        }

        return assigned;
    }
}

[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true)]
[JsonSerializable(typeof(AppSettings))]
internal sealed partial class SettingsJsonContext : JsonSerializerContext;