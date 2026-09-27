using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using TKingEngine.Core.HotReload;
using Xunit;

namespace TKingEngine.Test.Core.HotReload;

public sealed class ResourceHotReloadTests : IDisposable
{
    private readonly string rootPath = Path.Combine(
        Path.GetTempPath(),
        "TKingEngine.ResourceHotReload.Tests",
        Guid.NewGuid().ToString("N"));

    [Fact]
    public void WatcherReportsChangesWithoutKnowingResourceSemantics()
    {
        Directory.CreateDirectory(rootPath);
        using var signal = new ManualResetEventSlim();
        var changes = new ConcurrentQueue<ResourceChange>();
        using var watcher = new ResourceWatcher(
            rootPath,
            "*.*",
            change =>
            {
                changes.Enqueue(change);
                signal.Set();
            });

        watcher.Start();
        File.WriteAllText(Path.Combine(rootPath, "resource.data"), "value");

        Assert.True(signal.Wait(TimeSpan.FromSeconds(5)));
        Assert.Contains(
            changes,
            change => change.Path == "resource.data"
                && change.ChangeType is ResourceChangeType.Created
                    or ResourceChangeType.Changed);
    }

    [Fact]
    public void StabilizerCoalescesAChangeBurstIntoOneStableChange()
    {
        Directory.CreateDirectory(rootPath);
        var stableChanges = new ConcurrentQueue<StableResourceChange>();
        using var signal = new ManualResetEventSlim();
        using var stabilizer = new ResourceChangeStabilizer(
            rootPath,
            change =>
            {
                stableChanges.Enqueue(change);
                signal.Set();
            },
            debounceWindow: TimeSpan.FromMilliseconds(20),
            retryDelay: TimeSpan.FromMilliseconds(5),
            isAccessible: _ => true);

        stabilizer.Observe(new ResourceChange(
            ResourceChangeType.Changed,
            "resource.data"));
        stabilizer.Observe(new ResourceChange(
            ResourceChangeType.Changed,
            "resource.data"));

        Assert.True(signal.Wait(TimeSpan.FromSeconds(5)));
        Assert.Single(stableChanges);
        Assert.True(stableChanges.TryPeek(out StableResourceChange? change));
        Assert.Equal(ResourceChangeType.Changed, change!.ChangeType);
    }

    [Fact]
    public void StopPreventsFurtherWatcherNotifications()
    {
        Directory.CreateDirectory(rootPath);
        int notifications = 0;
        using var watcher = new ResourceWatcher(
            rootPath,
            "*.*",
            _ => Interlocked.Increment(ref notifications));

        watcher.Start();
        watcher.Stop();
        File.WriteAllText(Path.Combine(rootPath, "stopped.data"), "value");
        Thread.Sleep(200);

        Assert.False(watcher.IsRunning);
        Assert.Equal(0, Volatile.Read(ref notifications));
    }

    public void Dispose()
    {
        if (Directory.Exists(rootPath))
            Directory.Delete(rootPath, recursive: true);
    }
}
