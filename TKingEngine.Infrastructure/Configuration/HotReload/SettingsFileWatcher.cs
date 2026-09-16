using System;
using System.IO;
using System.Threading;

namespace TKingEngine.Infrastructure.Configuration.HotReload
{
    /// <summary>
    /// Reports coalesced changes to one settings file. It never loads or applies data.
    /// </summary>
    internal sealed class SettingsFileWatcher : IDisposable
    {
        private readonly FileSystemWatcher watcher;
        private readonly Timer debounceTimer;
        private readonly Action changed;
        private int disposed;

        public SettingsFileWatcher(string path, Action changed)
        {
            ArgumentNullException.ThrowIfNull(changed);

            string directory = Path.GetDirectoryName(path)
                ?? throw new ArgumentException("Settings path has no directory.", nameof(path));

            Directory.CreateDirectory(directory);

            this.changed = changed;
            debounceTimer = new Timer(OnDebouncedChange, null, Timeout.Infinite, Timeout.Infinite);
            watcher = new FileSystemWatcher(directory, Path.GetFileName(path))
            {
                NotifyFilter = NotifyFilters.LastWrite
                    | NotifyFilters.FileName
                    | NotifyFilters.Size,
                IncludeSubdirectories = false,
                EnableRaisingEvents = true
            };

            watcher.Changed += OnFileEvent;
            watcher.Created += OnFileEvent;
            watcher.Deleted += OnFileEvent;
            watcher.Renamed += OnRenamed;
        }

        private void OnFileEvent(object sender, FileSystemEventArgs args)
            => debounceTimer.Change(250, Timeout.Infinite);

        private void OnRenamed(object sender, RenamedEventArgs args)
            => debounceTimer.Change(250, Timeout.Infinite);

        private void OnDebouncedChange(object? state)
        {
            if (Volatile.Read(ref disposed) == 0)
                changed();
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref disposed, 1) != 0)
                return;

            watcher.Dispose();
            debounceTimer.Dispose();
        }
    }
}
