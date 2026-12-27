namespace MediatorLite.SourceGeneration.Models;

internal readonly record struct AssemblyDefaults(
    int? ExecutionStrategy,
    int? ErrorStrategy,
    bool LoggingDisabled,
    bool TracingDisabled,
    RegistrationLifetime AssemblyLifetime);