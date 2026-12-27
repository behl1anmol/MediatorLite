using System.Collections.Generic;
using MediatorLite.SourceGeneration.Models;

namespace MediatorLite.SourceGeneration.Helpers;

internal static class LifetimeHelpers
{
    /// <summary>
    /// Resolves the registration lifetime for the handlers and notifications.
    /// Default value is Transient.
    /// (Transient = 0, Scoped = 1, Singleton = 2)
    /// </summary>
    /// <param name="globals"></param>
    /// <returns>A tuple of string and string denoting the concrete registration lifetime and interface registration lifetime.</returns>
    public static (string ConcreteLifetime, string InterfaceLifetime) ResolveHandlerLifetime(AssemblyDefaults globals)
    {
        return globals.AssemblyLifetime switch 
        {
            RegistrationLifetime.Transient => ("AddTransient", "global::Microsoft.Extensions.DependencyInjection.ServiceLifetime.Transient"),
            RegistrationLifetime.Scoped => ("AddScoped",  "global::Microsoft.Extensions.DependencyInjection.ServiceLifetime.Scoped"),
            RegistrationLifetime.Singleton => ("AddSingleton", "global::Microsoft.Extensions.DependencyInjection.ServiceLifetime.Singleton"),
            _ => ("AddTransient", "global::Microsoft.Extensions.DependencyInjection.ServiceLifetime.Transient")
        };
    }

    /// <summary>
    /// Resolves the registration lifetime for the source generated mediator.
    /// Default value is Scoped.
    /// (Scoped = 0, Scoped = 1, Singleton = 2)
    /// </summary>
    /// <param name="globals"></param>
    /// <returns>A string denoting the lifetime.</returns>
    public static string ResolveMediatorLifetime(AssemblyDefaults globals)
    {
        /*
         * 0 means Transient, 1 means Scoped, 2 means singleton
         * ref MediatorLite.Abstractions -> Attribute.cs
         */
        return globals.AssemblyLifetime switch
        {
            RegistrationLifetime.Transient or RegistrationLifetime.Scoped => "AddScoped",
            RegistrationLifetime.Singleton => "AddSingleton",
            _ => "AddScoped"
        };
    }
}