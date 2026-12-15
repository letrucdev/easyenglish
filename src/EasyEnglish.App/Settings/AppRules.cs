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

    public static string Normalize(string processName) =>
        processName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? processName[..^4] : processName;

    public static bool Matches(IEnumerable<string> list, string processName)
    {
        string name = Normalize(processName);
        return list.Any(entry => string.Equals(Normalize(entry), name, StringComparison.OrdinalIgnoreCase));
    }
}