using System.Globalization;

using Microsoft.Extensions.Logging;

namespace EasyEnglish.App.Infrastructure;

// Microsoft.Extensions.Logging ships no file provider; this one appends warnings and errors for diagnosis.
public sealed class FileLoggerProvider(string path) : ILoggerProvider
{
    private const string PreviousLogSuffix = ".old";
    private const long MaxBytes = 1_000_000;
    private readonly Lock gate = new();

    public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);

    public void Dispose()
    {
    }

    private void Write(string line)
    {
        lock (gate)
        {
            string? folder = Path.GetDirectoryName(path);
            if (folder is not null)
            {
                Directory.CreateDirectory(folder);
            }

            if (File.Exists(path) && new FileInfo(path).Length > MaxBytes)
            {
                File.Move(path, path + PreviousLogSuffix, overwrite: true);
            }

            File.AppendAllText(path, line + Environment.NewLine);
        }
    }

    private sealed class FileLogger(FileLoggerProvider provider, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Warning;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            string time = DateTimeOffset.Now.ToString("O", CultureInfo.InvariantCulture);
            string line = $"{time} [{logLevel}] {category}: {formatter(state, exception)}";
            if (exception is not null)
            {
                line += Environment.NewLine + exception;
            }

            provider.Write(line);
        }
    }
}