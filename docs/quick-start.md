# Quick Start Guide

Get started with MediatorLite v2 in minutes.

## Installation

```bash
dotnet add package MediatorLite
dotnet add package MediatorLite.SourceGeneration   # Required for O(1 dispatch
```

> ⚠️ **v2 Requirement:** Source generation is the **only** dispatch mechanism. Without `MediatorLite.SourceGeneration`, dispatch throws an `InvalidOperationException` with setup guidance on first use.

Optional (when a project only needs request/notification/validation contracts):

```bash
dotnet add package MediatorLite.Abstractions
```

## Package Selection and Versioning

Use this as a quick rule set for new users.

| Project Type | Install |
|--------------|---------|
| Application/API (v2) | `MediatorLite` + `MediatorLite.SourceGeneration` (both required) |
| Shared contracts library | `MediatorLite.Abstractions` |

How transitive install works:
- Installing `MediatorLite` also installs `MediatorLite.Abstractions`.
- Installing only `MediatorLite.SourceGeneration` does not install runtime contracts.

Compatibility matrix (safe combinations):

| Abstractions | MediatorLite | SourceGeneration | Supported |
|--------------|--------------|------------------|-----------|
| 2.x | 2.x | 2.x | Yes (recommended) |
| transitive | 2.x | 2.x | Yes |
| 2.x | 2.x | not installed | No (dispatch throws — no fallback) |
| 2.x | not installed | 2.x | No |
| 1.x | 2.x | 2.x | No |
| 2.x | 2.x | 1.x | No |

Versioning guideline:
- Keep all packages on the same major and minor version.
- Patch versions can differ, but lockstep is recommended for beginners.

## 1. Define a Request and Handler

```csharp
// Define a query request
public record GetUserQuery(int Id) : IRequest<User>;

// Define the response type
public record User(int Id, string Name, string Email);

// Implement the handler
public class GetUserQueryHandler : IRequestHandler<GetUserQuery, User>
{
    private readonly IUserRepository _repository;

    public GetUserQueryHandler(IUserRepository repository)
    {
        _repository = repository;
    }

    public async ValueTask<User> HandleAsync(GetUserQuery request, CancellationToken cancellationToken = default)
    {
        return await _repository.GetByIdAsync(request.Id, cancellationToken);
    }
}
```

## 2. Register Services

### Source-Generated Registration (Required for v2)

**You must call `AddGeneratedHandlers()` before `AddMediatorLite()`** to enable O(1) dispatch:

```csharp
using MediatorLite.Generated;

services
    .AddGeneratedHandlers()   // Registers handlers and the generated IMediator (typed dispatch)
    .AddMediatorLite();       // Optional diagnostic fallback; call order doesn't matter
```

`AddGeneratedHandlers()` registers:
- All `IRequestHandler<,>` implementations
- All `INotificationHandler<>` implementations
- All `IPipelineBehavior<,>` implementations (ordered by `[BehaviorOrder]`)
- The source-generated `IMediator` implementation (`Scoped` for `Transient`/`Scoped` lifetimes, `Singleton` for `Singleton`; typed switch dispatch, no reflection, no boxing)

### Service Lifetimes

By default, MediatorLite registers handlers, notification handlers, validators, and behaviors as `Transient`, and the generated `IMediator` as `Scoped`. You can configure this at compile time via `[assembly: MediatorLifetime(...)]` in the handler assembly:

```csharp
[assembly: MediatorLite.MediatorLifetime(MediatorLite.MediatorLifetime.Scoped)]
// or:
[assembly: MediatorLite.MediatorLifetime(MediatorLite.MediatorLifetime.Singleton)]
```

| Attribute | Handlers / Notification Handlers / Validators / Behaviors | `SourceGeneratedMediator` |
|-----------|------------------------------------------------------------|---------------------------|
| Omitted / `MediatorLifetime.Transient` *(default)* | `Transient` | `Scoped` |
| `MediatorLifetime.Scoped` | `Scoped` | `Scoped` |
| `MediatorLifetime.Singleton` | `Singleton` | `Singleton` |

Unrecognized enum values (such as `(MediatorLifetime)99`) report compiler warning `MEDL1006` and fall back to `Transient` (with a `Scoped` mediator).

> ⚠️ **`Singleton` caveat:** All generated request handlers, notification handlers, pipeline behaviors (including `FluentValidationBehavior<,>`, which caches `IEnumerable<IValidator<T>>` in its constructor), and discovered FluentValidation validators must be stateless, thread-safe, and free of scoped dependencies (such as EF Core `DbContext`). Never disable DI's `ValidateScopes` or `ValidateOnBuild` — rely on them in Development and tests to catch captive dependencies.

> ℹ️ **Disposable notification handlers:** Because each `INotificationHandler<T>` registration forwards to its concrete handler descriptor via a factory lambda, `Microsoft.Extensions.DependencyInjection` may track the same instance more than once and invoke `Dispose()` / `DisposeAsync()` multiple times when a scope (or the root provider) is disposed. Following [Microsoft's `IDisposable` guidelines](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/dispose-pattern), ensure `Dispose()` / `DisposeAsync()` is idempotent (safe to call more than once):
>
> ```csharp
> public sealed class MyNotificationHandler : INotificationHandler<OrderPlaced>, IDisposable
> {
>     private bool _disposed;
>     private readonly FileStream _stream = ...;
>
>     public void Dispose()
>     {
>         if (_disposed) return;   // Safe if called more than once
>         _disposed = true;
>         _stream.Dispose();
>     }
> }
> ```

#### Why `SourceGeneratedMediator` is `Scoped` when handlers are `Transient`

Think of .NET's dependency injection container (`IServiceProvider`) as a **service desk** that builds objects:

- **Root provider** = the **main lobby desk**. Objects created here live for the entire lifetime of the app.
- **Scope** = a **private meeting room** created for one HTTP request (or one `using var scope = provider.CreateScope()`). Per-request services like an EF Core `DbContext` live here and are disposed when the room closes.
- **`SourceGeneratedMediator`** = a **receptionist** holding a phone line (`_sp`) to whichever desk created it — either the main lobby or a meeting room. On each `SendAsync` / `PublishAsync`, it calls that desk to resolve handlers and behaviors.
- **`ValidateScopes = true`** = a **safety guard** (enabled automatically in ASP.NET Core **Development**) that enforces two rules:
  1. A **Singleton** (lives forever) cannot inject a **Scoped** (per-request) service.
  2. You cannot resolve a **Scoped** service directly from the **root provider** (main lobby).

**Example A — A `Singleton` background job injects `IMediator`:**

```csharp
// Lives forever (Singleton)
public sealed class NightlyCleanupService(IMediator mediator)
{
    public async Task RunAsync() => await mediator.SendAsync(new CleanupOrdersCommand());
}

// Created per call (Transient), but depends on DbContext (Scoped)
public sealed class CleanupOrdersHandler(AppDbContext db)
    : IRequestHandler<CleanupOrdersCommand, Unit>
{ ... }
```

Because `NightlyCleanupService` is a `Singleton`, DI builds it from the **root provider** — so any `IMediator` injected into it gets wired to the **main lobby**.

- **With `IMediator` registered as `Scoped` (MediatorLite's choice):** `ValidateScopes = true` **blocks this immediately at startup** because a `Singleton` cannot depend on a `Scoped` service. You fix it right away (e.g., inject `IServiceScopeFactory` and create a scope per run).
- **If `IMediator` were `Transient`:** Startup succeeds silently (a `Singleton` is allowed to depend on a `Transient`). The bug only surfaces **at runtime** when `CleanupOrdersCommand` executes and tries to resolve `AppDbContext` (`Scoped`) from the root provider — or worse, with scope validation off in Production, shares a single `DbContext` across the entire app lifetime.

**Example B — A console app or test resolves `IMediator` from the root provider:**

```csharp
var rootProvider = services.BuildServiceProvider(validateScopes: true);

// Throws when IMediator is Scoped — must create a scope first:
using var scope = rootProvider.CreateScope();
var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
await mediator.SendAsync(new PingQuery());
```

Because `IMediator` is `Scoped`, console apps, background workers, and tests with `ValidateScopes = true` must explicitly create a scope before resolving `IMediator`.

### Observability (on by default, compile-time opt-out)

Built-in logging and OpenTelemetry tracing are emitted inline by the source generator and are **on by default** (using cached `ILogger<IMediator>`, pre-compiled `LoggerMessage.Define` delegates guarded by `IsEnabled(LogLevel.Debug)`, and `ActivitySource.HasListeners()` checks). Opt out at compile time with assembly-level attributes:

```csharp
[assembly: DisableMediatorLogging]   // Generator emits no logging calls
[assembly: DisableMediatorTracing]   // Generator emits no ActivitySource calls
```

The log **level** is controlled through standard `Microsoft.Extensions.Logging` configuration. Generated code logs at `Debug` under the `MediatorLite.IMediator` category:

```csharp
services.AddLogging(b => b.AddFilter("MediatorLite.IMediator", LogLevel.Information));
```

For granular control, use the individual registration methods:

```csharp
services
    .AddGeneratedRequestHandlers()        // Only request handlers
    .AddGeneratedNotificationHandlers()   // Only notification handlers
    .AddGeneratedBehaviors()              // Only pipeline behaviors
    .AddMediatorLite();
```

### Manual DI Registration (Not Supported)

> ⚠️ **Not supported in v2:** There is no reflection fallback. Without `AddGeneratedHandlers()`, the `IMediator` registered by `AddMediatorLite()` throws an `InvalidOperationException` with setup guidance on first use — manual handler registrations alone cannot be dispatched.

```csharp
services.AddTransient<IRequestHandler<GetUserQuery, User>, GetUserQueryHandler>();
services.AddTransient<INotificationHandler<UserCreatedNotification>, SendWelcomeEmailHandler>();
services.AddMediatorLite();  // Without AddGeneratedHandlers(), dispatch throws at first use
```

### Excluding Types from Source Generation

Discovery is unconditional: every concrete handler in the compilation is registered. The
legacy `[MediatorGeneration(Skip = true)]` attribute is obsolete and has **no effect**. To
keep a handler out of registration, move it to an assembly the source generator does not
run on (for example, a test-support project).

## 3. Send Requests

```csharp
public class UserService
{
    private readonly IMediator _mediator;

    public UserService(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<User> GetUserAsync(int id, CancellationToken ct)
    {
        return await _mediator.SendAsync(new GetUserQuery(id), ct);
    }
}
```

## 4. Commands (No Return Value)

```csharp
// Command without response
public record DeleteUserCommand(int Id) : IRequest;

// Handler for void commands
public class DeleteUserCommandHandler : IRequestHandler<DeleteUserCommand>
{
    public async ValueTask HandleAsync(DeleteUserCommand request, CancellationToken cancellationToken = default)
    {
        await _repository.DeleteAsync(request.Id, cancellationToken);
    }
}
```

## 5. Notifications (Pub-Sub)

```csharp
// Define notification
public record UserCreatedNotification(int UserId, string Email) : INotification;

// Multiple handlers can subscribe
public class SendWelcomeEmailHandler : INotificationHandler<UserCreatedNotification>
{
    public async ValueTask HandleAsync(UserCreatedNotification notification, CancellationToken ct)
    {
        await _emailService.SendWelcomeAsync(notification.Email);
    }
}

public class CreateAuditLogHandler : INotificationHandler<UserCreatedNotification>
{
    public async ValueTask HandleAsync(UserCreatedNotification notification, CancellationToken ct = default)
    {
        await _auditService.LogAsync($"User {notification.UserId} created");
    }
}

// Publish notification
await _mediator.PublishAsync(new UserCreatedNotification(user.Id, user.Email));
```

## 6. Notification Execution Strategies (v2)

In v2, notification strategies are controlled via **compile-time attributes**, not runtime options:

```csharp
// Apply strategy via compile-time attributes (v2 approach)
[NotificationExecution(NotificationExecutionStrategy.Parallel)]
[NotificationError(NotificationErrorStrategy.ContinueAndAggregate)]
public record UserCreatedNotification(int UserId, string Email) : INotification;

// Or set an assembly-wide default once:
[assembly: DefaultNotificationExecution(NotificationExecutionStrategy.Parallel)]
[assembly: DefaultNotificationError(NotificationErrorStrategy.ContinueAndAggregate)]
```

> ⚠️ **v2 Change:** `MediatorOptions` is gone, `AddMediatorLite` no longer accepts a configure lambda, and the old `[NotificationOptions]` attribute has been **removed**. Use `[NotificationExecution]` / `[NotificationError]` (or their `[assembly: Default...]` counterparts) instead.

| Strategy | Behavior | Error Strategy |
|----------|----------|----------------|
| `Sequential` | Execute handlers one-by-one in order | Applies |
| `Parallel` | Execute all handlers concurrently | Always aggregates* |
| `StopOnFirst` | Stop after first successful handler | Applies |

> *Parallel mode always aggregates exceptions because concurrent tasks cannot be stopped mid-execution.

See [Notifications](notifications.md) for detailed strategy documentation and error handling patterns.

## 7. Source Generator Diagnostics

The source generator exposes handler counts for diagnostics:

```csharp
using MediatorLite.Generated;

Console.WriteLine($"Request handlers: {MediatorLiteRegistration.RequestHandlerCount}");
Console.WriteLine($"Notification handlers: {MediatorLiteRegistration.NotificationHandlerCount}");
Console.WriteLine($"Behaviors: {MediatorLiteRegistration.BehaviorCount}");
```

## Next Steps

- [Pipeline Behaviors](pipeline-behaviors.md) - Add logging, validation, and other cross-cutting concerns
- [Notifications](notifications.md) - Configure execution strategies and ordering
- [Migration from MediatR](migration-from-mediatr.md) - Migrate your existing MediatR code
