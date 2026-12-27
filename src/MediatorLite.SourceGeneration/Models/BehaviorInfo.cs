namespace MediatorLite.SourceGeneration.Models;

internal sealed record BehaviorInfo(
    string ClassName,
    string Namespace,
    EquatableArray<BehaviorInterfaceInfo> BehaviorInterfaces,
    bool IsOpenGeneric,
    int Order = 0,
    bool HasUnsupportedOpenShape = false,
    bool RequestMustBeReferenceType = false);