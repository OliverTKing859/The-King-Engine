using System.Threading.Channels;

using TKingEngine.Internal.Core.Threading;

namespace TKingEngine.Core.Threading;

/// <summary>
///     A bounded, directed message boundary between one declared producer role
///     and one declared consumer role. Successful writes transfer item ownership;
///     a failed write leaves ownership with the producer. The transfer is a caller
///     contract; reference aliases cannot be invalidated by the queue.
/// </summary>
/// <typeparam name="T">Message payload type.</typeparam>
internal sealed class BoundedMessageQueue<T>
{
    private readonly IEngineThreadingContext _threading;
    private readonly ThreadRole              _producerRole;
    private readonly ThreadRole              _consumerRole;
    private readonly Channel<T>              _channel;

    /// <summary>Creates a bounded message boundary with explicit endpoint roles.</summary>
    public BoundedMessageQueue(
        IEngineThreadingContext threading,
        ThreadRole              producerRole,
        ThreadRole              consumerRole,
        int                     capacity
        )
    {
        ArgumentNullException.ThrowIfNull(threading);

        if (producerRole is ThreadRole.Unknown || !Enum.IsDefined(producerRole))
            throw new ArgumentOutOfRangeException(nameof(producerRole));

        if (consumerRole is ThreadRole.Unknown || !Enum.IsDefined(consumerRole))
            throw new ArgumentOutOfRangeException(nameof(consumerRole));

        if (producerRole == consumerRole)
            throw new ArgumentException(
                "A directed message boundary must have distinct producer and consumer roles.",
                nameof(consumerRole)
                );

        if (capacity <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(capacity),
                "Queue capacity must be positive."
                );

        this._threading    = threading;
        this._producerRole = producerRole;
        this._consumerRole = consumerRole;

        _channel = Channel.CreateBounded<T>(new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = consumerRole != ThreadRole.Worker,
            SingleWriter = producerRole != ThreadRole.Worker,
            AllowSynchronousContinuations = false
        }
        );
    }

    /// <summary>
    ///     Attempts to hand a message to the consumer without blocking.
    ///     Returns false if full or completed; the producer retains ownership then.
    /// </summary>
    public bool TryWrite(T item)
    {
        _threading.RequireRole(_producerRole);

        if (_threading.CancellationToken.IsCancellationRequested)
            return false;

        return _channel.Writer.TryWrite(item);
    }

    /// <summary>Attempts to receive one message and transfer its ownership to the consumer.</summary>
    public bool TryRead(out T? item)
    {
        _threading.RequireRole(_consumerRole);

        return _channel.Reader.TryRead(out item);
    }

    /// <summary>
    ///     Stops accepting new messages. Already accepted messages remain available
    ///     for draining by the declared consumer.
    /// </summary>
    public void Complete() => _channel.Writer.TryComplete();
}
