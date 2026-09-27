using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace ParqueSur.API.Tests;

/// <summary>Proveedor de logs que guarda cada entrada con los valores de sus scopes (lo que ve OpenTelemetry).</summary>
public sealed class LogCapture : ILoggerProvider, ISupportExternalScope
{
    private readonly ConcurrentQueue<CapturedLog> entries = new();
    private IExternalScopeProvider scopes = new LoggerExternalScopeProvider();

    public IReadOnlyCollection<CapturedLog> Entries => entries;

    /// <summary>Las entradas de un request, por su CorrelationId.</summary>
    public IReadOnlyList<CapturedLog> ForCorrelation(string correlationId) =>
        [.. entries.Where(e => e.Scope.TryGetValue("CorrelationId", out var id) && Equals(id, correlationId))];

    public ILogger CreateLogger(string categoryName) => new CapturingLogger(categoryName, this);

    public void SetScopeProvider(IExternalScopeProvider scopeProvider) => scopes = scopeProvider;

    public void Dispose() { }

    private sealed class CapturingLogger(string category, LogCapture owner) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => owner.scopes.Push(state);

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
                return;

            Dictionary<string, object?> scope = [];
            owner.scopes.ForEachScope((value, values) =>
            {
                if (value is IEnumerable<KeyValuePair<string, object?>> pairs)
                    foreach (var (key, item) in pairs)
                        values[key] = item;
            }, scope);
            Dictionary<string, object?> properties = [];
            if (state is IEnumerable<KeyValuePair<string, object?>> stateValues)
                foreach (var (key, item) in stateValues)
                    properties[key] = item;

            owner.entries.Enqueue(new CapturedLog(category, eventId.Id, formatter(state, exception), scope, properties));
        }
    }
}

public sealed record CapturedLog(
    string Category, int EventId, string Message, IReadOnlyDictionary<string, object?> Scope, IReadOnlyDictionary<string, object?> Properties);
