using System.Threading;
using System.Threading.Channels;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Cursor.Modes;
using TKingEngine.API.Module.Window;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Modules.Window.Platform;

/// <summary>Bounded, window-owned command boundary for platform-affine requests.</summary>
internal sealed class WindowPlatformCommandQueue
{
    private static readonly LogCategory LogCategory = LogCategory.Window;

    private readonly ILogger logger;
    private readonly IEngineThreadingContext threading;
    private readonly Channel<WindowPlatformCommand> commands;
    private int accepting = 1;

    private Action<WindowMode>? applyWindowMode;
    private Action<string>? applyWindowTitle;
    private Action<CursorMode>? applyCursorMode;
    private Action<Vec2F<double>>? applyCursorPosition;
    private Action<WindowId>? closeWindow;

    public WindowPlatformCommandQueue(
        ILogger logger,
        IEngineThreadingContext threading,
        int capacity = 128)
    {
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        this.threading = threading ?? throw new ArgumentNullException(nameof(threading));

        if (capacity <= 0)
            throw new ArgumentOutOfRangeException(nameof(capacity));

        commands = Channel.CreateBounded<WindowPlatformCommand>(new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false,
            AllowSynchronousContinuations = false
        });
    }

    public void BindWindowModeHandler(Action<WindowMode> applyWindowMode)
        => this.applyWindowMode = applyWindowMode
            ?? throw new ArgumentNullException(nameof(applyWindowMode));

    public void BindWindowTitleHandler(Action<string> applyWindowTitle)
        => this.applyWindowTitle = applyWindowTitle
            ?? throw new ArgumentNullException(nameof(applyWindowTitle));

    public void BindCursorHandlers(
        Action<CursorMode> applyCursorMode,
        Action<Vec2F<double>> applyCursorPosition)
    {
        this.applyCursorMode = applyCursorMode
            ?? throw new ArgumentNullException(nameof(applyCursorMode));
        this.applyCursorPosition = applyCursorPosition
            ?? throw new ArgumentNullException(nameof(applyCursorPosition));
    }

    public void BindCloseHandler(Action<WindowId> closeWindow)
        => this.closeWindow = closeWindow ?? throw new ArgumentNullException(nameof(closeWindow));

    public void UnbindCursorHandlers()
    {
        applyCursorMode = null;
        applyCursorPosition = null;
    }

    public WindowPlatformRequestStatus RequestWindowMode(WindowMode mode)
    {
        if (!CanAccept)
            return WindowPlatformRequestStatus.Rejected;

        if (threading.CurrentRole == ThreadRole.Platform)
        {
            threading.RequireRole(ThreadRole.Platform);
            if (applyWindowMode is null)
                return WindowPlatformRequestStatus.Rejected;

            applyWindowMode(mode);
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

        if (threading.CurrentRole == ThreadRole.Platform)
        {
            threading.RequireRole(ThreadRole.Platform);
            if (applyWindowTitle is null)
                return WindowPlatformRequestStatus.Rejected;

            applyWindowTitle(title);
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

        if (threading.CurrentRole == ThreadRole.Platform)
        {
            threading.RequireRole(ThreadRole.Platform);
            if (applyCursorMode is null)
                return false;

            applyCursorMode(mode);
            return true;
        }

        return TryPost(WindowPlatformCommand.ForCursorMode(mode));
    }

    public bool RequestCursorPosition(Vec2F<double> position)
    {
        if (!CanAccept)
            return false;

        if (threading.CurrentRole == ThreadRole.Platform)
        {
            threading.RequireRole(ThreadRole.Platform);
            if (applyCursorPosition is null)
                return false;

            applyCursorPosition(position);
            return true;
        }

        return TryPost(WindowPlatformCommand.ForCursorPosition(position));
    }

    public bool RequestClose(WindowId windowId)
    {
        if (!CanAccept)
            return false;

        if (threading.CurrentRole == ThreadRole.Platform)
        {
            threading.RequireRole(ThreadRole.Platform);
            closeWindow?.Invoke(windowId);
            return closeWindow is not null;
        }

        return TryPost(WindowPlatformCommand.ForClose(windowId));
    }

    /// <summary>Consumes all accepted commands on the owning platform callback context.</summary>
    public void ProcessPending()
    {
        threading.RequireRole(ThreadRole.Platform);

        while (commands.Reader.TryRead(out WindowPlatformCommand command))
        {
            try
            {
                Apply(command);
            }
            catch (Exception exception)
            {
                logger.Error(
                    LogCategory,
                    nameof(WindowPlatformCommandQueue),
                    $"Platform command '{command.Kind}' failed.",
                    exception);
            }
        }
    }

    /// <summary>Stops accepting new requests while retaining accepted items for a final drain.</summary>
    public void StopAccepting()
    {
        Interlocked.Exchange(ref accepting, 0);
        commands.Writer.TryComplete();
    }

    private bool TryPost(WindowPlatformCommand command)
    {
        if (!CanAccept)
            return false;

        return commands.Writer.TryWrite(command);
    }

    private bool CanAccept
        => Volatile.Read(ref accepting) != 0
            && !threading.CancellationToken.IsCancellationRequested;

    private void Apply(WindowPlatformCommand command)
    {
        switch (command.Kind)
        {
            case WindowPlatformCommandKind.WindowTitle:
                if (applyWindowTitle is null)
                    logger.Warn(LogCategory, nameof(WindowPlatformCommandQueue),
                        "Queued window title request has no active window owner.");
                else
                    applyWindowTitle(command.Title!);
                break;

            case WindowPlatformCommandKind.WindowMode:
                if (applyWindowMode is null)
                    logger.Warn(LogCategory, nameof(WindowPlatformCommandQueue),
                        "Queued window mode request has no active window owner.");
                else
                    applyWindowMode(command.WindowMode);
                break;

            case WindowPlatformCommandKind.CursorMode:
                if (applyCursorMode is null)
                    logger.Warn(LogCategory, nameof(WindowPlatformCommandQueue),
                        "Queued cursor mode request has no active cursor owner.");
                else
                    applyCursorMode(command.CursorMode);
                break;

            case WindowPlatformCommandKind.CursorPosition:
                if (applyCursorPosition is null)
                    logger.Warn(LogCategory, nameof(WindowPlatformCommandQueue),
                        "Queued cursor position request has no active cursor owner.");
                else
                    applyCursorPosition(command.CursorPosition);
                break;

            case WindowPlatformCommandKind.CloseWindow:
                if (closeWindow is null)
                    logger.Warn(LogCategory, nameof(WindowPlatformCommandQueue),
                        "Queued close request has no active window owner.");
                else
                    closeWindow(command.WindowId);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(command), command.Kind, "Unknown platform window command.");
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
        string? Title,
        WindowMode WindowMode,
        CursorMode CursorMode,
        Vec2F<double> CursorPosition,
        WindowId WindowId)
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
