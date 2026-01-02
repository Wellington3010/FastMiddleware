using System;
using System.Linq;
using System.Reflection;
using FastMiddleware.Helpers;
using FastMiddleware.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace FastMiddleware.Extensions
{
    /// <summary>
    /// Extension methods for registering FastMiddleware services with the dependency injection container.
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Adds FastMiddleware services to the specified <see cref="IServiceCollection"/>.
        /// Scans all non-dynamic assemblies for handlers.
        /// </summary>
        /// <param name="services">The service collection to add services to.</param>
        /// <returns>The service collection for chaining.</returns>
        /// <remarks>
        /// WARNING: This overload scans all loaded assemblies which may include system assemblies.
        /// For production use, consider using an overload that specifies assemblies explicitly.
        /// </remarks>
        public static IServiceCollection AddFastMiddleware(this IServiceCollection services)
        {
            return services.AddFastMiddleware(options => { });
        }

        /// <summary>
        /// Adds FastMiddleware services to the specified <see cref="IServiceCollection"/>.
        /// Scans the specified assemblies for handlers.
        /// </summary>
        /// <param name="services">The service collection to add services to.</param>
        /// <param name="assemblies">The assemblies to scan for handlers.</param>
        /// <returns>The service collection for chaining.</returns>
        public static IServiceCollection AddFastMiddleware(this IServiceCollection services, params Assembly[] assemblies)
        {
            return services.AddFastMiddleware(options =>
            {
                options.Assemblies = assemblies;
            });
        }

        /// <summary>
        /// Adds FastMiddleware services to the specified <see cref="IServiceCollection"/>.
        /// Scans assemblies whose names start with the specified prefixes.
        /// </summary>
        /// <param name="services">The service collection to add services to.</param>
        /// <param name="assemblyPrefixes">The assembly name prefixes to filter by.</param>
        /// <returns>The service collection for chaining.</returns>
        public static IServiceCollection AddFastMiddleware(this IServiceCollection services, params string[] assemblyPrefixes)
        {
            return services.AddFastMiddleware(options =>
            {
                options.AssemblyPrefixes = assemblyPrefixes;
            });
        }

        /// <summary>
        /// Adds FastMiddleware services to the specified <see cref="IServiceCollection"/>
        /// with custom configuration options.
        /// </summary>
        /// <param name="services">The service collection to add services to.</param>
        /// <param name="configure">An action to configure the <see cref="FastMiddlewareOptions"/>.</param>
        /// <returns>The service collection for chaining.</returns>
        /// <exception cref="ArgumentNullException">Thrown when services or configure is null.</exception>
        public static IServiceCollection AddFastMiddleware(
            this IServiceCollection services,
            Action<FastMiddlewareOptions> configure)
        {
            ThrowHelper.ThrowIfNull(services, nameof(services));
            ThrowHelper.ThrowIfNull(configure, nameof(configure));

            var options = new FastMiddlewareOptions();
            configure(options);

            var assemblies = ResolveAssemblies(options);

            // Register FastMiddleware with configurable lifetime (default: Scoped)
            services.Add(new ServiceDescriptor(
                typeof(IFastMiddleware),
                typeof(FastMiddleware),
                options.MiddlewareLifetime));

            // Register handlers
            RegisterHandlers(services, assemblies, typeof(IRequestHandler<,>), options.HandlerLifetime);
            RegisterHandlers(services, assemblies, typeof(INotificationHandler<>), options.HandlerLifetime);

            return services;
        }

        /// <summary>
        /// Registers all handler implementations found in the specified assemblies.
        /// </summary>
        private static void RegisterHandlers(
            IServiceCollection services,
            Assembly[] assemblies,
            Type handlerInterfaceType,
            ServiceLifetime lifetime)
        {
            var types = assemblies
                .SelectMany(a =>
                {
                    try
                    {
                        return a.GetTypes();
                    }
                    catch (ReflectionTypeLoadException ex)
                    {
                        // Return only the types that were successfully loaded
                        return ex.Types.Where(t => t != null).Cast<Type>();
                    }
                })
                .Where(t => t.IsClass && !t.IsAbstract)
                .ToList();

            foreach (var type in types)
            {
                var interfaces = type.GetInterfaces()
                    .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == handlerInterfaceType);

                foreach (var iface in interfaces)
                {
                    services.Add(new ServiceDescriptor(iface, type, lifetime));
                }
            }
        }

        /// <summary>
        /// Resolves the assemblies to scan based on the provided options.
        /// </summary>
        private static Assembly[] ResolveAssemblies(FastMiddlewareOptions options)
        {
            // If specific assemblies are provided, use them
            if (options.Assemblies != null && options.Assemblies.Length > 0)
            {
                return options.Assemblies;
            }

            // Get all non-dynamic assemblies
            var allAssemblies = AppDomain.CurrentDomain
                .GetAssemblies()
                .Where(a => !a.IsDynamic && !string.IsNullOrEmpty(a.FullName));

            // If prefixes are specified, filter by them
            if (options.AssemblyPrefixes != null && options.AssemblyPrefixes.Length > 0)
            {
                var prefixes = options.AssemblyPrefixes;
                return allAssemblies
                    .Where(a => prefixes.Any(p => a.FullName!.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
                    .ToArray();
            }

            // Return all non-dynamic assemblies (with warning in XML docs)
            return allAssemblies.ToArray();
        }
    }
}
