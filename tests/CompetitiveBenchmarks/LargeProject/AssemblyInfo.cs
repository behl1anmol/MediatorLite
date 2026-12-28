// MediatorLite diagnostics OFF -> this project measures MediatorLite's FAST path,
// matching the configuration used by the repo's own published benchmarks.
[assembly: MediatorLite.DisableMediatorLogging]
[assembly: MediatorLite.DisableMediatorTracing]
[assembly: MediatorLite.MediatorLifetime(MediatorLite.MediatorLifetime.Singleton)]
