namespace MediatorLite.SourceGeneration.Models;

internal sealed record HandlerInterfaceInfo(
    string InterfaceType,
    string RequestType,
    string? ResponseType,
    EquatableArray<string> BaseTypes = default,
    bool RequestIsValueType = false,
    EquatableArray<string> ResponseBaseTypes = default);