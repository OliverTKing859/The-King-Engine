using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using TKingEngine.Infrastructure.Configuration.Discovery;
using TKingEngine.Infrastructure.Configuration.HotReload;
using Xunit;

namespace TKingEngine.Test.Infrastructure.Config;

public sealed class SettingsWatcherDebounceTests : IDisposable
{
    private readonly string projectRoot = Path.Combine(
        Path.GetTempPath(),
        "TKingEngine.SettingsDebounce.Tests",
        Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(projectRoot))
            Directory.Delete(projectRoot, recursive: true);
    }

    [Fact]
    public async Task CoalescesChangedBurstPerFile()
    {
        SettingsRoot root = new(projectRoot);
        var stable = new ConcurrentQueue<StableSettingsChange>();
        using var stabilizer = Create(root, stable);

        stabilizer.Observe(Change(SettingsFileChangeType.Changed, "Window.toml"));
        stabilizer.Observe(Change(SettingsFileChangeType.Changed, "Window.toml"));
        stabilizer.Observe(Change(SettingsFileChangeType.Changed, "Window.toml"));

        StableSettingsChange result = await WaitFor(stable);
        await AssertNoAdditionalChange(stable);

        Assert.Equal(SettingsFileChangeType.Changed, result.ChangeType);
        Assert.Equal("Window.toml", result.Path);
    }

    [Fact]
    public async Task KeepsDifferentFilesIndependent()
    {
        SettingsRoot root = new(projectRoot);
        var stable = new ConcurrentQueue<StableSettingsChange>();
        using var stabilizer = Create(root, stable);

        stabilizer.Observe(Change(SettingsFileChangeType.Changed, "Window.toml"));
        stabilizer.Observe(Change(SettingsFileChangeType.Changed, "Graphics.toml"));

        StableSettingsChange first = await WaitFor(stable);
        StableSettingsChange second = await WaitFor(stable);
        var paths = new HashSet<string> { first.Path, second.Path };

        Assert.Equal(2, paths.Count);
        Assert.Contains("Window.toml", paths);
        Assert.Contains("Graphics.toml", paths);
    }

    [Fact]
    public async Task CoalescesCreatedAndChangedAsCreated()
    {
        SettingsRoot root = new(projectRoot);
        var stable = new ConcurrentQueue<StableSettingsChange>();
        using var stabilizer = Create(root, stable);

        stabilizer.Observe(Change(SettingsFileChangeType.Created, "Audio.toml"));
        stabilizer.Observe(Change(SettingsFileChangeType.Changed, "Audio.toml"));

        StableSettingsChange result = await WaitFor(stable);

        Assert.Equal(SettingsFileChangeType.Created, result.ChangeType);
    }

    [Fact]
    public async Task DeletedWinsOverChanged()
    {
        SettingsRoot root = new(projectRoot);
        var stable = new ConcurrentQueue<StableSettingsChange>();
        using var stabilizer = Create(root, stable);

        stabilizer.Observe(Change(SettingsFileChangeType.Changed, "Window.toml"));
        stabilizer.Observe(Change(SettingsFileChangeType.Deleted, "Window.toml"));

        StableSettingsChange result = await WaitFor(stable);

        Assert.Equal(SettingsFileChangeType.Deleted, result.ChangeType);
    }

    [Fact]
    public async Task PreservesRenamePaths()
    {
        SettingsRoot root = new(projectRoot);
        var stable = new ConcurrentQueue<StableSettingsChange>();
        using var stabilizer = Create(root, stable);

        stabilizer.Observe(new SettingsFileChange(
            SettingsFileChangeType.Renamed,
            "Display.toml",
            "Window.toml"));

        StableSettingsChange result = await WaitFor(stable);

        Assert.Equal(SettingsFileChangeType.Renamed, result.ChangeType);
        Assert.Equal("Window.toml", result.PreviousPath);
        Assert.Equal("Display.toml", result.Path);
    }

    [Fact]
    public async Task RetriesLockedFileUntilItBecomesAccessible()
    {
        SettingsRoot root = new(projectRoot);
        int attempts = 0;
        var stable = new ConcurrentQueue<StableSettingsChange>();
        using var stabilizer = new SettingsChangeStabilizer(
            root,
            stable.Enqueue,
            TimeSpan.FromMilliseconds(10),
            TimeSpan.FromMilliseconds(10),
            maxAttempts: 3,
            isAccessible: _ => Interlocked.Increment(ref attempts) >= 2);

        stabilizer.Observe(Change(SettingsFileChangeType.Changed, "Window.toml"));

        await WaitFor(stable);

        Assert.Equal(2, attempts);
    }

    [Fact]
    public async Task PermanentAccessibilityFailureProducesNoStableChange()
    {
        SettingsRoot root = new(projectRoot);
        var stable = new ConcurrentQueue<StableSettingsChange>();
        var failures = new ConcurrentQueue<Exception>();
        using var stabilizer = new SettingsChangeStabilizer(
            root,
            stable.Enqueue,
            TimeSpan.FromMilliseconds(10),
            TimeSpan.FromMilliseconds(10),
            maxAttempts: 2,
            isAccessible: _ => false,
            failed: failures.Enqueue);

        stabilizer.Observe(Change(SettingsFileChangeType.Changed, "Window.toml"));

        await WaitForFailure(failures);

        Assert.Empty(stable);
    }

    [Fact]
    public async Task DeletedChangeDoesNotRequireAccessibility()
    {
        SettingsRoot root = new(projectRoot);
        var stable = new ConcurrentQueue<StableSettingsChange>();
        using var stabilizer = new SettingsChangeStabilizer(
            root,
            stable.Enqueue,
            TimeSpan.FromMilliseconds(10),
            TimeSpan.FromMilliseconds(10),
            isAccessible: _ => throw new InvalidOperationException("Must not be called"));

        stabilizer.Observe(Change(SettingsFileChangeType.Deleted, "Window.toml"));

        Assert.Equal(SettingsFileChangeType.Deleted, (await WaitFor(stable)).ChangeType);
    }

    [Fact]
    public async Task DisposeCancelsPendingStabilization()
    {
        SettingsRoot root = new(projectRoot);
        var stable = new ConcurrentQueue<StableSettingsChange>();
        var stabilizer = Create(root, stable);
        stabilizer.Observe(Change(SettingsFileChangeType.Changed, "Window.toml"));
        stabilizer.Dispose();

        await Task.Delay(100);

        Assert.Empty(stable);
    }

    private SettingsChangeStabilizer Create(
        SettingsRoot root,
        ConcurrentQueue<StableSettingsChange> stable)
        => new(
            root,
            stable.Enqueue,
            TimeSpan.FromMilliseconds(20),
            TimeSpan.FromMilliseconds(10),
            maxAttempts: 2,
            isAccessible: _ => true);

    private static SettingsFileChange Change(
        SettingsFileChangeType type,
        string path)
        => new(type, path);

    private static async Task<StableSettingsChange> WaitFor(
        ConcurrentQueue<StableSettingsChange> changes)
    {
        for (int attempt = 0; attempt < 100; attempt++)
        {
            if (changes.TryDequeue(out StableSettingsChange? change))
                return change;

            await Task.Delay(10);
        }

        throw new TimeoutException("No stable settings change was produced.");
    }

    private static async Task WaitForFailure(ConcurrentQueue<Exception> failures)
    {
        for (int attempt = 0; attempt < 100; attempt++)
        {
            if (!failures.IsEmpty)
                return;

            await Task.Delay(10);
        }

        throw new TimeoutException("No stabilization failure was produced.");
    }

    private static async Task AssertNoAdditionalChange(
        ConcurrentQueue<StableSettingsChange> changes)
    {
        await Task.Delay(100);
        Assert.Empty(changes);
    }
}
