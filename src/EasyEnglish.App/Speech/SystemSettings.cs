namespace EasyEnglish.App.Speech;

// Windows Settings pages for what listening and speaking need (D115):
// https://learn.microsoft.com/windows/apps/develop/launch/launch-settings
public static class SystemSettings
{
    public static Uri Language { get; } = new("ms-settings:regionlanguage");

    public static Uri Microphone { get; } = new("ms-settings:privacy-microphone");
}