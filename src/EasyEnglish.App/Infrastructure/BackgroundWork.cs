using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EasyEnglish.App.Infrastructure;

public static partial class BackgroundWork
{
    // Starts work nobody awaits (from a property change or a constructor); a failure is logged instead of being lost.
    public static void Forget(this Task task)
    {
        ArgumentNullException.ThrowIfNull(task);
        _ = ObserveAsync(task);
    }

    private static async Task ObserveAsync(Task task)
    {
        try
        {
            await task;
        }
        catch (OperationCanceledException)
        {
            // Cancelled work has nothing to report.
        }
#pragma warning disable CA1031 // Nobody awaits this work, so this is the only place its failure can be logged.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            LogFailed(App.Services.GetRequiredService<ILogger<App>>(), exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Background work failed")]
    private static partial void LogFailed(ILogger logger, Exception exception);
}