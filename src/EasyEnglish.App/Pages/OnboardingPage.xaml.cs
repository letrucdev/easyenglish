using EasyEnglish.App.ViewModels;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;

namespace EasyEnglish.App.Pages;

public sealed partial class OnboardingPage : Page
{
    public OnboardingPage()
    {
        ViewModel = App.Services.GetRequiredService<OnboardingViewModel>();
        InitializeComponent();
        ViewModel.Finished += (_, _) => App.FinishOnboarding();
    }

    public OnboardingViewModel ViewModel { get; }
}