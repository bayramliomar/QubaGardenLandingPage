using Microsoft.Extensions.Logging;

namespace QubaGarden.Infrastructure.Diagnostics;

/// <summary><c>Error</c> və <c>Critical</c> səviyyəli log-ları xətalar qovluğuna da yazır.</summary>
internal sealed class ErrorReportLogger(string service, ErrorReportDirectory directory, TimeProvider timeProvider)
    : ILoggerProvider, ILogger
{
    public ILogger CreateLogger(string categoryName) => this;

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => logLevel is LogLevel.Error or LogLevel.Critical;

    public void Log<TState>(
        LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if (!IsEnabled(logLevel))
        {
            return;
        }

        var text = formatter(state, exception);
        for (var error = exception; error is not null; error = error.InnerException)
        {
            text += $"\n{error.GetType().Name}: {error.Message}";
        }

        directory.Write(service, text, timeProvider.GetUtcNow());
    }

    public void Dispose()
    {
    }
}
