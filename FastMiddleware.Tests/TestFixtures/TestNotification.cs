using FastMiddleware.Interfaces;

namespace FastMiddleware.Tests.TestFixtures;

/// <summary>
/// Test notification for publishing.
/// </summary>
public class TestNotification : INotification
{
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Test notification with no registered handlers.
/// </summary>
public class UnhandledNotification : INotification
{
    public string Data { get; set; } = string.Empty;
}
