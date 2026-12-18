using EasyEnglish.Core.Ai.Analysis;
using EasyEnglish.Core.Review;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace EasyEnglish.App.Infrastructure;

// Static helpers for x:Bind function bindings (preferred over IValueConverter in WinUI 3).
public static class Ui
{
    public static Visibility Show(bool value) => value ? Visibility.Visible : Visibility.Collapsed;

    public static Visibility Hide(bool value) => value ? Visibility.Collapsed : Visibility.Visible;

    public static Visibility ShowText(string? value) => string.IsNullOrWhiteSpace(value) ? Visibility.Collapsed : Visibility.Visible;

    public static Visibility HideText(string? value) => string.IsNullOrWhiteSpace(value) ? Visibility.Visible : Visibility.Collapsed;

    public static InfoBarSeverity ErrorOrSuccess(bool failed) => failed ? InfoBarSeverity.Error : InfoBarSeverity.Success;

    public static bool HasText(string? value) => !string.IsNullOrWhiteSpace(value);

    public static bool Not(bool value) => !value;

    public static string Choose(bool condition, string whenTrue, string whenFalse) => condition ? whenTrue : whenFalse;

    // Styles hold {ThemeResource} brushes, so the chip follows the element's theme; a brush read here would not.
    public static Style RoleChipStyle(SegmentRole role) => AppStyle(role switch
    {
        SegmentRole.Subject => "RoleSubjectChipStyle",
        SegmentRole.Verb => "RoleVerbChipStyle",
        SegmentRole.GrammaticalObject or SegmentRole.Complement => "RoleObjectChipStyle",
        SegmentRole.Adverbial => "RoleAdverbialChipStyle",
        _ => "RoleChipStyle",
    });

    public static Style DiffTextStyle(DiffKind kind) => AppStyle(kind switch
    {
        DiffKind.Missing => "DiffMissingTextStyle",
        DiffKind.Extra => "DiffExtraTextStyle",
        _ => "DiffSameTextStyle",
    });

    private static Style AppStyle(string key) => (Style)Application.Current.Resources[key];
}