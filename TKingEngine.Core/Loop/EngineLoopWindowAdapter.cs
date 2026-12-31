using EngineWindowDevice = TKingEngine.Internal.Window.Device.IWindowDevice;
using Vec2I = TKingEngine.Mathematics.Albredo.Vector2.Vec2I<int>;

namespace TKingEngine.Core.Loop;

/// <summary>Adapts an internal window device to the engine-loop window contract.</summary>
internal sealed class EngineLoopWindowAdapter : IEngineLoopWindow, TKingEngine.Core.Runtime.Contracts.IEngineLoopWindowContract
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly EngineWindowDevice _device;
    private          Action?            _processPlatformCommands;
    private          Action?            _pollPlatformInput;
    private          Func<bool>?        _requestClose;

    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public Vec2I ClientExtent => _device.ClientExtent;
    public bool IsMinimized => _device.IsMinimized;

    // ════════════════════════════════════════════════════════════════════════════════
    // EVENTS
    // ════════════════════════════════════════════════════════════════════════════════
    public event Action? Loaded
    {
        add => _device.Loaded += value;
        remove => _device.Loaded -= value;
    }

    public event Action<double>? Updated
    {
        add => _device.Updated += value;
        remove => _device.Updated -= value;
    }

    public event Action<double>? Rendered
    {
        add => _device.Rendered += value;
        remove => _device.Rendered -= value;
    }

    public event Action? CloseRequested
    {
        add => _device.CloseRequested += value;
        remove => _device.CloseRequested -= value;
    }

    public event Action<Vec2I>? Resized
    {
        add => _device.Resized += value;
        remove => _device.Resized -= value;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    public EngineLoopWindowAdapter(EngineWindowDevice device)
        => _device = device ?? throw new ArgumentNullException(nameof(device));

    // ════════════════════════════════════════════════════════════════════════════════
    // PLATFORM COMMAND BRIDGE
    // ════════════════════════════════════════════════════════════════════════════════
    public void Close() => _requestClose?.Invoke();

    public void SetPlatformCommandPump(Action processPlatformCommands)
        => _processPlatformCommands = processPlatformCommands
            ?? throw new ArgumentNullException(nameof(processPlatformCommands));

    public void SetCloseRequest(Func<bool> requestClose)
        => _requestClose = requestClose ?? throw new ArgumentNullException(nameof(requestClose));

    public void SetPlatformInputPoller(Action pollPlatformInput)
        => _pollPlatformInput = pollPlatformInput
            ?? throw new ArgumentNullException(nameof(pollPlatformInput));

    public void ProcessPlatformCommands() => _processPlatformCommands?.Invoke();
    public void PollPlatformInput() => _pollPlatformInput?.Invoke();

    // ════════════════════════════════════════════════════════════════════════════════
    // DEVICE FORWARDING
    // ════════════════════════════════════════════════════════════════════════════════
    public bool TryCenter() => _device.TryCenter();

    public void Run() => _device.Run();
}
