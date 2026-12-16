using EasyEnglish.Core.Ai.Analysis;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace EasyEnglish.App.Infrastructure;

// Static helpers for x:Bind function bindings (preferred over IValueConverter in WinUI 3).
public static class Ui
{
    public static Visibility Show(bool value) => value ? Visibility.Visible : Visibility.Collapsed;

    public static Visibility Hide(bool value) => value ? Visibility.Collapsed : Visibility.Visible;

    public static Visibility ShowUnless(bool show, bool unless) => show && !unless ? Visibility.Visible : Visibility.Collapsed;

    public static Visibility ShowText(string? value) => string.IsNullOrWhiteSpace(value) ? Visibility.Collapsed : Visibility.Visible;

    public static Visibility HideText(string? value) => string.IsNullOrWhiteSpace(value) ? Visibility.Visible : Visibility.Collapsed;

    public static InfoBarSeverity ErrorOrSuccess(bool failed) => failed ? InfoBarSeverity.Error : InfoBarSeverity.Success;

    public static bool HasText(string? value) => !string.IsNullOrWhiteSpace(value);

    public static bool Not(bool value) => !value;

    public static Brush RoleBackground(SegmentRole role) => Brush($"{RoleKey(role)}BackgroundBrush");

    public static Brush RoleForeground(SegmentRole role) => Brush($"{RoleKey(role)}ForegroundBrush");

    private static string RoleKey(SegmentRole role) => role switch
    {
        SegmentRole.Subject => "RoleSubject",
        SegmentRole.Verb => "RoleVerb",
        SegmentRole.GrammaticalObject or SegmentRole.Complement => "RoleObject",
        SegmentRole.Adverbial => "RoleAdverbial",
        _ => "RoleNeutral",
    };

    private static Brush Brush(string key) => (Brush)Application.Current.Resources[key];
}