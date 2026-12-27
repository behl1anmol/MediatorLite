namespace MediatorLite.SourceGeneration.Models;

internal sealed record HandlerInfo(
    string ClassName,
    string Namespace,
    EquatableArray<HandlerInterfaceInfo> RequestHandlers,
    EquatableArray<NotificationHandlerInterfaceInfo> NotificationHandlers,
    bool HasUnsupportedGenericShape = false);