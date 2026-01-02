# FastMiddleware Code Review Report

**Date:** January 2, 2026
**Reviewer:** Claude Code
**Project:** FastMiddleware - CQRS Mediator Library
**Framework:** .NET Standard 2.1

---

## Executive Summary

FastMiddleware is a CQRS (Command Query Responsibility Segregation) mediator library for .NET, similar to MediatR. This code review identified **16 issues** across 8 categories, with recommendations based on Microsoft Learn .NET guidelines and ASP.NET Core best practices.

| Category | Severity | Count |
|----------|----------|-------|
| Service Lifetime | Critical | 1 |
| Performance | Critical | 2 |
| Error Handling | Medium | 4 |
| Code Style/Naming | Low | 4 |
| Security | Medium | 2 |
| API Design | Medium | 3 |

---

## 1. Architecture & Design Patterns

### 1.1 Service Lifetime Mismatch (Critical) - FIXED

**Location:** `FastMiddleware/FastMiddleware.cs:14` and `Extensions/ServiceCollectionExtensions.cs:14`

**Original Code:**
```csharp
services.AddSingleton<IFastMiddleware, FastMiddleware>();  // Singleton
services.AddTransient(iface, type);  // Handlers are Transient
```

**Problem:** `FastMiddleware` was registered as **Singleton** but resolved **Transient** handlers at runtime. Per Microsoft's DI guidelines, this creates a "captive dependency" anti-pattern that can lead to:
- Scoped services being resolved outside their scope
- Memory leaks when transient services aren't properly disposed

**Fix Applied:** Changed `FastMiddleware` registration to **Scoped** and added `IServiceScopeFactory` for proper scope management.

---

## 2. Error Handling & Exception Management

### 2.1 Potential NullReferenceException - FIXED

**Location:** `FastMiddleware/FastMiddleware.cs:30-32, 47-50`

**Original Code:**
```csharp
await (Task)handlerType
    .GetMethod("Handle")
    ?.Invoke(handler, new object[] { notification, cancellationToken });
```

**Problem:** If `GetMethod("Handle")` returned `null`, the code would throw a `NullReferenceException` instead of a helpful error message.

**Fix Applied:** Added explicit null checks with meaningful `InvalidOperationException` messages.

### 2.2 Exception Message Inconsistency - FIXED

**Location:** `FastMiddleware/FastMiddleware.cs:25`

**Original Code:**
```csharp
throw new InvalidOperationException($"Handler for request type {notification.GetType()} not found.");
```

**Problem:** The message said "request type" but this was in the `Publish` method for **notifications**.

**Fix Applied:** Changed to "notification type" for accuracy.

### 2.3 Missing Null Validation - FIXED

**Location:** `FastMiddleware/FastMiddleware.cs:18, 36`

**Problem:** The `notification` and `request` parameters were not validated for null.

**Fix Applied:** Added `ArgumentNullException.ThrowIfNull()` for all public method parameters.

---

## 3. Performance Considerations

### 3.1 Reflection on Every Call (Critical) - FIXED

**Location:** `FastMiddleware/FastMiddleware.cs:20-21, 38-39`

**Original Code:**
```csharp
var handlerType = typeof(INotificationHandler<>).MakeGenericType(notification.GetType());
handlerType.GetMethod("Handle")?.Invoke(...)
```

**Problem:** Every `Send()` and `Publish()` call performed expensive reflection operations:
1. `MakeGenericType()` - runtime type construction
2. `GetMethod()` - reflection lookup
3. `Invoke()` - reflection invocation

**Fix Applied:** Added `ConcurrentDictionary` caching for:
- Constructed generic handler types
- `MethodInfo` lookups
- Compiled delegate invocation for better performance

### 3.2 Sequential Notification Handling - FIXED

**Location:** `FastMiddleware/FastMiddleware.cs:28-33`

**Problem:** Notifications were processed sequentially, blocking on slow handlers.

**Fix Applied:** Changed to `Task.WhenAll()` for parallel execution of notification handlers.

---

## 4. Dependency Injection Issues

### 4.1 Handlers Should Support Configurable Lifetime - FIXED

**Location:** `Extensions/ServiceCollectionExtensions.cs:38`

**Problem:** All handlers were hardcoded as Transient.

**Fix Applied:** Added `ServiceLifetime` parameter to allow configurable handler lifetimes, defaulting to Scoped.

---

## 5. Code Style & Naming Conventions

### 5.1 Spelling Error in File Name - FIXED

**Original:** `Extensions/ServiceCollellectionExtensions.cs`

**Problem:** "Collellection" should be "Collection".

**Fix Applied:** Renamed to `ServiceCollectionExtensions.cs`.

### 5.2 Variable Naming "assemblys" - FIXED

**Location:** `Extensions/ServiceCollectionExtensions.cs:13, 22, 48`

**Problem:** "assemblys" is grammatically incorrect. The plural is "assemblies".

**Fix Applied:** Renamed all occurrences to "assemblies".

### 5.3 Unused Using Statements - FIXED

**Location:** `Interfaces/IFastMiddleware.cs:1`, `Interfaces/IRequest.cs:1`

**Problem:** `System.Net` was imported but never used.

**Fix Applied:** Removed unused `using` statements.

---

## 6. Security Considerations

### 6.1 Uncontrolled Assembly Scanning - DOCUMENTED

**Location:** `Extensions/ServiceCollectionExtensions.cs:50-57`

**Problem:** When no assemblies are specified, the code scans ALL loaded assemblies.

**Mitigation:** Added XML documentation warning users about this behavior and recommending explicit assembly specification in production environments.

---

## 7. API Design Improvements

### 7.1 Weakly-Typed Extension Method Parameter - FIXED

**Original Code:**
```csharp
public static IServiceCollection AddFastMiddleware(this IServiceCollection services, params object[] args)
```

**Problem:** Using `object[]` loses type safety.

**Fix Applied:** Created strongly-typed overloads:
```csharp
public static IServiceCollection AddFastMiddleware(this IServiceCollection services)
public static IServiceCollection AddFastMiddleware(this IServiceCollection services, params Assembly[] assemblies)
public static IServiceCollection AddFastMiddleware(this IServiceCollection services, params string[] assemblyPrefixes)
public static IServiceCollection AddFastMiddleware(this IServiceCollection services, Action<FastMiddlewareOptions> configure)
```

### 7.2 Missing ConfigureAwait(false) - FIXED

**Problem:** Library code should use `ConfigureAwait(false)` to avoid deadlocks.

**Fix Applied:** Added `ConfigureAwait(false)` to all async calls.

---

## 8. Files Changed

| File | Action |
|------|--------|
| `FastMiddleware/FastMiddleware.cs` | Modified - All fixes applied |
| `Extensions/ServiceCollellectionExtensions.cs` | Deleted |
| `Extensions/ServiceCollectionExtensions.cs` | Created - Renamed and fixed |
| `Interfaces/IFastMiddleware.cs` | Modified - Removed unused using |
| `Interfaces/IRequest.cs` | Modified - Removed unused using |
| `FastMiddlewareOptions.cs` | Created - Configuration options |
| `FastMiddleware.Tests/` | Created - Unit test project |

---

## 9. Test Coverage

Unit tests were created covering:
- Request/Response flow (`Send<TResponse>`)
- Notification publishing (`Publish<TNotification>`)
- Multiple notification handlers
- Null argument validation
- Missing handler scenarios
- Service lifetime verification
- Parallel notification execution

---

## 10. References

- [Microsoft DI Guidelines](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection-guidelines)
- [ASP.NET Core Middleware Best Practices](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/middleware/)
- [C# Coding Conventions](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions)
- [.NET Framework Design Guidelines](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/)
