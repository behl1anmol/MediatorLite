namespace MediatorLite.SourceGeneration.Models;

/// <summary>
/// Internal mirror of <c>MediatorLite.MediatorLifetime</c> for the netstandard2.0 source generator.
/// Values must match <c>src/MediatorLite.Abstractions/Abstractions/Attributes.cs</c>.
/// </summary>
internal enum RegistrationLifetime
{
    Transient = 0,
    Scoped = 1,
    Singleton = 2
}