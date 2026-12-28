namespace MediatorLite.SourceGeneration.Models;

internal sealed record BehaviorInterfaceInfo(
    string InterfaceType,
    string? RequestType,
    string? ResponseType,
    bool IsOpenGeneric);