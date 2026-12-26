using System.Collections.Concurrent;
using FluentAssertions;
using MediatorLite.Generated;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace MediatorLite.Tests.SourceGeneration;

/// <summary>
/// Runtime observability tests verifying the generated mediator's logging behavior,
/// message formatting, log-level filtering, error logging, and single IsEnabled guard
/// per emitted Debug log call.
/// </summary>
public class ObservabilityTests
{
    private const string MediatorLoggerCategory = "MediatorLite.IMediator";

    [Fact]
    public async Task SendAsync_WithDebugEnabled_LogsExpectedMessagesAndChecksIsEnabledOncePerLog()
    {
        // Arrange
        using var loggerProvider = new RecordingLoggerProvider(LogLevel.Debug);
        using var serviceProvider = BuildServiceProvider(loggerProvider, LogLevel.Debug);
        using var scope = serviceProvider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        // Act
        var result = await mediator.SendAsync(new GetUserByIdQuery(42));

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(42);
        result.Name.Should().Be("Test User");

        var entries = loggerProvider.EntriesFor(MediatorLoggerCategory);
        entries.Should().HaveCount(2);
        entries.Should().AllSatisfy(entry =>
        {
            entry.Level.Should().Be(LogLevel.Debug);
            entry.EventId.Should().Be(new EventId(0));
            entry.Exception.Should().BeNull();
        });
        entries.Select(e => e.Message).Should().Equal(
            $"Sending request {nameof(GetUserByIdQuery)}",
            $"Request {nameof(GetUserByIdQuery)} handled successfully");

        loggerProvider.GetDebugIsEnabledCalls(MediatorLoggerCategory).Should().Be(2);
    }

    [Fact]
    public async Task SendAsync_WithDebugFilteredOut_EmitsNoDebugLogs()
    {
        // Arrange
        using var loggerProvider = new RecordingLoggerProvider(LogLevel.Information);
        using var serviceProvider = BuildServiceProvider(loggerProvider, LogLevel.Information);
        using var scope = serviceProvider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        // Act
        var result = await mediator.SendAsync(new GetUserByIdQuery(42));

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(42);
        result.Name.Should().Be("Test User");

        loggerProvider.EntriesFor(MediatorLoggerCategory)
            .Should().NotContain(e => e.Level == LogLevel.Debug);
    }

    [Fact]
    public async Task SendAsync_WhenHandlerThrows_LogsErrorAndRethrows()
    {
        // Arrange
        using var loggerProvider = new RecordingLoggerProvider(LogLevel.Debug);
        using var serviceProvider = BuildServiceProvider(loggerProvider, LogLevel.Debug);
        using var scope = serviceProvider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        // Act
        Func<Task> act = async () => await mediator.SendAsync(new FailingRequest());

        // Assert
        var thrown = await act.Should().ThrowAsync<InvalidOperationException>();

        var errorEntry = loggerProvider.EntriesFor(MediatorLoggerCategory)
            .Should().ContainSingle(e => e.Level == LogLevel.Error)
            .Which;
        errorEntry.EventId.Should().Be(new EventId(0));
        errorEntry.Exception.Should().BeSameAs(thrown.Which);
        errorEntry.Message.Should().Be($"Error handling request {nameof(FailingRequest)}");
    }

    [Fact]
    public async Task PublishAsync_WithDebugEnabled_LogsExpectedMessagesAndChecksIsEnabledOncePerLog()
    {
        // Arrange
        UserCreatedEventHandler1.Reset();
        UserCreatedEventHandler2.Reset();
        UserCreatedEventHandler3.Reset();

        using var loggerProvider = new RecordingLoggerProvider(LogLevel.Debug);
        using var serviceProvider = BuildServiceProvider(loggerProvider, LogLevel.Debug);
        using var scope = serviceProvider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        // Act
        await mediator.PublishAsync(new UserCreatedEvent(1, "test@test.com"));

        // Assert
        var entries = loggerProvider.EntriesFor(MediatorLoggerCategory);
        entries.Should().HaveCount(2);
        entries.Should().AllSatisfy(entry =>
        {
            entry.Level.Should().Be(LogLevel.Debug);
            entry.EventId.Should().Be(new EventId(0));
            entry.Exception.Should().BeNull();
        });
        entries.Select(e => e.Message).Should().Equal(
            $"Publishing notification {nameof(UserCreatedEvent)}",
            $"Notification {nameof(UserCreatedEvent)} published successfully");

        loggerProvider.GetDebugIsEnabledCalls(MediatorLoggerCategory).Should().Be(2);
    }

    [Fact]
    public async Task PublishAsync_WhenHandlerThrows_LogsErrorAndRethrows()
    {
        // Arrange
        StopOnFirstWithStopOnFirstErrorEventFailingHandler.Reset();
        StopOnFirstWithStopOnFirstErrorEventSuccessHandler.Reset();

        using var loggerProvider = new RecordingLoggerProvider(LogLevel.Debug);
        using var serviceProvider = BuildServiceProvider(loggerProvider, LogLevel.Debug);
        using var scope = serviceProvider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        // Act
        Func<Task> act = async () => await mediator.PublishAsync(new StopOnFirstWithStopOnFirstErrorEvent("test"));

        // Assert
        var thrown = await act.Should().ThrowAsync<InvalidOperationException>();

        var errorEntry = loggerProvider.EntriesFor(MediatorLoggerCategory)
            .Should().ContainSingle(e => e.Level == LogLevel.Error)
            .Which;
        errorEntry.EventId.Should().Be(new EventId(0));
        errorEntry.Exception.Should().BeSameAs(thrown.Which);
        errorEntry.Message.Should().Be($"Error publishing notification {nameof(StopOnFirstWithStopOnFirstErrorEvent)}");
    }

    private static ServiceProvider BuildServiceProvider(
        RecordingLoggerProvider loggerProvider,
        LogLevel minimumLevel)
    {
        var services = new ServiceCollection();
        services.AddGeneratedHandlers();
        services.AddMediatorLite();
        services.AddLogging(builder =>
        {
            builder.ClearProviders();
            builder.SetMinimumLevel(minimumLevel);
            builder.AddProvider(loggerProvider);
        });

        return services.BuildServiceProvider();
    }

    private sealed record LogEntry(
        string Category,
        LogLevel Level,
        EventId EventId,
        string Message,
        Exception? Exception);

    private sealed class RecordingLoggerProvider : ILoggerProvider
    {
        private readonly ConcurrentDictionary<string, RecordingLogger> _loggers = new(StringComparer.Ordinal);
        private readonly ConcurrentQueue<LogEntry> _entries = new();
        private readonly LogLevel _minimumLevel;

        public RecordingLoggerProvider(LogLevel minimumLevel = LogLevel.Trace)
        {
            _minimumLevel = minimumLevel;
        }

        public ILogger CreateLogger(string categoryName) =>
            _loggers.GetOrAdd(categoryName, category => new RecordingLogger(category, _entries, _minimumLevel));

        public IReadOnlyList<LogEntry> EntriesFor(string categoryName) =>
            _entries.Where(e => string.Equals(e.Category, categoryName, StringComparison.Ordinal)).ToArray();

        public int GetDebugIsEnabledCalls(string categoryName) =>
            _loggers.TryGetValue(categoryName, out var logger) ? logger.DebugIsEnabledCalls : 0;

        public void Dispose()
        {
        }
    }

    private sealed class RecordingLogger : ILogger
    {
        private readonly string _categoryName;
        private readonly ConcurrentQueue<LogEntry> _entries;
        private readonly LogLevel _minimumLevel;
        private int _debugIsEnabledCalls;

        public RecordingLogger(string categoryName, ConcurrentQueue<LogEntry> entries, LogLevel minimumLevel)
        {
            _categoryName = categoryName;
            _entries = entries;
            _minimumLevel = minimumLevel;
        }

        public int DebugIsEnabledCalls => Volatile.Read(ref _debugIsEnabledCalls);

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel)
        {
            if (logLevel == LogLevel.Debug)
            {
                Interlocked.Increment(ref _debugIsEnabledCalls);
            }

            return logLevel != LogLevel.None && logLevel >= _minimumLevel;
        }

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            ArgumentNullException.ThrowIfNull(formatter);

            // Check the level directly rather than calling IsEnabled so DebugIsEnabledCalls
            // only counts external guard checks made by the mediator and LoggerMessage.Define.
            if (logLevel == LogLevel.None || logLevel < _minimumLevel)
            {
                return;
            }

            _entries.Enqueue(new LogEntry(
                _categoryName,
                logLevel,
                eventId,
                formatter(state, exception),
                exception));
        }
    }
}
