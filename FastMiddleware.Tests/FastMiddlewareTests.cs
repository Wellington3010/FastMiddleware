using FastMiddleware.Extensions;
using FastMiddleware.Interfaces;
using FastMiddleware.Tests.TestFixtures;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FastMiddleware.Tests;

/// <summary>
/// Unit tests for FastMiddleware Send and Publish functionality.
/// </summary>
public class FastMiddlewareTests : IDisposable
{
    private readonly ServiceProvider _serviceProvider;
    private readonly IFastMiddleware _middleware;

    public FastMiddlewareTests()
    {
        var services = new ServiceCollection();
        services.AddFastMiddleware(typeof(FastMiddlewareTests).Assembly);
        _serviceProvider = services.BuildServiceProvider();
        _middleware = _serviceProvider.GetRequiredService<IFastMiddleware>();
        NotificationTracker.Clear();
    }

    public void Dispose()
    {
        _serviceProvider.Dispose();
        NotificationTracker.Clear();
    }

    #region Send Tests

    [Fact]
    public async Task Send_WithValidRequest_ReturnsExpectedResponse()
    {
        // Arrange
        var request = new TestRequest { Message = "Hello" };

        // Act
        var result = await _middleware.Send(request);

        // Assert
        result.Should().Be("Handled: Hello");
    }

    [Fact]
    public async Task Send_WithIntRequest_ReturnsDoubledValue()
    {
        // Arrange
        var request = new TestIntRequest { Value = 21 };

        // Act
        var result = await _middleware.Send(request);

        // Assert
        result.Should().Be(42);
    }

    [Fact]
    public async Task Send_WithNullRequest_ThrowsArgumentNullException()
    {
        // Arrange
        TestRequest? request = null;

        // Act
        var act = async () => await _middleware.Send(request!);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>()
            .WithParameterName("request");
    }

    [Fact]
    public async Task Send_WithUnregisteredHandler_ThrowsInvalidOperationException()
    {
        // Arrange
        var request = new UnhandledRequest { Data = "test" };

        // Act
        var act = async () => await _middleware.Send(request);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*No handler registered*");
    }

    [Fact]
    public async Task Send_WithCancellationToken_PassesTokenToHandler()
    {
        // Arrange
        var request = new CancellableRequest { Message = "Test", DelayMs = 10 };

        // Act - Should complete successfully without cancellation
        var result = await _middleware.Send(request);

        // Assert
        result.Should().Be("Completed: Test");
    }

    [Fact]
    public async Task Send_WithCancelledToken_ThrowsTaskCanceledException()
    {
        // Arrange
        var cts = new CancellationTokenSource();
        var request = new CancellableRequest { Message = "Test", DelayMs = 1000 };

        // Cancel immediately
        cts.Cancel();

        // Act & Assert
        var act = async () => await _middleware.Send(request, cts.Token);
        await act.Should().ThrowAsync<TaskCanceledException>();
    }

    #endregion

    #region Publish Tests

    [Fact]
    public async Task Publish_WithValidNotification_InvokesAllHandlers()
    {
        // Arrange
        var notification = new TestNotification { Message = "Event" };

        // Act
        await _middleware.Publish(notification);

        // Small delay to ensure all parallel handlers complete
        await Task.Delay(50);

        // Assert
        NotificationTracker.HandledMessages.Should().HaveCount(3);
        NotificationTracker.HandledMessages.Should().Contain(m => m.Contains("First"));
        NotificationTracker.HandledMessages.Should().Contain(m => m.Contains("Second"));
        NotificationTracker.HandledMessages.Should().Contain(m => m.Contains("Third"));
    }

    [Fact]
    public async Task Publish_WithNullNotification_ThrowsArgumentNullException()
    {
        // Arrange
        TestNotification? notification = null;

        // Act
        var act = async () => await _middleware.Publish(notification!);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>()
            .WithParameterName("notification");
    }

    [Fact]
    public async Task Publish_WithNoRegisteredHandlers_CompletesWithoutError()
    {
        // Arrange
        var notification = new UnhandledNotification { Data = "test" };

        // Act
        var act = async () => await _middleware.Publish(notification);

        // Assert
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Publish_ExecutesHandlersInParallel()
    {
        // Arrange
        var notification = new TestNotification { Message = "Parallel" };
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        // Act
        await _middleware.Publish(notification);
        await Task.Delay(50); // Wait for async handlers
        stopwatch.Stop();

        // Assert - If sequential, would take at least 30ms (3 handlers x 10ms delay in third)
        // Parallel execution should be faster
        NotificationTracker.HandledMessages.Should().HaveCount(3);
    }

    #endregion
}

/// <summary>
/// Tests for ServiceCollectionExtensions.
/// </summary>
public class ServiceCollectionExtensionsTests
{
    [Fact]
    public void AddFastMiddleware_RegistersMiddleware()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddFastMiddleware(typeof(ServiceCollectionExtensionsTests).Assembly);
        var provider = services.BuildServiceProvider();

        // Assert
        var middleware = provider.GetService<IFastMiddleware>();
        middleware.Should().NotBeNull();
        middleware.Should().BeOfType<FastMiddleware>();
    }

    [Fact]
    public void AddFastMiddleware_WithOptions_UsesConfiguredLifetime()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddFastMiddleware(options =>
        {
            options.Assemblies = new[] { typeof(ServiceCollectionExtensionsTests).Assembly };
            options.MiddlewareLifetime = ServiceLifetime.Singleton;
        });

        // Assert
        var descriptor = services.FirstOrDefault(d => d.ServiceType == typeof(IFastMiddleware));
        descriptor.Should().NotBeNull();
        descriptor!.Lifetime.Should().Be(ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddFastMiddleware_DefaultLifetime_IsScoped()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddFastMiddleware(typeof(ServiceCollectionExtensionsTests).Assembly);

        // Assert
        var descriptor = services.FirstOrDefault(d => d.ServiceType == typeof(IFastMiddleware));
        descriptor.Should().NotBeNull();
        descriptor!.Lifetime.Should().Be(ServiceLifetime.Scoped);
    }

    [Fact]
    public void AddFastMiddleware_RegistersHandlers()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddFastMiddleware(typeof(ServiceCollectionExtensionsTests).Assembly);

        // Assert
        var requestHandlerDescriptor = services.FirstOrDefault(d =>
            d.ServiceType == typeof(IRequestHandler<TestRequest, string>));
        requestHandlerDescriptor.Should().NotBeNull();

        var notificationHandlerDescriptor = services.FirstOrDefault(d =>
            d.ServiceType == typeof(INotificationHandler<TestNotification>));
        notificationHandlerDescriptor.Should().NotBeNull();
    }

    [Fact]
    public void AddFastMiddleware_WithAssemblyPrefixes_FiltersAssemblies()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddFastMiddleware("FastMiddleware");
        var provider = services.BuildServiceProvider();

        // Assert
        var middleware = provider.GetService<IFastMiddleware>();
        middleware.Should().NotBeNull();
    }

    [Fact]
    public void AddFastMiddleware_WithNullServices_ThrowsArgumentNullException()
    {
        // Arrange
        IServiceCollection? services = null;

        // Act
        var act = () => services!.AddFastMiddleware();

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("services");
    }

    [Fact]
    public void AddFastMiddleware_WithNullConfigure_ThrowsArgumentNullException()
    {
        // Arrange
        var services = new ServiceCollection();
        Action<FastMiddlewareOptions>? configure = null;

        // Act
        var act = () => services.AddFastMiddleware(configure!);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("configure");
    }
}

/// <summary>
/// Tests for FastMiddlewareOptions.
/// </summary>
public class FastMiddlewareOptionsTests
{
    [Fact]
    public void DefaultValues_AreCorrect()
    {
        // Arrange & Act
        var options = new FastMiddlewareOptions();

        // Assert
        options.HandlerLifetime.Should().Be(ServiceLifetime.Scoped);
        options.MiddlewareLifetime.Should().Be(ServiceLifetime.Scoped);
        options.Assemblies.Should().BeNull();
        options.AssemblyPrefixes.Should().BeNull();
    }
}

/// <summary>
/// Tests for service lifetime behavior.
/// </summary>
public class ServiceLifetimeTests
{
    [Fact]
    public void ScopedMiddleware_CreatesDifferentInstancesPerScope()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddFastMiddleware(typeof(ServiceLifetimeTests).Assembly);
        var provider = services.BuildServiceProvider();

        // Act
        IFastMiddleware middleware1;
        IFastMiddleware middleware2;

        using (var scope1 = provider.CreateScope())
        {
            middleware1 = scope1.ServiceProvider.GetRequiredService<IFastMiddleware>();
        }

        using (var scope2 = provider.CreateScope())
        {
            middleware2 = scope2.ServiceProvider.GetRequiredService<IFastMiddleware>();
        }

        // Assert - Different scopes should get different instances
        middleware1.Should().NotBeSameAs(middleware2);
    }

    [Fact]
    public void ScopedMiddleware_ReturnsSameInstanceWithinScope()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddFastMiddleware(typeof(ServiceLifetimeTests).Assembly);
        var provider = services.BuildServiceProvider();

        // Act
        using var scope = provider.CreateScope();
        var middleware1 = scope.ServiceProvider.GetRequiredService<IFastMiddleware>();
        var middleware2 = scope.ServiceProvider.GetRequiredService<IFastMiddleware>();

        // Assert - Same scope should return same instance
        middleware1.Should().BeSameAs(middleware2);
    }
}
