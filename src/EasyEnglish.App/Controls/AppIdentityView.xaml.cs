using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Settings;
using EasyEnglish.Core.Capture;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace EasyEnglish.App.Controls;

public sealed partial class AppIdentityView : UserControl
{
    public static readonly DependencyProperty AppProperty = DependencyProperty.Register(
        nameof(App), typeof(AppIdentity), typeof(AppIdentityView), new PropertyMetadata(null, OnAppChanged));

    public AppIdentityView() => InitializeComponent();

    public AppIdentity? App
    {
        get => (AppIdentity?)GetValue(AppProperty);
        set => SetValue(AppProperty, value);
    }

    private static void OnAppChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e) =>
        ((AppIdentityView)sender).ShowAsync(e.NewValue as AppIdentity).Forget();

    private async Task ShowAsync(AppIdentity? app)
    {
        NameText.Text = app?.DisplayName ?? string.Empty;
        FileText.Text = app is null ? string.Empty : app.ExePath is null ? app.ProcessName + ProcessRules.ExeSuffix : Path.GetFileName(app.ExePath);
        ShowIcon(null);
        ImageSource? icon = await AppIcons.LoadAsync(app?.ExePath);
        // A recycled list row may show another app by the time the icon is read.
        if (ReferenceEquals(App, app))
        {
            ShowIcon(icon);
        }
    }

    private void ShowIcon(ImageSource? icon)
    {
        IconImage.Source = icon;
        FallbackIcon.Visibility = icon is null ? Visibility.Visible : Visibility.Collapsed;
    }
}