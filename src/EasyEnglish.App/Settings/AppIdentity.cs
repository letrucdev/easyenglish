using System.Diagnostics;

using EasyEnglish.App.Capture;

namespace EasyEnglish.App.Settings;

// An app as the user recognises it: the name from its version info, its process name and where its .exe is.
public sealed record AppIdentity(string ProcessName, string DisplayName, string? ExePath)
{
    public static AppIdentity FromPath(string exePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(exePath);
        string processName = Path.GetFileNameWithoutExtension(exePath);
        string? description = null;
        try
        {
            description = FileVersionInfo.GetVersionInfo(exePath).FileDescription?.Trim();
        }
        catch (FileNotFoundException)
        {
            // The app was uninstalled since it was added: keep showing its process name.
        }

        return new AppIdentity(processName, string.IsNullOrWhiteSpace(description) ? processName : description, exePath);
    }

    public static AppIdentity FromName(string processName, string? exePath) =>
        exePath is not null && File.Exists(exePath) ? FromPath(exePath) with { ProcessName = processName } : new AppIdentity(processName, processName, exePath);

    // Windows shell parts such as the touch keyboard host; users never pick them.
    private static readonly string SystemAppsFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "SystemApps") + Path.DirectorySeparatorChar;

    // Apps with a window on screen, one entry per process name, without this app itself.
    public static IReadOnlyList<AppIdentity> Running()
    {
        int self = Environment.ProcessId;
        Dictionary<string, AppIdentity> apps = new(StringComparer.OrdinalIgnoreCase);
        foreach (Process process in Process.GetProcesses())
        {
            using (process)
            {
                try
                {
                    if (process.Id == self || process.MainWindowHandle == IntPtr.Zero || apps.ContainsKey(process.ProcessName))
                    {
                        continue;
                    }

                    if (ForegroundApp.ImagePath((uint)process.Id) is string path && !path.StartsWith(SystemAppsFolder, StringComparison.OrdinalIgnoreCase))
                    {
                        apps[process.ProcessName] = FromPath(path);
                    }
                }
                catch (InvalidOperationException)
                {
                    // The process exited while the list was being built.
                }
            }
        }

        return apps.Values.OrderBy(a => a.DisplayName, StringComparer.CurrentCultureIgnoreCase).ToList();
    }
}