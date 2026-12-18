namespace EasyEnglish.Core.Capture;

// Process-name rules for text capture. Names are compared without the ".exe" suffix, ignoring case.
public static class ProcessRules
{
    public const string ExeSuffix = ".exe";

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

    public static string Normalize(string processName)
    {
        ArgumentNullException.ThrowIfNull(processName);
        return processName.EndsWith(ExeSuffix, StringComparison.OrdinalIgnoreCase) ? processName[..^ExeSuffix.Length] : processName;
    }

    public static bool Matches(IEnumerable<string> list, string processName)
    {
        string name = Normalize(processName);
        return list.Any(entry => string.Equals(Normalize(entry), name, StringComparison.OrdinalIgnoreCase));
    }

    public static bool IsExcluded(string processName, IEnumerable<string> excludedApps) =>
        Matches(AlwaysExcluded, processName) || Matches(excludedApps, processName);

    // D15, D71: an app is private when listed, and also when its name could not be read.
    public static bool IsPrivate(string? processName, IEnumerable<string> privateApps) =>
        processName is null || Matches(privateApps, processName);

    // D87: the Ctrl+C fallback runs only where nothing forbids it; a private app's copy would land in clipboard history.
    public static bool MayUseClipboard(string? processName, IEnumerable<string> privateApps, IEnumerable<string> excludedApps) =>
        processName is not null
        && !Matches(NoClipboardFallback, processName)
        && !IsExcluded(processName, excludedApps)
        && !IsPrivate(processName, privateApps);

    // D87, D71: a saved item is private when any of its sentences came from an app that is private now, or from an app
    // whose name could not be read.
    public static bool AnyFromPrivateApp(IEnumerable<string?> sourceApps, IEnumerable<string> privateApps)
    {
        List<string> listed = privateApps.ToList();
        return sourceApps.Any(app => IsPrivate(app, listed));
    }
}