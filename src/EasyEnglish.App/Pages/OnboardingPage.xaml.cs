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
    }

    public OnboardingViewModel ViewModel { get; }
}