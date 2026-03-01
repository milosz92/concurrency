using System.Runtime.CompilerServices;
using System.Threading.Channels;
using ChannelApiExample.Models;

namespace ChannelApiExample.Services;

public interface IFileCreationChannel
{
    ValueTask EnqueueAsync(FileCreationTask task, CancellationToken cancellationToken = default);
    IAsyncEnumerable<FileCreationTask> ReadAllAsync(CancellationToken cancellationToken = default);
}

public class FileCreationChannel : IFileCreationChannel
{
    private readonly Channel<FileCreationTask> _channel;

    public FileCreationChannel()
    {
        // Create an unbounded channel
        // You can also use Channel.CreateBounded for a bounded channel with a capacity limit
        var options = new UnboundedChannelOptions
        {
            SingleReader = true, // Only one background service will read from this channel
            SingleWriter = false // Multiple API requests can write to this channel
        };
        
        _channel = Channel.CreateUnbounded<FileCreationTask>(options);
    }

    public async ValueTask EnqueueAsync(FileCreationTask task, CancellationToken cancellationToken = default)
    {
        await _channel.Writer.WriteAsync(task, cancellationToken);
    }

    public async IAsyncEnumerable<FileCreationTask> ReadAllAsync([EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var task in _channel.Reader.ReadAllAsync(cancellationToken))
        {
            yield return task;
        }
    }
}
