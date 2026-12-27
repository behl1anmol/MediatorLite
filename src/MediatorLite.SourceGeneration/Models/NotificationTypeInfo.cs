namespace MediatorLite.SourceGeneration.Models;

internal sealed record NotificationTypeInfo(
    string TypeName,
    int? ExecutionStrategy,
    int? ErrorStrategy);