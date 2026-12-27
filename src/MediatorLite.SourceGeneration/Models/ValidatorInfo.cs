namespace MediatorLite.SourceGeneration.Models;

internal sealed record ValidatorInfo(
    string ClassName,
    string Namespace,
    EquatableArray<ValidatorTargetInfo> Targets);