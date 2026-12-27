using MediatorLite.SourceGeneration.Models;

namespace MediatorLite.SourceGeneration.Helpers;

internal static class LifetimeHelpers
{
    /// <summary>
    /// Resolves the registration lifetime for request handlers, notification handlers,
    /// validators, and pipeline behaviors. Default value is <c>Transient</c>.
    /// (<c>Transient = 0</c>, <c>Scoped = 1</c>, <c>Singleton = 2</c>)
    /// </summary>
    /// <param name="globals">The assembly-level defaults read from the compilation.</param>
    /// <returns>
    /// A tuple containing the DI extension method name for concrete/direct registrations
    /// and the fully qualified <c>ServiceLifetime</c> expression for forwarded registrations.
    /// </returns>
    public static (string ConcreteLifetime, string InterfaceLifetime) ResolveHandlerLifetime(AssemblyDefaults globals)
    {
        return globals.AssemblyLifetime switch
        {
            RegistrationLifetime.Transient => ("AddTransient", "global::Microsoft.Extensions.DependencyInjection.ServiceLifetime.Transient"),
            RegistrationLifetime.Scoped => ("AddScoped", "global::Microsoft.Extensions.DependencyInjection.ServiceLifetime.Scoped"),
            RegistrationLifetime.Singleton => ("AddSingleton", "global::Microsoft.Extensions.DependencyInjection.ServiceLifetime.Singleton"),
            _ => ("AddTransient", "global::Microsoft.Extensions.DependencyInjection.ServiceLifetime.Transient")
        };
    }

    /// <summary>
    /// Resolves the registration lifetime for the source-generated mediator.
    /// Maps <c>Transient</c> (0) and <c>Scoped</c> (1) to <c>AddScoped</c>, and
    /// <c>Singleton</c> (2) to <c>AddSingleton</c>. Default (including unknown values) is <c>AddScoped</c>.
    /// </summary>
    /// <param name="globals">The assembly-level defaults read from the compilation.</param>
    /// <returns>The DI extension method name denoting the mediator lifetime.</returns>
    public static string ResolveMediatorLifetime(AssemblyDefaults globals)
    {
        /*
         * 0 = Transient (mediator stays Scoped), 1 = Scoped, 2 = Singleton.
         * ref MediatorLite.Abstractions -> Attributes.cs
         */
        return globals.AssemblyLifetime switch
        {
            RegistrationLifetime.Transient or RegistrationLifetime.Scoped => "AddScoped",
            RegistrationLifetime.Singleton => "AddSingleton",
            _ => "AddScoped"
        };
    }
}