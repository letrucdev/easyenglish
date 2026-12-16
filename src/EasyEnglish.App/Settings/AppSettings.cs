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
    public AiProvider Provider { get; set; }

    public string Model { get; set; } = string.Empty;

    public string? Endpoint { get; set; }
}

public sealed class AppSettings
{
    public const long DefaultMonthlyLimitMicroUsd = 5 * Pricing.MicroUsdPerUsd;

    public bool OnboardingCompleted { get; set; }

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
}

[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true)]
[JsonSerializable(typeof(AppSettings))]
internal sealed partial class SettingsJsonContext : JsonSerializerContext;