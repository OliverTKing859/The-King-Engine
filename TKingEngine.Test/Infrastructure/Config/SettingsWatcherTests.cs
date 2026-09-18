using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using TKingEngine.Infrastructure.Configuration.Discovery;
using TKingEngine.Infrastructure.Configuration.HotReload;
using Xunit;

namespace TKingEngine.Test.Infrastructure.Config;

public sealed class SettingsWatcherTests : IDisposable
{
    private readonly string projectRoot = Path.Combine(
        Path.GetTempPath(),
        "TKingEngine.SettingsWatcher.Tests",
        Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(projectRoot))
            Directory.Delete(projectRoot, recursive: true);
    }

    [Fact]
    public void ReportsCreatedTomlFiles()
    {
        SettingsRoot root = CreateRoot();
        using var watcher = CreateWatcher(root, out var changes);
        watcher.Start();

        File.WriteAllText(Path.Combine(root.Path, "Audio.toml"), "[Audio]\nEnabled = true");

        SettingsFileChange change = WaitFor(
            changes,
            item => item.ChangeType == SettingsFileChangeType.Created
                && item.Path == "Audio.toml");

        Assert.Null(change.PreviousPath);
    }

    [Fact]
    public void ReportsChangedTomlFiles()
    {
        SettingsRoot root = CreateRoot();
        string path = Path.Combine(root.Path, "Window.toml");
        File.WriteAllText(path, "[Window]\nWidth = 1920");
        using var watcher = CreateWatcher(root, out var changes);
        watcher.Start();

        File.AppendAllText(path, "\nHeight = 1080");

        SettingsFileChange change = WaitFor(
            changes,
            item => item.ChangeType == SettingsFileChangeType.Changed
                && item.Path == "Window.toml");

        Assert.Equal("Window.toml", change.Path);
    }

    [Fact]
    public void ReportsDeletedTomlFiles()
    {
        SettingsRoot root = CreateRoot();
        string path = Path.Combine(root.Path, "Graphics.toml");
        File.WriteAllText(path, "[Graphics]\nVSync = true");
        using var watcher = CreateWatcher(root, out var changes);
        watcher.Start();

        File.Delete(path);

        SettingsFileChange change = WaitFor(
            changes,
            item => item.ChangeType == SettingsFileChangeType.Deleted
                && item.Path == "Graphics.toml");

        Assert.Null(change.PreviousPath);
    }

    [Fact]
    public void ReportsRenamedTomlFilesWithBothPaths()
    {
        SettingsRoot root = CreateRoot();
        string oldPath = Path.Combine(root.Path, "Window.toml");
        string newPath = Path.Combine(root.Path, "Display.toml");
        File.WriteAllText(oldPath, "[Window]\nMode = \"Windowed\"");
        using var watcher = CreateWatcher(root, out var changes);
        watcher.Start();

        File.Move(oldPath, newPath);

        SettingsFileChange change = WaitFor(
            changes,
            item => item.ChangeType == SettingsFileChangeType.Renamed
                && item.Path == "Display.toml");

        Assert.Equal("Window.toml", change.PreviousPath);
    }

    [Fact]
    public void ReportsTomlFilesInNestedDirectories()
    {
        SettingsRoot root = CreateRoot();
        using var watcher = CreateWatcher(root, out var changes);
        watcher.Start();
        string directory = Path.Combine(root.Path, "User");
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "Preferences.toml"), "[User]");

        SettingsFileChange change = WaitFor(
            changes,
            item => item.ChangeType == SettingsFileChangeType.Created
                && item.Path == Path.Combine("User", "Preferences.toml"));

        Assert.Equal(Path.Combine("User", "Preferences.toml"), change.Path);
    }

    [Fact]
    public void IgnoresNonTomlAndOutsideFiles()
    {
        SettingsRoot root = CreateRoot();
        var changes = new ChangeCollector();
        using var watcher = new SettingsWatcher(root, changes.Add);
        watcher.Start();

        File.WriteAllText(Path.Combine(root.Path, "README.md"), "readme");
        File.WriteAllText(Path.Combine(root.Path, "test.json"), "{}");
        string outside = Path.Combine(projectRoot, "Outside");
        Directory.CreateDirectory(outside);
        File.WriteAllText(Path.Combine(outside, "Window.toml"), "[Window]");

        Thread.Sleep(300);

        Assert.Equal(0, changes.Count);
    }

    [Fact]
    public void StopAndDisposePreventFurtherNotifications()
    {
        SettingsRoot root = CreateRoot();
        using var watcher = CreateWatcher(root, out var changes);
        watcher.Start();
        Assert.True(watcher.IsRunning);
        watcher.Start();
        watcher.Stop();

        File.WriteAllText(Path.Combine(root.Path, "Stopped.toml"), "[Stopped]");
        Thread.Sleep(300);
        Assert.False(watcher.IsRunning);
        Assert.Equal(0, changes.Count);
    }

    [Fact]
    public void StartAfterDisposeIsRejected()
    {
        SettingsRoot root = CreateRoot();
        var watcher = CreateWatcher(root, out _);
        watcher.Dispose();

        Assert.Throws<ObjectDisposedException>(watcher.Start);
    }

    private SettingsRoot CreateRoot()
        => new(projectRoot);

    private static SettingsWatcher CreateWatcher(
        SettingsRoot root,
        out ChangeCollector changes)
    {
        changes = new ChangeCollector();
        return new SettingsWatcher(root, changes.Add);
    }

    private static SettingsFileChange WaitFor(
        ChangeCollector changes,
        Func<SettingsFileChange, bool> predicate)
        => changes.WaitFor(predicate, TimeSpan.FromSeconds(5));

    private sealed class ChangeCollector
    {
        private readonly object sync = new();
        private readonly System.Collections.Generic.List<SettingsFileChange> items = new();
        private readonly ManualResetEventSlim signal = new();

        public void Add(SettingsFileChange change)
        {
            lock (sync)
                items.Add(change);
            signal.Set();
        }

        public int Count
        {
            get
            {
                lock (sync)
                    return items.Count;
            }
        }

        public SettingsFileChange WaitFor(
            Func<SettingsFileChange, bool> predicate,
            TimeSpan timeout)
        {
            DateTime deadline = DateTime.UtcNow + timeout;

            while (DateTime.UtcNow < deadline)
            {
                lock (sync)
                {
                    foreach (SettingsFileChange item in items)
                        if (predicate(item))
                            return item;
                }

                signal.Wait(TimeSpan.FromMilliseconds(50));
                signal.Reset();
            }

            throw new TimeoutException("The expected settings file change was not observed.");
        }

    }
}
