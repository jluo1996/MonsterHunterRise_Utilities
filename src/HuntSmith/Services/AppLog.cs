using log4net.Appender;
using log4net.Core;
using log4net.Layout;
using Microsoft.Extensions.Logging;

namespace HuntSmith.Services;

internal sealed class AppLog : IDisposable
{
    public static readonly EventId Display = new(100, "Display");
    public static readonly EventId UI = new(101, "UI");

    private readonly RollingFileAppender file;
    public string Path { get; }
    public event Action<LogLevel, string>? Status;

    public AppLog(string directory)
    {
        string timestamp = DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmss.fffffff'Z'",
            System.Globalization.CultureInfo.InvariantCulture);
        Path = System.IO.Path.Combine(directory, $"HuntSmith-{timestamp}-{Guid.NewGuid():N}.log");
        PatternLayout layout = new("%date [%level] %logger - %message%newline");
        file = new RollingFileAppender
        {
            File = Path,
            AppendToFile = true,
            RollingStyle = RollingFileAppender.RollingMode.Size,
            MaximumFileSize = "2MB",
            MaxSizeRollBackups = 5,
            StaticLogFileName = true,
            LockingModel = new FileAppender.MinimalLock(),
            Layout = layout
        };
        file.ActivateOptions();
    }

    public ILogger<T> For<T>()
    {
        return new Logger<T>(this);
    }

    public void Dispose()
    {
        file.Close();
    }

    private sealed class Logger<T>(AppLog owner) : ILogger<T>
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel level)
        {
            return level is >= LogLevel.Information and < LogLevel.None;
        }

        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(level))
            {
                return;
            }

            string message = formatter(state, exception);
            Level label = level >= LogLevel.Error ? Level.Error : level == LogLevel.Warning ? Level.Warn
                : id == Display ? new Level(Level.Info.Value, "Display")
                : id == UI ? new Level(Level.Info.Value, "UI") : Level.Info;
            owner.file.DoAppend(new LoggingEvent(typeof(Logger<T>), null, typeof(T).Name, label, message, exception));
            if (level >= LogLevel.Warning || id == Display)
            {
                owner.Status?.Invoke(level, exception is null ? message : "An operation failed. See Help > View Log for details.");
            }
        }
    }
}
