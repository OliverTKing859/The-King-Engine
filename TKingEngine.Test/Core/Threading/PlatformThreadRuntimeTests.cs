using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.Core.Loop;
using TKingEngine.Core.Threading;
using TKingEngine.Infrastructure.Logger.Console;
using TKingEngine.Internal.Core.Threading;
using Xunit;

namespace TKingEngine.Test.Core.Threading;

public sealed class PlatformThreadRuntimeTests
{
    [Fact]
    public void PlatformRuntimeCreatesNamedPhysicalPlatformThread()
    {
        using var threading = new EngineThreadingContext();
        threading.Start();

        int callerThreadId = Environment.CurrentManagedThreadId;
        int platformThreadId = 0;
        ThreadRole platformRole = ThreadRole.Unknown;
        string? platformThreadName = null;
        ILogger logger = new ConsoleLogger();
        using var runtime = new PlatformThreadRuntime(threading, logger);

        runtime.Run(() =>
        {
            threading.RequireRole(ThreadRole.Platform);
            platformThreadId = Environment.CurrentManagedThreadId;
            platformRole = threading.CurrentRole;
            platformThreadName = Thread.CurrentThread.Name;
        });

        Assert.NotEqual(callerThreadId, platformThreadId);
        Assert.Equal(ThreadRole.Platform, platformRole);
        Assert.Equal("TKE Platform Thread", platformThreadName);
    }
}
