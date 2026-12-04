using System.Threading.Channels;

namespace Backend.HttpLogging;

internal sealed class RequestLogQueue
{
    private readonly Channel<RequestLogEntry> channel = Channel.CreateBounded<RequestLogEntry>(
        new BoundedChannelOptions(1024) { SingleReader = true, FullMode = BoundedChannelFullMode.Wait });

    public bool TryEnqueue(RequestLogEntry entry) => channel.Writer.TryWrite(entry);

    internal IAsyncEnumerable<RequestLogEntry> ReadAllAsync(CancellationToken cancellationToken) =>
        channel.Reader.ReadAllAsync(cancellationToken);

    internal void Complete() => channel.Writer.TryComplete();
}
