; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
MEDL1006 | MediatorLite.Configuration | Warning | An unrecognized MediatorLifetime value was specified on [assembly: MediatorLifetime(...)]; falling back to Transient (with a Scoped mediator).

