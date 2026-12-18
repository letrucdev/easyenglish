using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.ViewModels;

using Microsoft.Extensions.DependencyInjection;

namespace EasyEnglish.App.Pages;

public sealed partial class OnboardingPage : ResponsivePage
{
    public OnboardingPage()
    {
        ViewModel = App.Services.GetRequiredService<OnboardingViewModel>();
        InitializeComponent();
        ViewModel.Finished += (_, _) => App.FinishOnboarding();
        ViewModel.TermsAccepted += (_, _) => App.OnTermsAccepted();
        ViewModel.ExitRequested += (_, _) => App.ExitApp();
    }

    public OnboardingViewModel ViewModel { get; }
}