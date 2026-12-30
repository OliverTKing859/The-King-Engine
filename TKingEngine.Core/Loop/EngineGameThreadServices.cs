using TKingEngine.API.Core.Game;

using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Input.Sink;

namespace TKingEngine.Core.Loop;

/// <summary>Late-bound engine-service bridge from modules to the Core-owned game loop.</summary>
internal sealed class EngineGameThreadServices : IEngineGameThreadServices
{
    private Func<Action, bool>?               _postAction;
    private Func<WindowSettingsChange, bool>? _postWindowConfiguration;
    private Func<PlatformInputEvent, bool>?   _postInputEvent;
    private Action?                           _wake;

    public void Bind(Func<Action, bool>  postAction,
        Func<WindowSettingsChange, bool> postWindowConfiguration,
        Func<PlatformInputEvent, bool>   postInputEvent,
        Action                           wake
    )
    {
        _postAction = postAction ?? throw new ArgumentNullException(nameof(postAction));
        _postWindowConfiguration = postWindowConfiguration
            ?? throw new ArgumentNullException(nameof(postWindowConfiguration));
        _postInputEvent = postInputEvent ?? throw new ArgumentNullException(nameof(postInputEvent));
        _wake = wake ?? throw new ArgumentNullException(nameof(wake));
    }

    public bool PostAction(Action action)
        => (_postAction ?? throw new InvalidOperationException(
            "The game-thread runtime is not bound."
            ))(action);

    public bool PostWindowConfiguration(WindowSettingsChange change)
        => (_postWindowConfiguration ?? throw new InvalidOperationException(
            "The game-thread runtime is not bound."
            ))(change);

    public bool PostInputEvent(PlatformInputEvent inputEvent)
        => (_postInputEvent ?? throw new InvalidOperationException(
            "The game-thread runtime is not bound."
            ))(inputEvent);

    public void Wake()
        => (_wake ?? throw new InvalidOperationException(
            "The game-thread runtime is not bound."
            ))();
}
