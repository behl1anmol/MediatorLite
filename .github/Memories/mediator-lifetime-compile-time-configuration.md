# Memory: Compile-Time Mediator & Handler Lifetime Configuration

## Metadata
- PatternId: mediator-lifetime-configuration
- PatternVersion: 1
- Status: active
- Supersedes:
- CreatedAt: 2026-12-27
- LastValidatedAt: 2026-12-27
- ValidationEvidence: PR #46 / PR #47; `AttributeTests` (`MediatorLifetimeAttribute_SetsLifetime`, `MediatorLifetime_HasExplicitValues`) and `SourceGeneratorDriverTests` (emissions for default/`Transient`/`Scoped`/`Singleton`, foreign-namespace ignore, `MEDL1006` with and without handlers, and runtime DI `ValidateScopes = true, ValidateOnBuild = true` checks); `dotnet test MediatorLite.sln` 154/154 passed.

## Source Context
- Triggering task: Issue #34 (`[perf 4/11]`) evaluated making the hardcoded `Transient` handler lifetime configurable without violating Rule `90` (`AddMediatorLite()` stays argument-free). Implemented across PR #46 and PR #47 on branch `Anmol/issue-34`.
- Scope/system: `MediatorLite.Abstractions` (`Attributes.cs`), `MediatorLite.SourceGeneration` (`HandlerDiscoveryGenerator`, `LifetimeHelpers`, `RegistrationLifetime`, `AnalyzerReleases.Unshipped.md`), `MediatorLite` (`ServiceCollectionExtensions.cs`), and `.claude/rules/10-dispatch-invariants.md`.
- Date/time: 2026-12-27

## Memory
- Key fact or decision:
  1. **Compile-time assembly attribute:** Service lifetimes are configured via `[assembly: MediatorLifetime(MediatorLifetime)]` (keeping the `MediatorLifetime` / `MediatorLifetimeAttribute` names). Enum values are explicit (`Transient = 0`, `Scoped = 1`, `Singleton = 2`) and mirrored in the generator's internal `RegistrationLifetime` enum. Default when omitted is `Transient`.
  2. **Derived `SourceGeneratedMediator` lifetime:** Consumers do not configure the mediator lifetime separately; the generator derives it to prevent invalid pairs:
     - `Transient` *(default)* → handlers / notification handlers / validators / behaviors: `Transient`; `SourceGeneratedMediator`: **`Scoped`**.
     - `Scoped` → handlers / notification handlers / validators / behaviors: `Scoped`; `SourceGeneratedMediator`: **`Scoped`**.
     - `Singleton` → handlers / notification handlers / validators / behaviors: `Singleton`; `SourceGeneratedMediator`: **`Singleton`**.
     - Rationale for `Transient` → `Scoped` mediator: `SourceGeneratedMediator` captures the resolving `IServiceProvider` in `_sp`. Making it `Scoped` causes `ValidateScopes = true` (ASP.NET Core Development default) to fail immediately at startup if a `Singleton` injects `IMediator` while handlers may depend on scoped services (e.g., EF Core `DbContext`). Console apps, workers, and tests with `ValidateScopes = true` call `CreateScope()` before resolving `IMediator`.
  3. **Notification handler forwarding:** Each distinct concrete notification handler is registered once (`services.{lifetime}<THandler>()`), and every `INotificationHandler<T>` descriptor forwards to it via `new global::Microsoft.Extensions.DependencyInjection.ServiceDescriptor(typeof(INotificationHandler<T>), static sp => sp.GetRequiredService<THandler>(), lifetime)`. This ensures one shared instance per scope/singleton whether resolved concretely or by interface, while keeping unrolled `Publish_*` resolution allocation-free and compile-time ordered. Forwarding is kept for `Transient` too for consistency (revisiting `Transient` direct registration and MS.DI multi-dispose behavior is deferred as an optional item on #36).
     - **Disposal policy:** Because `Microsoft.Extensions.DependencyInjection` tracks both the inner `GetRequiredService<THandler>()` resolution and the outer factory descriptor without deduplicating, `IDisposable` / `IAsyncDisposable` notification handlers may have `Dispose()` / `DisposeAsync()` called more than once on scope/root disposal. Consistent with Microsoft's `IDisposable` guidelines, MediatorLite documents that `Dispose()` / `DisposeAsync()` must be idempotent.
  4. **Invalid value diagnostic (`MEDL1006`):** An unrecognized enum value (e.g., `(MediatorLifetime)99`) emits warning `MEDL1006` (`InvalidMediatorLifetime`, tracked in `AnalyzerReleases.Unshipped.md`) before the empty-handler early return in `Execute`, and falls back to `Transient` handlers with a `Scoped` mediator.
  5. **Keep DI scope validation enabled:** MediatorLite never disables `ValidateScopes` or `ValidateOnBuild`. Because the generator cannot inspect consumer DI registrations in `Program.cs`, `Singleton` requirements are documented prominently on `MediatorLifetimeAttribute`: all generated handlers, behaviors (including `FluentValidationBehavior<,>`, which caches `IEnumerable<IValidator<T>>` in its constructor), and discovered FluentValidation validators must be stateless, thread-safe, and free of scoped dependencies.
- Why it matters:
  - Keeps `AddMediatorLite()` argument-free (Rule `90`), avoids runtime option sprawl, remains AOT-friendly, and lets the generator know the configured lifetime statically for future optimizations (#35, #36).
  - Prevents silent captive-dependency bugs (e.g., a `Singleton` handler injecting a `Scoped` `IMediator` as happened when `Sample.SourceGen` opted into `Singleton` before mediator lifetime was wired) and prevents split notification-handler instances under `Scoped`/`Singleton`.
- Alternatives considered and rejected:
  - `AddGeneratedHandlers(ServiceLifetime)` runtime overload — hides lifetime from the generator, blocking compile-time specialization in #35 and running counter to Rule `90`'s intent.
  - `Singleton` as default — silent breaking change for existing consumers whose handlers hold mutable state or depend on scoped services.
  - `Transient` `IMediator` when handlers are `Transient` — allows a `Singleton` service to inject `IMediator` without triggering `ValidateScopes` at startup, deferring failures until runtime or leaking root-scoped dependencies in Production.

## Applicability
- When to reuse: Choosing or reviewing `MediatorLifetime` settings in consumer apps or benchmarks; evolving `LifetimeHelpers`, `GenerateRegistrationCode`, or `SourceGeneratedMediator`; implementing follow-up caching work in #35 and #36; adding future assembly-level compile-time attributes (follow the explicit-enum + namespace-safe `IsMediatorLiteAttribute` + `MEDL100x` pattern).
- Preconditions/limitations:
  - The attribute applies only to the handler assembly where `MediatorLite.SourceGeneration` runs.
  - `MediatorLifetime.Singleton` is all-or-nothing for the generated graph; apps with mixed scoped handlers/validators should use `Transient`, `Scoped`, or `IDbContextFactory<TContext>`.
  - Out-of-scope follow-ups: request dispatch optimization (#35), notification publish caching/dispatch (#36), and multi-interface `IRequestHandler<,>` instance sharing (separate from notification concrete+interface forwarding).

## Actionable Guidance
- Recommended future action: Preserve the derived mediator lifetime table, explicit enum values between `MediatorLifetime` and `RegistrationLifetime`, `static` forwarding `ServiceDescriptor` for notification handlers, and `MEDL1006` warning severity. Do not disable `ValidateScopes` or `ValidateOnBuild` in library code or samples.
- Related files/services/components:
  - `src/MediatorLite.Abstractions/Abstractions/Attributes.cs` (`MediatorLifetime`, `MediatorLifetimeAttribute`)
  - `src/MediatorLite.SourceGeneration/HandlerDiscoveryGenerator.cs` (`GetAssemblyDefaults`, `Execute`, `GenerateRegistrationCode`, `InvalidMediatorLifetime`)
  - `src/MediatorLite.SourceGeneration/Helpers/LifetimeHelpers.cs` (`ResolveHandlerLifetime`, `ResolveMediatorLifetime`)
  - `src/MediatorLite.SourceGeneration/Models/SourceGenerationEnums.cs` (`RegistrationLifetime`)
  - `src/MediatorLite.SourceGeneration/AnalyzerReleases.Unshipped.md` (`MEDL1006`)
  - `src/MediatorLite/Configuration/ServiceCollectionExtensions.cs` (`AddMediatorLite`)
  - `.claude/rules/10-dispatch-invariants.md` (Rule 3)
  - `tests/MediatorLite.Tests/UnitTests/AttributeTests.cs`
  - `tests/MediatorLite.Tests/UnitTests/SourceGeneratorDriverTests.cs`
- Related issues/memories: Issue #34 (`#issuecomment-8115084393`, `#issuecomment-8115085171`), PR #46, PR #47, Issue #35, Issue #36, `servicecollectionextensions-options-validation-risks`.
