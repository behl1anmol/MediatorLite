namespace MediatorLite.SourceGeneration.Models;

internal sealed record NotificationHandlerInterfaceInfo(
    string InterfaceType,
    string NotificationType,
    int? Order,
    EquatableArray<string> BaseTypes = default,
    int? ExecutionStrategy = null,
    int? ErrorStrategy = null);