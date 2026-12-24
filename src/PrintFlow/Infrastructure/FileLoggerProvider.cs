using System.Text;

namespace PrintFlow.Infrastructure;

/// <summary>
/// Writes warnings and errors to one file per day in the logs folder and keeps the last
/// <see cref="KeepDays"/> files. Written here because ASP.NET Core has no file logger, and a
/// logging library would be a new dependency for a few lines of code.
/// </summary>
public sealed class FileLoggerProvider : ILoggerProvider
{
    public const int KeepDays = 30;

    private readonly string _directory;
    private readonly Lock _lock = new();
    private DateOnly _cleanedOn;

    public FileLoggerProvider(string directory)
    {
        _directory = directory;
        Directory.CreateDirectory(directory);
    }

    public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);

    public void Dispose()
    {
    }

    private void Write(string category, LogLevel level, string message, Exception? exception)
    {
        var now = DateTime.Now;
        var text = new StringBuilder()
            .Append(now.ToString("yyyy-MM-dd HH:mm:ss.fff")).Append(' ')
            .Append(level.ToString().ToUpperInvariant()).Append(' ')
            .Append(category).Append(": ").AppendLine(message);
        if (exception is not null)
        {
            text.AppendLine(exception.ToString());
        }

        lock (_lock)
        {
            try
            {
                File.AppendAllText(Path.Combine(_directory, $"printflow-{now:yyyyMMdd}.log"), text.ToString());
                RemoveOldFiles(DateOnly.FromDateTime(now));
            }
            catch (IOException)
            {
                // Logging must never break a request.
            }
        }
    }

    private void RemoveOldFiles(DateOnly today)
    {
        if (_cleanedOn == today)
        {
            return;
        }

        _cleanedOn = today;
        foreach (var file in Directory.GetFiles(_directory, "printflow-*.log").Order().SkipLast(KeepDays))
        {
            File.Delete(file);
        }
    }

    private sealed class FileLogger(FileLoggerProvider provider, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Warning && logLevel != LogLevel.None;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
            {
                provider.Write(category, logLevel, formatter(state, exception), exception);
            }
        }
    }
}
