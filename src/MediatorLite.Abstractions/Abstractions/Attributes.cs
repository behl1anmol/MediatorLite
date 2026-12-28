namespace MediatorLite;

/// <summary>
/// Defines how notification handlers should be executed.
/// </summary>
public enum NotificationExecutionStrategy
{
    /// <summary>
    /// Execute handlers one after another in order.
    /// This is the default strategy.
    /// </summary>
    Sequential = 0,

    /// <summary>
    /// Start all handlers before awaiting any of them (cooperative <see cref="ValueTask"/>
    /// fan-out). Handlers overlap at their await suspension points; there is no thread
    /// offload and no <c>Task.WhenAll</c>. Started handlers are awaited in start order.
    /// </summary>
    Parallel = 1,

    /// <summary>
    /// Stop execution after the first handler completes successfully.
    /// Useful for "first handler wins" or fallback scenarios.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Handlers are attempted in order (respecting <see cref="NotificationHandlerOrderAttribute"/>).
    /// Execution stops as soon as one handler succeeds without throwing.
    /// </para>
    /// <para>
    /// Behavior depends on the <see cref="NotificationErrorStrategy"/>:
    /// </para>
    /// <list type="bullet">
    /// <item>
    /// <description>
    /// <see cref="NotificationErrorStrategy.StopOnFirstError"/>: The first handler failure
    /// throws immediately; no fallback to subsequent handlers occurs.
    /// </description>
    /// </item>
    /// <item>
    /// <description>
    /// <see cref="NotificationErrorStrategy.ContinueAndAggregate"/>: On failure, the next
    /// handler is tried. If all handlers fail, an <see cref="AggregateException"/> containing
    /// all collected exceptions is thrown.
    /// </description>
    /// </item>
    /// </list>
    /// </remarks>
    StopOnFirst = 2
}

/// <summary>
/// Defines how errors should be handled during notification publishing.
/// </summary>
public enum NotificationErrorStrategy
{
    /// <summary>
    /// Stop execution immediately when a handler throws an exception.
    /// The exception is propagated to the caller.
    /// </summary>
    /// <remarks>
    /// When combined with <see cref="NotificationExecutionStrategy.StopOnFirst"/>,
    /// the first handler failure throws immediately with no fallback to subsequent handlers.
    /// </remarks>
    StopOnFirstError = 0,

    /// <summary>
    /// Continue executing all handlers even if some throw exceptions.
    /// All exceptions are collected and thrown as an <see cref="AggregateException"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// When combined with <see cref="NotificationExecutionStrategy.StopOnFirst"/>,
    /// a failing handler does not stop execution; the next handler is attempted.
    /// If all handlers fail, an <see cref="AggregateException"/> with all collected
    /// exceptions is thrown. If at least one handler succeeds, no exception is thrown.
    /// </para>
    /// <para>
    /// A handler's own <see cref="OperationCanceledException"/> is treated as an ordinary
    /// fault and aggregated like any other, unless the publish
    /// <see cref="CancellationToken"/> itself is cancelled — genuine cancellation surfaces
    /// as an unwrapped <see cref="OperationCanceledException"/>.
    /// </para>
    /// </remarks>
    ContinueAndAggregate = 1
}

/// <summary>
/// Specifies the dependency injection lifetime used for MediatorLite-generated registrations
/// in the assembly where the source generator runs.
/// </summary>
/// <remarks>
/// <para>
/// Apply via <see cref="MediatorLifetimeAttribute"/> at the assembly level.
/// </para>
/// <list type="table">
/// <listheader>
/// <term>Value</term>
/// <description>Handlers / behaviors / validators &amp; <c>SourceGeneratedMediator</c></description>
/// </listheader>
/// <item>
/// <term><see cref="Transient"/> (default)</term>
/// <description>Handlers, behaviors, and validators are <c>Transient</c>; <c>SourceGeneratedMediator</c> is <c>Scoped</c>.</description>
/// </item>
/// <item>
/// <term><see cref="Scoped"/></term>
/// <description>Handlers, behaviors, validators, and <c>SourceGeneratedMediator</c> are <c>Scoped</c>.</description>
/// </item>
/// <item>
/// <term><see cref="Singleton"/></term>
/// <description>Handlers, behaviors, validators, and <c>SourceGeneratedMediator</c> are <c>Singleton</c>.</description>
/// </item>
/// </list>
/// </remarks>
public enum MediatorLifetime
{
    /// <summary>
    /// Registers request handlers, notification handlers, validators, and pipeline behaviors as
    /// <c>Transient</c> (new instance per resolution), while registering the generated
    /// <see cref="IMediator"/> as <c>Scoped</c> so DI scope validation catches accidental
    /// <c>Singleton</c>-to-<see cref="IMediator"/> captive dependencies. This is the default.
    /// </summary>
    Transient = 0,

    /// <summary>
    /// Registers request handlers, notification handlers, validators, pipeline behaviors, and
    /// the generated <see cref="IMediator"/> as <c>Scoped</c> (one instance per DI scope).
    /// Safe for scoped dependencies such as EF Core <c>DbContext</c> and scoped repositories.
    /// </summary>
    Scoped = 1,

    /// <summary>
    /// Registers request handlers, notification handlers, validators, pipeline behaviors, and
    /// the generated <see cref="IMediator"/> as <c>Singleton</c> (one instance per application).
    /// All generated types must be stateless, thread-safe, and must not depend on scoped services.
    /// </summary>
    Singleton = 2
}

/// <summary>
/// Specifies the execution order of a notification handler.
/// </summary>
/// <remarks>
/// Lower values execute first. Handlers without this attribute default to order 0.
/// </remarks>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class NotificationHandlerOrderAttribute(int order) : Attribute
{
    /// <summary>
    /// Gets the execution order. Lower values execute first.
    /// </summary>
    public int Order { get; } = order;
}

/// <summary>
/// Specifies the notification execution strategy for a specific notification type at compile time.
/// </summary>
/// <remarks>
/// <para>
/// Apply this attribute to a notification class to set its execution strategy. Presence of the
/// attribute means the strategy is explicitly set and will override any assembly-level default
/// declared via <see cref="DefaultNotificationExecutionAttribute"/>. Absence of the attribute
/// means the strategy falls back to the assembly default (if any) or the library default
/// (<see cref="NotificationExecutionStrategy.Sequential"/>).
/// </para>
/// <para>
/// This attribute is consumed at compile time by the MediatorLite source generator; it has no
/// runtime effect.
/// </para>
/// </remarks>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
public sealed class NotificationExecutionAttribute(NotificationExecutionStrategy strategy) : Attribute
{
    /// <summary>
    /// Gets the execution strategy for this notification type.
    /// </summary>
    public NotificationExecutionStrategy Strategy { get; } = strategy;
}

/// <summary>
/// Specifies the notification error handling strategy for a specific notification type at compile time.
/// </summary>
/// <remarks>
/// <para>
/// Apply this attribute to a notification class to set its error handling strategy. Presence of
/// the attribute means the strategy is explicitly set and will override any assembly-level default
/// declared via <see cref="DefaultNotificationErrorAttribute"/>. Absence of the attribute means
/// the strategy falls back to the assembly default (if any) or the library default
/// (<see cref="NotificationErrorStrategy.StopOnFirstError"/>).
/// </para>
/// <para>
/// This attribute is consumed at compile time by the MediatorLite source generator; it has no
/// runtime effect.
/// </para>
/// </remarks>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
public sealed class NotificationErrorAttribute(NotificationErrorStrategy strategy) : Attribute
{
    /// <summary>
    /// Gets the error handling strategy for this notification type.
    /// </summary>
    public NotificationErrorStrategy Strategy { get; } = strategy;
}

/// <summary>
/// Specifies the assembly-wide default notification execution strategy at compile time.
/// </summary>
/// <remarks>
/// <para>
/// Apply this attribute at the assembly level to set the default execution strategy for all
/// notification types in the assembly. Per-notification <see cref="NotificationExecutionAttribute"/>
/// takes precedence when present. Absence of this attribute means notifications without an explicit
/// <see cref="NotificationExecutionAttribute"/> fall back to the library default
/// (<see cref="NotificationExecutionStrategy.Sequential"/>).
/// </para>
/// <para>
/// This attribute is consumed at compile time by the MediatorLite source generator; it has no
/// runtime effect.
/// </para>
/// </remarks>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false, Inherited = false)]
public sealed class DefaultNotificationExecutionAttribute(NotificationExecutionStrategy strategy) : Attribute
{
    /// <summary>
    /// Gets the assembly-wide default execution strategy.
    /// </summary>
    public NotificationExecutionStrategy Strategy { get; } = strategy;
}

/// <summary>
/// Specifies the assembly-wide default notification error handling strategy at compile time.
/// </summary>
/// <remarks>
/// <para>
/// Apply this attribute at the assembly level to set the default error handling strategy for all
/// notification types in the assembly. Per-notification <see cref="NotificationErrorAttribute"/>
/// takes precedence when present. Absence of this attribute means notifications without an explicit
/// <see cref="NotificationErrorAttribute"/> fall back to the library default
/// (<see cref="NotificationErrorStrategy.StopOnFirstError"/>).
/// </para>
/// <para>
/// This attribute is consumed at compile time by the MediatorLite source generator; it has no
/// runtime effect.
/// </para>
/// </remarks>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false, Inherited = false)]
public sealed class DefaultNotificationErrorAttribute(NotificationErrorStrategy strategy) : Attribute
{
    /// <summary>
    /// Gets the assembly-wide default error handling strategy.
    /// </summary>
    public NotificationErrorStrategy Strategy { get; } = strategy;
}

/// <summary>
/// Specifies the execution order of a pipeline behavior.
/// </summary>
/// <remarks>
/// Lower values execute first (outer behaviors wrap inner behaviors).
/// Behaviors without this attribute default to order 0.
/// </remarks>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class BehaviorOrderAttribute(int order) : Attribute
{
    /// <summary>
    /// Gets the execution order. Lower values execute first.
    /// </summary>
    public int Order { get; } = order;
}

/// <summary>
/// Controls source generation behavior for a specific type.
/// </summary>
/// <remarks>
/// Use this attribute to skip automatic source generation for specific handlers
/// when you need custom registration logic.
/// </remarks>
[Obsolete("This attribute is no longer valid with the complete source generator implementation.")]
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class MediatorGenerationAttribute : Attribute
{
    /// <summary>
    /// Gets or sets whether to skip source generation for this type.
    /// Default is false.
    /// </summary>
    public bool Skip { get; set; }
}

/// <summary>
/// Disables MediatorLite's built-in logging for the entire assembly at compile time.
/// </summary>
/// <remarks>
/// <para>
/// When this attribute is present, the MediatorLite source generator emits no logging calls
/// in the generated request dispatchers or notification publishers. The default (attribute absent)
/// is that built-in logging is enabled and emits <c>LogDebug</c> entries at the boundaries of
/// <see cref="IMediator.SendAsync{TResponse}"/> and <see cref="IMediator.PublishAsync{TNotification}"/>.
/// </para>
/// <para>
/// Log level is controlled via <c>Microsoft.Extensions.Logging</c> filter configuration (e.g.
/// <c>appsettings.json</c> or <c>AddFilter</c>), not by this attribute.
/// </para>
/// <para>
/// This attribute is consumed at compile time by the MediatorLite source generator; it has no
/// runtime effect.
/// </para>
/// </remarks>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false, Inherited = false)]
public sealed class DisableMediatorLoggingAttribute : Attribute { }

/// <summary>
/// Disables MediatorLite's built-in OpenTelemetry tracing for the entire assembly at compile time.
/// </summary>
/// <remarks>
/// <para>
/// When this attribute is present, the MediatorLite source generator emits no <see cref="System.Diagnostics.ActivitySource"/>
/// calls in the generated request dispatchers or notification publishers. The default (attribute absent)
/// is that tracing is enabled.
/// </para>
/// <para>
/// To toggle tracing at runtime, use an <see cref="System.Diagnostics.ActivityListener"/> or the
/// OpenTelemetry SDK instead — no listener means activity creation is near-zero cost anyway.
/// </para>
/// <para>
/// This attribute is consumed at compile time by the MediatorLite source generator; it has no
/// runtime effect.
/// </para>
/// </remarks>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false, Inherited = false)]
public sealed class DisableMediatorTracingAttribute : Attribute { }

/// <summary>
/// Configures the dependency injection lifetime used by the MediatorLite source generator for
/// all generated handlers, notification handlers, validators, pipeline behaviors, and the
/// generated <see cref="IMediator"/> in this assembly.
/// </summary>
/// <param name="lifetime">The desired lifetime preset for this assembly.</param>
/// <remarks>
/// <para>
/// This attribute is consumed at compile time by the MediatorLite source generator and applies
/// only to the assembly on which it is declared (the handler assembly where the generator runs).
/// When omitted, <see cref="MediatorLifetime.Transient"/> is used.
/// </para>
/// <para>
/// <strong>Why <see cref="MediatorLifetime.Transient"/> registers <see cref="IMediator"/> as <c>Scoped</c>:</strong>
/// The generated mediator holds the <see cref="IServiceProvider"/> that resolved it. Registering
/// it as <c>Scoped</c> causes DI scope validation (<c>ValidateScopes = true</c>, enabled by
/// default in ASP.NET Core Development) to fail immediately at startup if a <c>Singleton</c>
/// injects <see cref="IMediator"/> while handlers may depend on scoped services (such as an EF Core
/// <c>DbContext</c>). In console apps, background workers, or tests with <c>ValidateScopes = true</c>,
/// create a scope (<c>CreateScope()</c>) before resolving <see cref="IMediator"/>.
/// </para>
/// <para>
/// <strong>Warning for <see cref="MediatorLifetime.Singleton"/>:</strong>
/// All generated request handlers, notification handlers, pipeline behaviors (including
/// <c>FluentValidationBehavior&lt;,&gt;</c>), and discovered FluentValidation validators must be
/// stateless, thread-safe, and free of scoped dependencies (for example, <c>DbContext</c> or
/// scoped repositories). Because <c>FluentValidationBehavior&lt;,&gt;</c> caches its resolved
/// <c>IEnumerable&lt;IValidator&lt;T&gt;&gt;</c> in its constructor, manually registering or
/// overriding a validator as <c>Scoped</c> creates a captive dependency. The source generator
/// cannot inspect consumer DI registrations in <c>Program.cs</c>, so keep
/// <c>ValidateScopes</c> and <c>ValidateOnBuild</c> enabled in Development and tests to catch
/// misconfigurations. For applications with scoped handlers or validators, use
/// <see cref="MediatorLifetime.Transient"/>, <see cref="MediatorLifetime.Scoped"/>, or
/// <c>IDbContextFactory&lt;TContext&gt;</c>.
/// </para>
/// <para>
/// <strong>Disposable notification handlers:</strong>
/// Because each <see cref="INotificationHandler{TNotification}"/> registration forwards to its
/// concrete handler descriptor via a factory lambda, <c>Microsoft.Extensions.DependencyInjection</c>
/// may track the same instance more than once and invoke <see cref="IDisposable.Dispose"/> or
/// <see cref="IAsyncDisposable.DisposeAsync"/> multiple times on scope or root disposal (across
/// <see cref="MediatorLifetime.Transient"/>, <see cref="MediatorLifetime.Scoped"/>, and
/// <see cref="MediatorLifetime.Singleton"/>). Following Microsoft's <c>IDisposable</c>
/// guidelines, implement <c>Dispose()</c> / <c>DisposeAsync()</c> idempotently so repeated calls
/// are safe no-ops (for example, guard cleanup with a <c>_disposed</c> flag).
/// </para>
/// <para>
/// Unrecognized enum values (for example, an invalid cast such as <c>(MediatorLifetime)99</c>)
/// report compiler warning <c>MEDL1006</c> and fall back to <see cref="MediatorLifetime.Transient"/>
/// (with a <c>Scoped</c> mediator).
/// </para>
/// </remarks>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false, Inherited = false)]
public sealed class MediatorLifetimeAttribute(MediatorLifetime lifetime) : Attribute
{
    /// <summary>
    /// Gets the configured <see cref="MediatorLifetime"/> for the assembly.
    /// </summary>
    public MediatorLifetime Lifetime { get; } = lifetime;
}