# FastMiddleware

A fast, lightweight CQRS (Command Query Responsibility Segregation) mediator library for .NET. FastMiddleware abstracts interactions and communication between objects using the mediator pattern with support for request/response and publish/subscribe messaging.

[![.NET](https://img.shields.io/badge/.NET-Standard%202.1%20%7C%206.0%20%7C%208.0-blue)](https://dotnet.microsoft.com/)
[![License](https://img.shields.io/badge/License-GPL%20v3-green)](LICENSE)

## Features

- **Request/Response Pattern** - Send requests and receive responses through a single handler
- **Publish/Subscribe Pattern** - Publish notifications to multiple handlers
- **High Performance** - Reflection caching for optimized runtime performance
- **Parallel Notification Handling** - Notifications are processed in parallel for better throughput
- **Flexible DI Registration** - Multiple ways to register handlers with configurable lifetimes
- **Multi-Target Support** - Supports .NET Standard 2.1, .NET 6.0, and .NET 8.0

## Installation

### Package Manager
```bash
Install-Package FastMiddleware
```

### .NET CLI
```bash
dotnet add package FastMiddleware
```

## Quick Start

### 1. Define a Request and Handler

```csharp
using FastMiddleware.Interfaces;

// Define a request
public class GetUserByIdRequest : IRequest<User>
{
    public int UserId { get; set; }
}

// Define a handler
public class GetUserByIdHandler : IRequestHandler<GetUserByIdRequest, User>
{
    private readonly IUserRepository _repository;

    public GetUserByIdHandler(IUserRepository repository)
    {
        _repository = repository;
    }

    public async Task<User> Handle(GetUserByIdRequest request, CancellationToken cancellationToken)
    {
        return await _repository.GetByIdAsync(request.UserId, cancellationToken);
    }
}
```

### 2. Define a Notification and Handlers

```csharp
using FastMiddleware.Interfaces;

// Define a notification
public class UserCreatedNotification : INotification
{
    public int UserId { get; set; }
    public string Email { get; set; }
}

// Define multiple handlers
public class SendWelcomeEmailHandler : INotificationHandler<UserCreatedNotification>
{
    public async Task Handle(UserCreatedNotification notification, CancellationToken cancellationToken)
    {
        // Send welcome email
    }
}

public class CreateUserAuditLogHandler : INotificationHandler<UserCreatedNotification>
{
    public async Task Handle(UserCreatedNotification notification, CancellationToken cancellationToken)
    {
        // Create audit log entry
    }
}
```

### 3. Register Services

```csharp
using FastMiddleware.Extensions;

// In your Startup.cs or Program.cs
services.AddFastMiddleware(typeof(Program).Assembly);
```

### 4. Use the Mediator

```csharp
public class UserController : ControllerBase
{
    private readonly IFastMiddleware _mediator;

    public UserController(IFastMiddleware mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<User>> GetUser(int id)
    {
        var request = new GetUserByIdRequest { UserId = id };
        var user = await _mediator.Send(request);
        return Ok(user);
    }

    [HttpPost]
    public async Task<ActionResult> CreateUser(CreateUserRequest request)
    {
        var user = await _mediator.Send(request);

        // Publish notification to all handlers
        await _mediator.Publish(new UserCreatedNotification
        {
            UserId = user.Id,
            Email = user.Email
        });

        return CreatedAtAction(nameof(GetUser), new { id = user.Id }, user);
    }
}
```

## Configuration Options

### Register with Specific Assemblies

```csharp
// Register handlers from specific assemblies
services.AddFastMiddleware(
    typeof(Program).Assembly,
    typeof(SomeOtherClass).Assembly
);
```

### Register with Assembly Prefixes

```csharp
// Register handlers from assemblies matching prefixes
services.AddFastMiddleware("MyApp", "MyApp.Handlers");
```

### Advanced Configuration

```csharp
services.AddFastMiddleware(options =>
{
    // Specify assemblies to scan
    options.Assemblies = new[] { typeof(Program).Assembly };

    // Configure handler lifetime (default: Scoped)
    options.HandlerLifetime = ServiceLifetime.Scoped;

    // Configure middleware lifetime (default: Scoped)
    options.MiddlewareLifetime = ServiceLifetime.Scoped;
});
```

## API Reference

### IFastMiddleware

The main interface for sending requests and publishing notifications.

```csharp
public interface IFastMiddleware
{
    // Send a request to a single handler and return the response
    Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default);

    // Publish a notification to multiple handlers
    Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default)
        where TNotification : INotification;
}
```

### IRequest<TResponse>

Marker interface for requests that return a response.

```csharp
public interface IRequest<TResponse> { }
```

### IRequestHandler<TRequest, TResponse>

Interface for handling requests.

```csharp
public interface IRequestHandler<TRequest, TResponse> where TRequest : IRequest<TResponse>
{
    Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
}
```

### INotification

Marker interface for notifications.

```csharp
public interface INotification { }
```

### INotificationHandler<TNotification>

Interface for handling notifications.

```csharp
public interface INotificationHandler<TNotification> where TNotification : INotification
{
    Task Handle(TNotification notification, CancellationToken cancellationToken);
}
```

## Performance

FastMiddleware is optimized for high performance:

- **Reflection Caching** - Generic types and method info are cached to avoid repeated reflection lookups
- **Parallel Notifications** - Multiple notification handlers execute concurrently using `Task.WhenAll`
- **Minimal Allocations** - Designed to minimize memory allocations in hot paths

## Requirements

- .NET Standard 2.1, .NET 6.0, or .NET 8.0
- Microsoft.Extensions.DependencyInjection 8.0.1+

## License

This project is licensed under the GNU General Public License v3 - see the [LICENSE](LICENSE) file for details.

## Contributing

Contributions are welcome! Please feel free to submit a Pull Request.

## Acknowledgments

Inspired by [MediatR](https://github.com/jbogard/MediatR) and similar mediator pattern implementations.
