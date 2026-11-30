// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Flowe.Integration.Tests.TestHost;

/// <summary>
/// The entries one class of the app logs, for tests of warnings meant for the operator. The app
/// writes everything else to the console as usual.
/// </summary>
public sealed class LogSink
{
    private readonly ConcurrentQueue<(LogLevel Level, string Message)> _entries = new();

    public IReadOnlyList<(LogLevel Level, string Message)> Entries => [.. _entries];

    public void Clear() => _entries.Clear();

    /// <summary>Sends what <typeparamref name="T"/> logs here instead of to the console.</summary>
    internal void Capture<T>(IServiceCollection services) =>
        services.AddSingleton<ILogger<T>>(new SinkLogger<T>(this));

    private void Add(LogLevel level, string message) => _entries.Enqueue((level, message));

    private sealed class SinkLogger<T>(LogSink sink) : ILogger<T>
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            sink.Add(logLevel, formatter(state, exception));
    }
}
