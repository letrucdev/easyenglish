namespace EasyEnglish.App.Settings;

// Process-name rules for text capture. Names are compared without the ".exe" suffix, ignoring case.
public static class AppRules
{
    // Never read selections in these apps (decision D14): password managers and Windows sign-in or elevation prompts.
    public static IReadOnlySet<string> AlwaysExcluded { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "1Password", "Bitwarden", "KeePass", "KeePassXC", "LastPass", "Dashlane", "Enpass", "RoboForm", "NordPass", "Proton Pass",
        "CredentialUIBroker", "LogonUI", "consent",
    };

    // Ctrl+C means "interrupt" in terminals and the VS Code integrated terminal, so the clipboard fallback is never used there.
    public static IReadOnlySet<string> NoClipboardFallback { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "WindowsTerminal", "OpenConsole", "conhost", "cmd", "powershell", "pwsh", "wsl", "wezterm-gui", "alacritty", "mintty",
        "putty", "kitty", "Hyper", "Tabby", "Code", "Code - Insiders", "Cursor",
    };

    // Electron apps enable accessibility lazily and copy slowly, so the clipboard fallback waits longer for them.
    public static IReadOnlySet<string> SlowClipboardApps { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Slack", "Discord", "Notion", "Obsidian", "Figma", "Postman", "Signal", "WhatsApp", "Zalo",
    };

    public const string ExeSuffix = ".exe";

    public static string Normalize(string processName) =>
        processName.EndsWith(ExeSuffix, StringComparison.OrdinalIgnoreCase) ? processName[..^ExeSuffix.Length] : processName;

    public static bool Matches(IEnumerable<string> list, string processName)
    {
        string name = Normalize(processName);
        return list.Any(entry => string.Equals(Normalize(entry), name, StringComparison.OrdinalIgnoreCase));
    }

    public static bool IsExcluded(string processName, AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return Matches(AlwaysExcluded, processName) || Matches(settings.ExcludedApps, processName);
    }

    // D15, D71: an app is private when listed, and also when its name could not be read.
    public static bool IsPrivate(string? processName, AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return processName is null || Matches(settings.PrivateApps, processName);
    }
}