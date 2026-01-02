using FastMiddleware.Interfaces;

namespace FastMiddleware.Tests.TestFixtures;

/// <summary>
/// Test request that returns a string response.
/// </summary>
public class TestRequest : IRequest<string>
{
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Test request that returns an integer response.
/// </summary>
public class TestIntRequest : IRequest<int>
{
    public int Value { get; set; }
}

/// <summary>
/// Test request with no registered handler.
/// </summary>
public class UnhandledRequest : IRequest<string>
{
    public string Data { get; set; } = string.Empty;
}

/// <summary>
/// Test request that supports cancellation testing.
/// </summary>
public class CancellableRequest : IRequest<string>
{
    public string Message { get; set; } = string.Empty;
    public int DelayMs { get; set; } = 100;
}
