namespace MediatorLite.SourceGeneration.Models;

internal sealed record ExpandedBehaviorInfo(
    string BehaviorTypeName,
    string RequestType,
    string ResponseType,
    string InterfaceType,
    int Order = 0);