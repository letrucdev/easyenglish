using System.Globalization;

using EasyEnglish.Core.Ai;
using EasyEnglish.Core.Ai.Analysis;
using EasyEnglish.Core.Notebook;
using EasyEnglish.Core.Reminders;
using EasyEnglish.Core.Review;

using Microsoft.Windows.ApplicationModel.Resources;

namespace EasyEnglish.App.Infrastructure;

// User-facing texts used from code; XAML reads the same Strings/vi-VN/Resources.resw through x:Uid.
public static partial class Texts
{
    private static readonly ResourceLoader Loader = new();
    // The culture's short date and time (dd/MM/yyyy and HH:mm for vi-VN).
    private const string DateFormat = "d";
    private const string DayMonthFormat = "dd/MM";
    private const string TimeFormat = "t";
    private const string ListSeparator = ", ";

    private const string UsdFormat = "0.00";

    // D96: dates and numbers follow the app's first runtime language, the one its texts load in (vi-VN today):
    // https://learn.microsoft.com/windows/apps/design/globalizing/manage-language-and-region
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo(Windows.Globalization.ApplicationLanguages.Languages[0]);

    private static string Get(string key) => Loader.GetString(key);

    public static string LevelNote(CefrLevel level) => Format("LevelNote", level);

    // The fourth part of a package version (revision) stays 0 for this app, so it is left out.
    public static string AppVersion(Windows.ApplicationModel.PackageVersion version) =>
        Format("AppVersion", $"{version.Major}.{version.Minor}.{version.Build}");

    public static string ProviderNote(string provider) => Format("ProviderNote", provider);

    public static string ExistingNotice(DateTimeOffset savedAt) => Format("ExistingNotice", savedAt.ToLocalTime().ToString(DateFormat, Culture));

    public static string SavedCountStatus(int count) => Format("SavedCountStatus", count);

    public static string SelectedFormNote(string selected) => Format("SelectedFormNote", selected);

    public static string ParagraphTitle(int sentences) => Format("ParagraphTitle", sentences);

    public static string Usd(long microUsd) => Pricing.ToUsd(microUsd).ToString(UsdFormat, Culture);

    public static string SpendValue(MonthlySpend spend) => WithUnknownPrices(Format("SpendValue", Usd(spend.MicroUsd)), spend);

    public static string SpendWithLimit(MonthlySpend spend, long limitMicroUsd) => WithUnknownPrices(Format("SpendWithLimit", Usd(spend.MicroUsd), Usd(limitMicroUsd)), spend);

    // D72: calls to models with no known price are counted as 0, so the total is a lower bound.
    private static string WithUnknownPrices(string text, MonthlySpend spend) => spend.IncludesUnknownPrices ? Format("SpendIncludesUnknownPrices", text) : text;

    public static string Level(CefrLevel level) => Get($"Level{level}");

    public static string Provider(AiProvider provider) => Get($"Provider{provider}");

    public static string ModelTier(ModelTier tier) => Get($"ModelTier{tier}");

    public static string RemoveProviderTitle(string provider) => Format("RemoveProviderTitle", provider);

    public static string RemoveAppTitle(string app) => Format("RemoveAppTitle", app);

    // Shows only the last characters of a saved key, enough to tell which key it is.
    public static string StoredKeyHint(string? key)
    {
        const int VisibleChars = 4;
        return key is null || key.Length <= VisibleChars * 2 ? Get("StoredKeyUnreadable") : Format("StoredKeyHint", key[^VisibleChars..]);
    }

    public static string ProviderAndModel(ProviderConfig provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        return Format(nameof(ProviderAndModel), Provider(provider.Provider), provider.Model);
    }

    public static string Role(SegmentRole role) => role switch
    {
        SegmentRole.Subject => Get("RoleSubject"),
        SegmentRole.Verb => Get("RoleVerb"),
        SegmentRole.GrammaticalObject => Get("RoleObject"),
        SegmentRole.Complement => Get("RoleComplement"),
        SegmentRole.Adverbial => Get("RoleAdverbial"),
        SegmentRole.Conjunction => Get("RoleConjunction"),
        _ => Get("RoleOther"),
    };

    public static string AnalysisError(AnalysisStatus status) => status switch
    {
        AnalysisStatus.NoProviderConfigured => Get("ErrorNoProvider"),
        AnalysisStatus.PrivateNeedsOllama => Get("ErrorPrivateNeedsOllama"),
        AnalysisStatus.BudgetExceeded => Get("ErrorBudgetExceeded"),
        AnalysisStatus.ProviderUnreachable => Get("ErrorUnreachable"),
        _ => Get("ErrorFailed"),
    };

    public static string Kind(ItemKind kind) => Get($"Kind{kind}");

    public static string ItemCount(int count) => Format("ItemCount", count);

    public static string FilteredCount(int shown, int total) => Format("FilteredCount", shown, total);

    public static string LeechCount(int count) => Format("LeechCount", count);

    public static string LeechMessage(int lapses) => Format("LeechMessage", lapses);

    public static string DueBreakdown(int due, int fresh) => Format("DueBreakdown", due, fresh);

    public static string NextReviewAt(DateTimeOffset time) => Format("NextReviewAt", When(time));

    public static string SavedOn(DateTimeOffset time) => Format("SavedOn", Date(time));

    public static string DeleteItemTitle(string term) => Format("DeleteItemTitle", term);

    public static string ReviewStats(int reps, int lapses) => Format("ReviewStats", reps, lapses);

    public static string ReviewRemaining(int count) => Format("ReviewRemaining", count);

    public static string ReviewSummary(int count) => Format("ReviewSummary", count);

    public static string ExportDone(int count) => Format("ExportDone", count);

    public static string ImportDone(int added, int merged) => Format("ImportDone", added, merged);

    public static string TrayReviewDue(int count) => Format("TrayReviewDue", count);

    public static string TrayToolTipDue(int count) => Format("TrayToolTipDue", count);

    public static string TrayNextReminder(DateTimeOffset time) => Format("TrayNextReminder", When(time));

    public static string NotifyReminderHeader(int due) => Format("NotifyReminderHeader", due);

    public static string NotifyRepeatHeader(int due) => Format("NotifyRepeatHeader", due);

    public static string NotifyProgressHeader(int number, int due) => Format("NotifyProgressHeader", number, due);

    public static string NotifyYouTyped(string typed) =>
        string.IsNullOrWhiteSpace(typed) ? Get("NotifyNothingTyped") : Format("NotifyYouTyped", typed);

    public static string NotifyTermMeaning(string term, string meaning) =>
        string.IsNullOrWhiteSpace(meaning) ? term : Format("NotifyTermMeaning", term, meaning);

    // "Next review: Forgot 10 min · Hard 6 days · Good 8 days · Easy 14 days".
    public static string NotifyIntervals(IReadOnlyDictionary<ReviewRating, TimeSpan> intervals)
    {
        ArgumentNullException.ThrowIfNull(intervals);
        IEnumerable<string> parts = intervals.OrderBy(p => p.Key).Select(p => Format("NotifyInterval", RatingWord(p.Key), Interval(p.Value)));
        return Format("NotifyIntervals", JoinPairs(parts));
    }

    public static string RatingWord(ReviewRating rating) => Get($"Rating{rating}");

    public static string RatingAgain => RatingWord(ReviewRating.Again);

    public static string RatingHard => RatingWord(ReviewRating.Hard);

    public static string RatingGood => RatingWord(ReviewRating.Good);

    public static string RatingEasy => RatingWord(ReviewRating.Easy);

    public static string Verdict(AnswerCheck check)
    {
        ArgumentNullException.ThrowIfNull(check);
        return Get(check.IsExact ? "VerdictExact" : check.IsClose ? "VerdictClose" : "VerdictWrong");
    }

    // What Windows heard when the learner spoke, and whether it was sure (D115).
    public static string Heard(string text, bool confident) => Format(confident ? "HeardText" : "HeardTextUnsure", text);

    public static string ListenProblem(Speech.ListenStatus status) => Get($"Listen{status}");

    // Two parts of one line, such as "Exact · take off: cất cánh".
    public static string Pair(string first, string second) => Format("Pair", first, second);

    // Two statements one after the other, such as a footnote's level and source.
    public static string Sentences(string first, string second) => Format(nameof(Sentences), first, second);

    // One statement a line; empty ones are left out.
    public static string Lines(params string[] lines) => string.Join(Environment.NewLine, lines.Where(l => l.Length > 0));

    public static string JoinPairs(IEnumerable<string> parts) => parts.DefaultIfEmpty(string.Empty).Aggregate(Pair);

    // "1. ..." on one line each, for a list of senses.
    public static string NumberedLines(IEnumerable<string> lines) =>
        string.Join(Environment.NewLine, lines.Select((line, index) => Format("NumberedLine", index + 1, line)));

    // The senses kept as one saved meaning, such as "cất cánh; bỏ ra".
    public static string MeaningList(IEnumerable<string> senses) => senses.DefaultIfEmpty(string.Empty).Aggregate((first, second) => Format("MeaningPair", first, second));

    public static string NotifyDoneTitle(int count) => Format("NotifyDoneTitle", count);

    public static string NotifyMoreDue(int count) => Format("NotifyMoreDue", count);

    // Titled with its dates, since a missed report is sent later, in the next week (D67).
    public static string NotifyWeeklyTitle(DateOnly weekStart, int learned, int reviews) => Format(
        "NotifyWeeklyTitle",
        weekStart.ToString(DayMonthFormat, Culture),
        LocalCalendar.WeekDay(weekStart, DayOfWeek.Sunday).ToString(DayMonthFormat, Culture),
        learned,
        reviews);

    public static string NotifyWeeklyForgotten(IEnumerable<string> terms) => Format("NotifyWeeklyForgotten", string.Join(ListSeparator, terms));

    // "Remembered 88% · studied 5 of 7 days"; no retention until a learned card was answered this week.
    public static string WeeklyRetentionAndDays(double? retention, int days) => retention is double share
        ? Format("WeeklyRetentionAndDays", Percent(share), days, LocalCalendar.DaysPerWeek)
        : Format("WeeklyDaysOnly", days, LocalCalendar.DaysPerWeek);

    public static string Percent(double share) => share.ToString("0%", Culture);

    public static string NearLimitWarning => Format(nameof(NearLimitWarning), Percent((double)Pricing.LimitWarningShare));

    public static string RemoveAppName(string app) => Format(nameof(RemoveAppName), app);

    public static string SavedCardName(string count) => Format(nameof(SavedCardName), count);

    public static string NotebookRowName(string term, string kind, bool isLeech) => Format(isLeech ? "NotebookRowLeechName" : "NotebookRowName", term, kind);

    public static string WeekDays(int days) => Format("WeekDaysValue", days, LocalCalendar.DaysPerWeek);

    // The week as the app culture's calendar shows it (Monday first for vi-VN), with its day labels ("T2" ... "CN").
    public static IReadOnlyList<DayOfWeek> WeekInOrder { get; } = Enumerable.Range(0, LocalCalendar.DaysPerWeek)
        .Select(offset => (DayOfWeek)(((int)Culture.DateTimeFormat.FirstDayOfWeek + offset) % LocalCalendar.DaysPerWeek))
        .ToList();

    public static string Weekday(DayOfWeek day) => Culture.DateTimeFormat.GetShortestDayName(day);

    public static string WeekdayName(DayOfWeek day) => Culture.DateTimeFormat.GetDayName(day);

    public static string RemoveReminderTimeName(TimeSpan time) => Format(nameof(RemoveReminderTimeName), TimeOnly.FromTimeSpan(time).ToString(TimeFormat, Culture));

    public static string ConnectionOk(string translation) => Format(nameof(ConnectionOk), translation);

    public static string HowToStep2 => Format(nameof(HowToStep2), HotkeyKeys);

    public static string HotkeyFailedTitle => Format(nameof(HotkeyFailedTitle), HotkeyKeys);

    public static string TranslateToolTip => Format(nameof(TranslateToolTip), HotkeyKeys);

    public static string TriggerHotkey => Format(nameof(TriggerHotkey), HotkeyKeys);

    public static string RetentionDescription => Format(nameof(RetentionDescription), Percent(ReviewOptions.Default.DesiredRetention));

    public static string NextReminder(DateTimeOffset? time) => time is DateTimeOffset next ? Format("NextReminderAt", When(next)) : Get("NoNextReminder");

    public static string TimeOfDay(TimeOnly time) => time.ToString(TimeFormat, Culture);

    public static string RemoveReminderTimeTitle(TimeOnly time) => Format("RemoveReminderTimeTitle", TimeOfDay(time));

    public static string ContextSource(string? app, DateTimeOffset capturedAt) =>
        string.IsNullOrWhiteSpace(app) ? Date(capturedAt) : Pair(app, Date(capturedAt));

    public static string Schedule(CardMemory card)
    {
        ArgumentNullException.ThrowIfNull(card);
        return card.State == CardState.New ? Get("ScheduleNew")
            : card.Due <= DateTimeOffset.UtcNow ? Get("ScheduleDue")
            : Format("ScheduleAt", When(card.Due));
    }

    public static string QuestionType(QuestionType type) => Get($"Question{type}");

    public static string Instruction(QuestionType type, ItemKind kind) => type switch
    {
        Core.Review.QuestionType.Cloze => Get("InstructionCloze"),
        Core.Review.QuestionType.TypeWord => Get("InstructionTypeWord"),
        Core.Review.QuestionType.Dictation => Get("InstructionDictation"),
        Core.Review.QuestionType.Speak => Get("InstructionSpeak"),
        _ => kind switch
        {
            ItemKind.Word or ItemKind.Phrase => Get("InstructionMeaningWord"),
            ItemKind.Sentence => Get("InstructionMeaningSentence"),
            ItemKind.Structure => Get("InstructionMeaningStructure"),
            _ => Get("InstructionMeaningGrammar"),
        },
    };

    // Rounded like Anki's button labels: minutes, hours, days, then months and years.
    public static string Interval(TimeSpan interval)
    {
        const double DaysPerMonth = 30.4;
        const double DaysPerYear = 365;
        if (interval < TimeSpan.FromHours(1))
        {
            return Format("IntervalMinutes", Math.Max(1, (int)Math.Round(interval.TotalMinutes)));
        }

        if (interval < TimeSpan.FromDays(1))
        {
            return Format("IntervalHours", (int)Math.Round(interval.TotalHours));
        }

        double days = interval.TotalDays;
        return days < DaysPerMonth ? Format("IntervalDays", (int)Math.Round(days))
            : days < DaysPerYear ? Format("IntervalMonths", Math.Round(days / DaysPerMonth, 1))
            : Format("IntervalYears", Math.Round(days / DaysPerYear, 1));
    }

    // "today at 14:30", "tomorrow at 08:00", or a date.
    public static string When(DateTimeOffset time)
    {
        DateTime local = time.ToLocalTime().DateTime;
        DateTime today = DateTime.Today;
        string clock = local.ToString(TimeFormat, Culture);
        return local.Date == today ? Format("WhenToday", clock)
            : local.Date == today.AddDays(1) ? Format("WhenTomorrow", clock)
            : Format("WhenDate", local.ToString(DateFormat, Culture));
    }

    private static string Date(DateTimeOffset time) => time.ToLocalTime().ToString(DateFormat, Culture);

    public static string WidgetReviewNow(int due) => Format("WidgetReviewNow", due);

    public static string WidgetCaption(string kind, bool due) => Format(due ? "WidgetCaptionDue" : "WidgetCaptionLearned", kind);

    private static string Format(string key, params object[] values) => string.Format(Culture, Get(key), values);
}