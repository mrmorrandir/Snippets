using System.Threading.Channels;

namespace GearNexus.DeviationReleases.Infrastructure.Services;

/// <summary>
/// Singleton that fans out a push notification to every active SSE client
/// whenever deviation data changes. Each connected client owns an unbounded
/// channel; the notifier writes to all of them.
/// </summary>
public sealed class DeviationChangeNotifier
{
    private readonly List<Channel<string>> _clients = [];
    private readonly object _lock = new();

    /// <summary>
    /// Registers a new SSE client and returns its dedicated receive channel.
    /// Call <see cref="Unsubscribe"/> in a finally-block to avoid memory leaks.
    /// </summary>
    public Channel<string> Subscribe()
    {
        var channel = Channel.CreateUnbounded<string>();
        lock (_lock)
            _clients.Add(channel);
        return channel;
    }

    /// <summary>Removes the client channel and completes its writer.</summary>
    public void Unsubscribe(Channel<string> channel)
    {
        lock (_lock)
            _clients.Remove(channel);
        channel.Writer.TryComplete();
    }

    /// <summary>
    /// Pushes <paramref name="message"/> to every currently subscribed client.
    /// Takes a snapshot of the client list to release the lock as quickly as possible.
    /// </summary>
    public async Task NotifyAllAsync(string message = "update")
    {
        List<Channel<string>> snapshot;
        lock (_lock)
            snapshot = [.._clients];

        foreach (var client in snapshot)
            await client.Writer.WriteAsync(message);
    }
}


