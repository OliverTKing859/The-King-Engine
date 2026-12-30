using Xunit;

using TKingEngine.API.Core.Game;
using TKingEngine.API.Module.Config;
using TKingEngine.API.Module.Cursor.Modes;
using TKingEngine.API.Module.Window;

using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Window.Config;

using TKingEngine.Core.Threading;

using TKingEngine.Infrastructure.Logger.Console;

using TKingEngine.Modules.Window.Config;
using TKingEngine.Modules.Window.Platform;

namespace TKingEngine.Tests.Modules.Window;

public sealed class WindowPlatformCommandQueueTests
{
    [Fact]
    public void ExternalConfigurationIsAppliedOnlyWhenPlatformOwnerPumps()
    {
        using var threading = new EngineThreadingContext();
        using (threading.EnterRole(ThreadRole.Platform))
        {
        }
        threading.Start();

        int transitions = 0;
        var configuration = new WindowConfigurationService(
            new ConsoleLogger(),
            () => new EmptyConfiguration(),
            new EngineWindowConfig()
            );
        configuration.Prepare();
        configuration.BindTransition(_ =>
        {
            transitions++;

            return true;
        }
        );

        var queue = new WindowPlatformCommandQueue(new ConsoleLogger(), threading);
        WindowMode appliedMode = WindowMode.Windowed;
        queue.BindWindowModeHandler(mode => appliedMode = mode);
        configuration.BindPlatformCommands(queue);
        configuration.BindThreadingContext(threading);

        bool accepted = false;
        Exception? failure = null;
        WindowSettingsChange? gameRequest = null;
        configuration.BindGameThreadDispatcher(change =>
        {
            gameRequest = change;

            return true;
        }
        );
        var watcherThread = new Thread(() =>
        {
            try
            {
                accepted = configuration.ApplyExternalConfiguration(
                    new GameConfiguration(WindowMode.Fullscreen)
                    );
            }

            catch (Exception exception)
            {
                failure = exception;
            }
        }
        );

        watcherThread.Start();
        watcherThread.Join();

        Assert.Null(failure);
        Assert.True(accepted);
        Assert.Equal(WindowMode.Windowed, configuration.State.Mode);
        Assert.Equal(0, transitions);

        using (threading.EnterRole(ThreadRole.Game))
        {
            Assert.NotNull(gameRequest);
            Assert.True(configuration.ApplyExternalConfigurationOnGameThread(gameRequest!.Value));
            Assert.Equal(WindowMode.Fullscreen, configuration.State.Mode);
            Assert.Equal(WindowMode.Windowed, appliedMode);
        }

        using (threading.EnterRole(ThreadRole.Platform))
            queue.ProcessPending();

        Assert.Equal(WindowMode.Fullscreen, appliedMode);
        Assert.Equal(0, transitions);
    }

    [Fact]
    public void RuntimeSettingsReturnPendingAndApplyAtPlatformBoundary()
    {
        using var threading = new EngineThreadingContext();
        using (threading.EnterRole(ThreadRole.Platform))
        {
        }
        threading.Start();

        var configuration = new WindowConfigurationService(
            new ConsoleLogger(),
            () => new EmptyConfiguration(),
            new EngineWindowConfig()
            );
        configuration.Prepare();
        configuration.BindTransition(_ => true);

        WindowMode platformMode = WindowMode.Windowed;
        var queue = new WindowPlatformCommandQueue(new ConsoleLogger(), threading);
        queue.BindWindowModeHandler(mode => platformMode = mode);
        configuration.BindPlatformCommands(queue);
        configuration.BindThreadingContext(threading);

        RuntimeSettingsChangeResult request;
        using (threading.EnterRole(ThreadRole.Game))
        {
            request = configuration.ApplyRuntimeSettings(
                new WindowSettingsChange { Mode = WindowMode.Fullscreen }
                );
            Assert.Equal(WindowMode.Fullscreen, configuration.State.Mode);
            Assert.Equal(WindowMode.Windowed, platformMode);
        }

        Assert.Equal(RuntimeSettingsChangeStatus.Pending, request.Status);

        using (threading.EnterRole(ThreadRole.Platform))
            queue.ProcessPending();

        Assert.Equal(WindowMode.Fullscreen, configuration.State.Mode);
        Assert.Equal(WindowMode.Fullscreen, platformMode);
    }

    [Fact]
    public void FullQueueRejectsNewCursorRequestsAndShutdownDrainsAcceptedCommands()
    {
        using var threading = new EngineThreadingContext();
        using (threading.EnterRole(ThreadRole.Platform))
        {
        }
        threading.Start();

        CursorMode? appliedMode = null;
        var queue = new WindowPlatformCommandQueue(
            new ConsoleLogger(),
            threading,
            capacity: 1
            );
        queue.BindWindowModeHandler(_ => { });
        queue.BindCursorHandlers(mode => appliedMode = mode, _ => { });

        using (threading.EnterRole(ThreadRole.Game))
        {
            Assert.True(queue.RequestCursorMode(CursorMode.Locked));
            Assert.False(queue.RequestCursorMode(CursorMode.Visible));
        }

        queue.StopAccepting();

        using (threading.EnterRole(ThreadRole.Platform))
            queue.ProcessPending();

        Assert.Equal(CursorMode.Locked, appliedMode);

        using (threading.EnterRole(ThreadRole.Game))
            Assert.False(queue.RequestCursorMode(CursorMode.Visible));
    }

    [Fact]
    public void PendingCommandsCannotBeProcessedFromGameRole()
    {
        using var threading = new EngineThreadingContext();
        using (threading.EnterRole(ThreadRole.Platform))
        {
        }
        threading.Start();
        var queue = new WindowPlatformCommandQueue(new ConsoleLogger(), threading);
        queue.BindWindowModeHandler(_ => { });

        using (threading.EnterRole(ThreadRole.Game))
        {
            Assert.Throws<ThreadAffinityException>(queue.ProcessPending);
        }
    }

    [Fact]
    public void CloseRequestRunsOnlyWhenPlatformOwnerPumps()
    {
        using var threading = new EngineThreadingContext();
        using (threading.EnterRole(ThreadRole.Platform))
        {
        }
        threading.Start();

        bool closed = false;
        var queue = new WindowPlatformCommandQueue(new ConsoleLogger(), threading);
        queue.BindCloseHandler(_ => closed = true);

        using (threading.EnterRole(ThreadRole.Game))
        {
            Assert.True(queue.RequestClose(new WindowId(1)));
            Assert.False(closed);
        }

        using (threading.EnterRole(ThreadRole.Platform))
            queue.ProcessPending();

        Assert.True(closed);
    }

    [Fact]
    public void WindowTitleRequestRunsOnlyWhenPlatformOwnerPumps()
    {
        using var threading = new EngineThreadingContext();
        using (threading.EnterRole(ThreadRole.Platform))
        {
        }
        threading.Start();

        string? title = null;
        var queue = new WindowPlatformCommandQueue(new ConsoleLogger(), threading);
        queue.BindWindowTitleHandler(value => title = value);

        using (threading.EnterRole(ThreadRole.Game))
        {
            Assert.Equal(
                WindowPlatformRequestStatus.Queued,
                queue.RequestWindowTitle("Updated title")
                );
            Assert.Null(title);
        }

        using (threading.EnterRole(ThreadRole.Platform))
            queue.ProcessPending();

        Assert.Equal("Updated title", title);
    }

    [Fact]
    public void EngineCancellationRejectsNewPlatformRequestsButAcceptedCommandsCanDrain()
    {
        using var threading = new EngineThreadingContext();
        using (threading.EnterRole(ThreadRole.Platform))
        {
        }
        threading.Start();

        var appliedModes = new List<CursorMode>();
        var queue = new WindowPlatformCommandQueue(new ConsoleLogger(), threading);
        queue.BindWindowModeHandler(_ => { });
        queue.BindCursorHandlers(appliedModes.Add, _ => { });

        using (threading.EnterRole(ThreadRole.Game))
        {
            Assert.True(queue.RequestCursorMode(CursorMode.Locked));
            threading.BeginShutdown();
            Assert.False(queue.RequestCursorMode(CursorMode.Visible));
        }

        queue.StopAccepting();
        using (threading.EnterRole(ThreadRole.Platform))
            queue.ProcessPending();

        Assert.Equal(new[] { CursorMode.Locked }, appliedModes);
    }

    private sealed class EmptyConfiguration : IConfig
    {
        public bool TryGet<TConfig>(out TConfig? configuration)
            where TConfig : class
        {
            configuration = null;

            return false;
        }
    }

    private sealed class GameConfiguration(WindowMode mode) : IGameConfiguration
    {
        public IReadOnlyDictionary<string, object?> Values
            => new Dictionary<string, object?>();

        public bool TryGet<T>(
            string section,
            string key,
            out T  value
            )
        {
            if (section == "Window" && key == "Mode" && typeof(T) == typeof(string))
            {
                value = (T)(object)mode.ToString();

                return true;
            }

            value = default!;

            return false;
        }
    }
}
