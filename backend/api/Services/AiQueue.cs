using System.Threading.Channels;
using api.Dtos;

namespace api.Services;

public class AiQueue
{
    private readonly Channel<AiJob> _channel = Channel.CreateUnbounded<AiJob>();

    public void Add(AiJob job) => _channel.Writer.TryWrite(job);

    public IAsyncEnumerable<AiJob> ReadAllAsync(CancellationToken ct) => _channel.Reader.ReadAllAsync(ct);
}
