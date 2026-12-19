using Microsoft.Extensions.Logging;

namespace Cadence.Diagnostics;

/// <summary>Plugs <see cref="RollingFileLogger"/> into <c>ILogger</c>, so every component logs through one pipe.</summary>
public sealed class CadenceLoggerProvider : ILoggerProvider
{
    private readonly RollingFileLogger _log;
    private readonly LogLevel _minimum;

    public CadenceLoggerProvider(RollingFileLogger log, LogLevel minimum = LogLevel.Information)
    {
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _minimum = minimum;
    }

    public ILogger CreateLogger(string categoryName) => new CadenceLogger(_log, categoryName, _minimum);

    public void Dispose() => _log.Dispose();

    private sealed class CadenceLogger : ILogger
    {
        private readonly RollingFileLogger _log;
        private readonly string _category;
        private readonly LogLevel _minimum;

        public CadenceLogger(RollingFileLogger log, string category, LogLevel minimum)
        {
            _log = log;
            _category = category;
            _minimum = minimum;
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= _minimum && logLevel != LogLevel.None;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel)) return;
            _log.Write(logLevel, _category, formatter(state, exception), exception);
        }
    }
}
