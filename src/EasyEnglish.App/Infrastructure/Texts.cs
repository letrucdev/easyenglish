using System.Globalization;

using EasyEnglish.Core.Ai;
using EasyEnglish.Core.Ai.Analysis;

using Microsoft.Windows.ApplicationModel.Resources;

namespace EasyEnglish.App.Infrastructure;

// User-facing texts used from code; XAML reads the same Strings/vi-VN/Resources.resw through x:Uid.
public static class Texts
{
    private static readonly ResourceLoader Loader = new();
    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");

    public static string Get(string key) => Loader.GetString(key);

    public static string LevelNote(CefrLevel level) => Format("LevelNote", level);

    public static string ProviderNote(string provider) => Format("ProviderNote", provider);

    public static string ExistingNotice(DateTimeOffset savedAt) => Format("ExistingNotice", savedAt.ToLocalTime().ToString("dd/MM/yyyy", Vietnamese));

    public static string SavedCountStatus(int count) => Format("SavedCountStatus", count);

    public static string SelectedFormNote(string selected) => Format("SelectedFormNote", selected);

    public static string ParagraphTitle(int sentences) => Format("ParagraphTitle", sentences);

    public static string Usd(long microUsd) => (microUsd / (decimal)Pricing.MicroUsdPerUsd).ToString("0.00", Vietnamese);

    public static string SpendValue(long microUsd) => Format("SpendValue", Usd(microUsd));

    public static string SpendWithLimit(long spentMicroUsd, long limitMicroUsd) => Format("SpendWithLimit", Usd(spentMicroUsd), Usd(limitMicroUsd));

    public static string Level(CefrLevel level) => Get($"Level{level}");

    public static string Provider(AiProvider provider) => Get($"Provider{provider}");

    public static string ModelTier(ModelTier tier) => Get($"ModelTier{tier}");

    public static string RemoveProviderTitle(string provider) => Format("RemoveProviderTitle", provider);

    public static string RemoveAppTitle(string app) => Format("RemoveAppTitle", app);

    // Shows only the last characters of a saved key, enough to tell which key it is.
    public static string StoredKeyHint(string? key)
    {
        const int VisibleChars = 4;
        return key is null || key.Length <= VisibleChars * 2 ? Get("StoredKeyUnreadable") : Format("StoredKeyHint", $"••••{key[^VisibleChars..]}");
    }

    public static string ProviderAndModel(ProviderConfig provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        return $"{Provider(provider.Provider)} · {provider.Model}";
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

    private static string Format(string key, params object[] values) => string.Format(Vietnamese, Get(key), values);
}