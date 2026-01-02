using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using FastMiddleware.Helpers;
using FastMiddleware.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace FastMiddleware
{
    /// <summary>
    /// Default implementation of <see cref="IFastMiddleware"/> that provides CQRS mediator functionality.
    /// </summary>
    public class FastMiddleware : IFastMiddleware
    {
        private readonly IServiceProvider _serviceProvider;

        // Cache for constructed generic handler types to avoid repeated MakeGenericType calls
        private static readonly ConcurrentDictionary<Type, Type> _requestHandlerTypeCache = new();
        private static readonly ConcurrentDictionary<Type, Type> _notificationHandlerTypeCache = new();

        // Cache for MethodInfo to avoid repeated GetMethod calls
        private static readonly ConcurrentDictionary<Type, MethodInfo> _handleMethodCache = new();

        /// <summary>
        /// Initializes a new instance of the <see cref="FastMiddleware"/> class.
        /// </summary>
        /// <param name="serviceProvider">The service provider for resolving handlers.</param>
        /// <exception cref="ArgumentNullException">Thrown when serviceProvider is null.</exception>
        public FastMiddleware(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        }

        /// <inheritdoc />
        public async Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default)
            where TNotification : INotification
        {
            ThrowHelper.ThrowIfNull(notification, nameof(notification));

            var notificationType = notification.GetType();
            var handlerType = GetNotificationHandlerType(notificationType);
            var handlers = _serviceProvider.GetServices(handlerType);

            if (handlers == null || !handlers.Any())
            {
                // No handlers registered is acceptable for notifications (fire-and-forget)
                return;
            }

            var handleMethod = GetHandleMethod(handlerType);

            // Execute all handlers in parallel for better performance
            var tasks = handlers
                .Where(handler => handler != null)
                .Select(handler => InvokeHandleMethodAsync(handleMethod, handler!, notification, cancellationToken));

            await Task.WhenAll(tasks).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
        {
            ThrowHelper.ThrowIfNull(request, nameof(request));

            var requestType = request.GetType();
            var handlerType = GetRequestHandlerType(requestType, typeof(TResponse));
            var handler = _serviceProvider.GetService(handlerType);

            if (handler == null)
            {
                throw new InvalidOperationException(
                    $"No handler registered for request type '{requestType.FullName}'. " +
                    $"Ensure a handler implementing IRequestHandler<{requestType.Name}, {typeof(TResponse).Name}> is registered.");
            }

            var handleMethod = GetHandleMethod(handlerType);
            var result = handleMethod.Invoke(handler, new object[] { request, cancellationToken });

            if (result is Task<TResponse> typedTask)
            {
                return await typedTask.ConfigureAwait(false);
            }

            throw new InvalidOperationException(
                $"Handler for request type '{requestType.FullName}' returned an invalid result. " +
                $"Expected Task<{typeof(TResponse).Name}> but got {result?.GetType().FullName ?? "null"}.");
        }

        /// <summary>
        /// Gets or creates the cached notification handler type for the given notification type.
        /// </summary>
        private static Type GetNotificationHandlerType(Type notificationType)
        {
            return _notificationHandlerTypeCache.GetOrAdd(notificationType, type =>
                typeof(INotificationHandler<>).MakeGenericType(type));
        }

        /// <summary>
        /// Gets or creates the cached request handler type for the given request and response types.
        /// </summary>
        private static Type GetRequestHandlerType(Type requestType, Type responseType)
        {
            // Use a composite key for request handlers since they have two type parameters
            return _requestHandlerTypeCache.GetOrAdd(requestType, type =>
                typeof(IRequestHandler<,>).MakeGenericType(type, responseType));
        }

        /// <summary>
        /// Gets or creates the cached Handle method for the given handler type.
        /// </summary>
        private static MethodInfo GetHandleMethod(Type handlerType)
        {
            return _handleMethodCache.GetOrAdd(handlerType, type =>
            {
                var method = type.GetMethod("Handle");
                if (method == null)
                {
                    throw new InvalidOperationException(
                        $"Handler type '{type.FullName}' does not have a 'Handle' method. " +
                        "Ensure the handler correctly implements the handler interface.");
                }
                return method;
            });
        }

        /// <summary>
        /// Invokes the Handle method asynchronously with proper error handling.
        /// </summary>
        private static async Task InvokeHandleMethodAsync(
            MethodInfo handleMethod,
            object handler,
            object notification,
            CancellationToken cancellationToken)
        {
            var result = handleMethod.Invoke(handler, new[] { notification, cancellationToken });

            if (result is Task task)
            {
                await task.ConfigureAwait(false);
            }
            else
            {
                throw new InvalidOperationException(
                    $"Handler '{handler.GetType().FullName}' Handle method did not return a Task.");
            }
        }
    }
}
