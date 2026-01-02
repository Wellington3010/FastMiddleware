using System;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace FastMiddleware
{
    /// <summary>
    /// Configuration options for FastMiddleware registration.
    /// </summary>
    public class FastMiddlewareOptions
    {
        /// <summary>
        /// Gets or sets the assemblies to scan for handlers.
        /// If null or empty, all non-dynamic assemblies will be scanned.
        /// </summary>
        public Assembly[]? Assemblies { get; set; }

        /// <summary>
        /// Gets or sets the assembly name prefixes to filter when scanning.
        /// Only used when <see cref="Assemblies"/> is null or empty.
        /// </summary>
        public string[]? AssemblyPrefixes { get; set; }

        /// <summary>
        /// Gets or sets the service lifetime for handlers.
        /// Defaults to <see cref="ServiceLifetime.Scoped"/>.
        /// </summary>
        public ServiceLifetime HandlerLifetime { get; set; } = ServiceLifetime.Scoped;

        /// <summary>
        /// Gets or sets the service lifetime for the FastMiddleware instance.
        /// Defaults to <see cref="ServiceLifetime.Scoped"/>.
        /// </summary>
        public ServiceLifetime MiddlewareLifetime { get; set; } = ServiceLifetime.Scoped;
    }
}
