using FastMiddleware.Interfaces;

namespace FastMiddleware.Tests.TestFixtures;

/// <summary>
/// Tracks notification handling for testing purposes.
/// </summary>
public static class NotificationTracker
{
    private static readonly List<string> _handledMessages = new();
    private static readonly object _lock = new();

    public static IReadOnlyList<string> HandledMessages
    {
        get
        {
            lock (_lock)
            {
                return _handledMessages.ToList();
            }
        }
    }

    public static void AddMessage(string message)
    {
        lock (_lock)
        {
            _handledMessages.Add(message);
        }
    }

    public static void Clear()
    {
        lock (_lock)
        {
            _handledMessages.Clear();
        }
    }
}

/// <summary>
/// First notification handler.
/// </summary>
public class FirstNotificationHandler : INotificationHandler<TestNotification>
{
    public Task Handle(TestNotification notification, CancellationToken cancellationToken)
    {
        NotificationTracker.AddMessage($"First: {notification.Message}");
        return Task.CompletedTask;
    }
}

/// <summary>
/// Second notification handler.
/// </summary>
public class SecondNotificationHandler : INotificationHandler<TestNotification>
{
    public Task Handle(TestNotification notification, CancellationToken cancellationToken)
    {
        NotificationTracker.AddMessage($"Second: {notification.Message}");
        return Task.CompletedTask;
    }
}

/// <summary>
/// Third notification handler for parallel execution testing.
/// </summary>
public class ThirdNotificationHandler : INotificationHandler<TestNotification>
{
    public async Task Handle(TestNotification notification, CancellationToken cancellationToken)
    {
        await Task.Delay(10, cancellationToken);
        NotificationTracker.AddMessage($"Third: {notification.Message}");
    }
}
