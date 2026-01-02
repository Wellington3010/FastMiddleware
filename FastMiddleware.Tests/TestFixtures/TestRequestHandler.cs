using FastMiddleware.Interfaces;

namespace FastMiddleware.Tests.TestFixtures;

/// <summary>
/// Handler for TestRequest that returns a modified message.
/// </summary>
public class TestRequestHandler : IRequestHandler<TestRequest, string>
{
    public Task<string> Handle(TestRequest request, CancellationToken cancellationToken)
    {
        return Task.FromResult($"Handled: {request.Message}");
    }
}

/// <summary>
/// Handler for TestIntRequest that doubles the value.
/// </summary>
public class TestIntRequestHandler : IRequestHandler<TestIntRequest, int>
{
    public Task<int> Handle(TestIntRequest request, CancellationToken cancellationToken)
    {
        return Task.FromResult(request.Value * 2);
    }
}

/// <summary>
/// Handler that supports cancellation with a specific request type.
/// </summary>
public class CancellableRequestHandler : IRequestHandler<CancellableRequest, string>
{
    public async Task<string> Handle(CancellableRequest request, CancellationToken cancellationToken)
    {
        await Task.Delay(request.DelayMs, cancellationToken);
        return $"Completed: {request.Message}";
    }
}
