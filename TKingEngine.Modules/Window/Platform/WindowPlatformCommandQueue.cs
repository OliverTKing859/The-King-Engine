using System.Threading.Channels;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Cursor.Modes;
using TKingEngine.API.Module.Window;

using TKingEngine.Mathematics.Albredo.Vector2;

using TKingEngine.Internal.Core.Threading;

namespace TKingEngine.Modules.Window.Platform;

/// <summary>Bounded, window-owned command boundary for platform-affine requests.</summary>
internal sealed class WindowPlatformCommandQueue
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private static readonly LogCategory LogCategory = LogCategory.Window;

    private readonly ILogger                        _logger;
    private readonly IEngineThreadingContext        _threading;
    private readonly Channel<WindowPlatformCommand> _commands;
    private          int                            _accepting = 1;

    private Action<WindowMode>?    _applyWindowMode;
    private Action<string>?        _applyWindowTitle;
    private Action<CursorMode>?    _applyCursorMode;
    private Action<Vec2F<double>>? _applyCursorPosition;
    private Action<WindowId>?      _closeWindow;

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    public WindowPlatformCommandQueue(
        ILogger                 logger,
        IEngineThreadingContext threading,
        int                     capacity = 128
        )
    {
        this._logger    = logger    ?? throw new ArgumentNullException(nameof(logger));
        this._threading = threading ?? throw new ArgumentNullException(nameof(threading));

        if (capacity <= 0)
            throw new ArgumentOutOfRangeException(nameof(capacity));

        _commands = Channel.CreateBounded<WindowPlatformCommand>(new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false,
            AllowSynchronousContinuations = false
        }
        );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // PLATFORM COMMAND HANDLERS
    // ════════════════════════════════════════════════════════════════════════════════
    public void BindWindowModeHandler(Action<WindowMode> applyWindowMode)
        => this._applyWindowMode = applyWindowMode
            ?? throw new ArgumentNullException(nameof(applyWindowMode));

    public void BindWindowTitleHandler(Action<string> applyWindowTitle)
        => this._applyWindowTitle = applyWindowTitle
            ?? throw new ArgumentNullException(nameof(applyWindowTitle));

    public void BindCursorHandlers(
        Action<CursorMode>    applyCursorMode,
        Action<Vec2F<double>> applyCursorPosition
        )
    {
        this._applyCursorMode = applyCursorMode
            ?? throw new ArgumentNullException(nameof(applyCursorMode));
        this._applyCursorPosition = applyCursorPosition
            ?? throw new ArgumentNullException(nameof(applyCursorPosition));
    }

    public void BindCloseHandler(Action<WindowId> closeWindow)
        => this._closeWindow = closeWindow ?? throw new ArgumentNullException(nameof(closeWindow));

    public void UnbindCursorHandlers()
    {
        _applyCursorMode = null;
        _applyCursorPosition = null;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // COMMAND REQUESTS
    // ════════════════════════════════════════════════════════════════════════════════
    public WindowPlatformRequestStatus RequestWindowMode(WindowMode mode)
    {
        if (!CanAccept)
            return WindowPlatformRequestStatus.Rejected;

        if (_threading.CurrentRole == ThreadRole.Platform)
        {
            _threading.RequireRole(ThreadRole.Platform);
            if (_applyWindowMode is null)
                return WindowPlatformRequestStatus.Rejected;

            _applyWindowMode(mode);

            return WindowPlatformRequestStatus.Applied;
        }

        return TryPost(WindowPlatformCommand.ForWindowMode(mode))
            ? WindowPlatformRequestStatus.Queued
            : WindowPlatformRequestStatus.Rejected;
    }

    public WindowPlatformRequestStatus RequestWindowTitle(string title)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        if (!CanAccept)
            return WindowPlatformRequestStatus.Rejected;

        if (_threading.CurrentRole == ThreadRole.Platform)
        {
            _threading.RequireRole(ThreadRole.Platform);
            if (_applyWindowTitle is null)
                return WindowPlatformRequestStatus.Rejected;

            _applyWindowTitle(title);

            return WindowPlatformRequestStatus.Applied;
        }

        return TryPost(WindowPlatformCommand.ForWindowTitle(title))
            ? WindowPlatformRequestStatus.Queued
            : WindowPlatformRequestStatus.Rejected;
    }

    public bool RequestCursorMode(CursorMode mode)
    {
        if (!CanAccept)
            return false;

        if (_threading.CurrentRole == ThreadRole.Platform)
        {
            _threading.RequireRole(ThreadRole.Platform);
            if (_applyCursorMode is null)
                return false;

            _applyCursorMode(mode);

            return true;
        }

        return TryPost(WindowPlatformCommand.ForCursorMode(mode));
    }

    public bool RequestCursorPosition(Vec2F<double> position)
    {
        if (!CanAccept)
            return false;

        if (_threading.CurrentRole == ThreadRole.Platform)
        {
            _threading.RequireRole(ThreadRole.Platform);
            if (_applyCursorPosition is null)
                return false;

            _applyCursorPosition(position);

            return true;
        }

        return TryPost(WindowPlatformCommand.ForCursorPosition(position));
    }

    public bool RequestClose(WindowId windowId)
    {
        if (!CanAccept)
            return false;

        if (_threading.CurrentRole == ThreadRole.Platform)
        {
            _threading.RequireRole(ThreadRole.Platform);
            _closeWindow?.Invoke(windowId);

            return _closeWindow is not null;
        }

        return TryPost(WindowPlatformCommand.ForClose(windowId));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // COMMAND PROCESSING
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>Consumes all accepted commands on the owning platform callback context.</summary>
    public void ProcessPending()
    {
        _threading.RequireRole(ThreadRole.Platform);

        while (_commands.Reader.TryRead(out WindowPlatformCommand command))
        {
            try
            {
                Apply(command);
            }

            catch (Exception exception)
            {
                _logger.Error(
                    LogCategory,
                    nameof(WindowPlatformCommandQueue),
                    $"Platform command '{command.Kind}' failed.",
                    exception
                    );
            }
        }
    }

    /// <summary>Stops accepting new requests while retaining accepted items for a final drain.</summary>
    public void StopAccepting()
    {
        Interlocked.Exchange(ref _accepting, 0);
        _commands.Writer.TryComplete();
    }

    private bool CanAccept
        => Volatile.Read(ref _accepting) != 0
            && !_threading.CancellationToken.IsCancellationRequested;

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPER METHODS
    // ════════════════════════════════════════════════════════════════════════════════
    private bool TryPost(WindowPlatformCommand command)
    {
        if (!CanAccept)
            return false;

        return _commands.Writer.TryWrite(command);
    }

    private void Apply(WindowPlatformCommand command)
    {
        switch (command.Kind)
        {
            case WindowPlatformCommandKind.WindowTitle:
                if (_applyWindowTitle is null)
                    _logger.Warn(LogCategory, nameof(WindowPlatformCommandQueue),
                        "Queued window title request has no active window owner."
                    );
                else
                    _applyWindowTitle(command.Title!);
                break;

            case WindowPlatformCommandKind.WindowMode:
                if (_applyWindowMode is null)
                    _logger.Warn(LogCategory, nameof(WindowPlatformCommandQueue),
                        "Queued window mode request has no active window owner."
                    );
                else
                    _applyWindowMode(command.WindowMode);
                break;

            case WindowPlatformCommandKind.CursorMode:
                if (_applyCursorMode is null)
                    _logger.Warn(LogCategory, nameof(WindowPlatformCommandQueue),
                        "Queued cursor mode request has no active cursor owner."
                    );
                else
                    _applyCursorMode(command.CursorMode);
                break;

            case WindowPlatformCommandKind.CursorPosition:
                if (_applyCursorPosition is null)
                    _logger.Warn(LogCategory, nameof(WindowPlatformCommandQueue),
                        "Queued cursor position request has no active cursor owner."
                    );
                else
                    _applyCursorPosition(command.CursorPosition);
                break;

            case WindowPlatformCommandKind.CloseWindow:
                if (_closeWindow is null)
                    _logger.Warn(LogCategory, nameof(WindowPlatformCommandQueue),
                        "Queued close request has no active window owner."
                    );
                else
                    _closeWindow(command.WindowId);
                break;

            default:
                throw new ArgumentOutOfRangeException(
                    nameof(command),
                    command.Kind,
                    "Unknown platform window command."
                    );
        }
    }

    private enum WindowPlatformCommandKind
    {
        WindowTitle,
        WindowMode,
        CursorMode,
        CursorPosition,
        CloseWindow
    }

    private readonly record struct WindowPlatformCommand(
        WindowPlatformCommandKind Kind,
        string?                   Title,
        WindowMode                WindowMode,
        CursorMode                CursorMode,
        Vec2F<double>             CursorPosition,
        WindowId                  WindowId
        )
    {
        public static WindowPlatformCommand ForWindowMode(WindowMode mode)
            => new(WindowPlatformCommandKind.WindowMode, null, mode, default, default, default);

        public static WindowPlatformCommand ForWindowTitle(string title)
            => new(WindowPlatformCommandKind.WindowTitle, title, default, default, default, default);

        public static WindowPlatformCommand ForCursorMode(CursorMode mode)
            => new(WindowPlatformCommandKind.CursorMode, null, default, mode, default, default);

        public static WindowPlatformCommand ForCursorPosition(Vec2F<double> position)
            => new(WindowPlatformCommandKind.CursorPosition, null, default, default, position, default);

        public static WindowPlatformCommand ForClose(WindowId windowId)
            => new(WindowPlatformCommandKind.CloseWindow, null, default, default, default, windowId);
    }
}

internal enum WindowPlatformRequestStatus
{
    Applied,
    Queued,
    Rejected
}
