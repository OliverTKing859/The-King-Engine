using System;
using System.IO;
using System.Threading;
using TKingEngine.Infrastructure.Configuration.Discovery;

namespace TKingEngine.Infrastructure.Configuration.HotReload
{
    /// <summary>
    /// Observes TOML filesystem changes below one settings root.
    /// It does not load, parse, validate, diff, or apply settings.
    /// </summary>
    internal sealed class SettingsWatcher : IDisposable
    {
        private readonly SettingsRoot root;
        private readonly Action<SettingsFileChange> changed;
        private readonly Action<Exception>? error;
        private readonly FileSystemWatcher watcher;
        private int running;
        private int disposed;

        public SettingsWatcher(
            SettingsRoot root,
            Action<SettingsFileChange> changed,
            Action<Exception>? error = null)
        {
            this.root = root ?? throw new ArgumentNullException(nameof(root));
            this.changed = changed ?? throw new ArgumentNullException(nameof(changed));
            this.error = error;

            watcher = new FileSystemWatcher(root.Path, "*.toml")
            {
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.LastWrite
                    | NotifyFilters.FileName
                    | NotifyFilters.Size
                    | NotifyFilters.CreationTime,
                EnableRaisingEvents = false
            };

            watcher.Created += OnCreated;
            watcher.Changed += OnChanged;
            watcher.Deleted += OnDeleted;
            watcher.Renamed += OnRenamed;
            watcher.Error += OnError;
        }

        public bool IsRunning => Volatile.Read(ref running) != 0;

        public void Start()
        {
            ThrowIfDisposed();

            if (Interlocked.Exchange(ref running, 1) == 0)
                watcher.EnableRaisingEvents = true;
        }

        public void Stop()
        {
            if (Volatile.Read(ref disposed) != 0)
                return;

            if (Interlocked.Exchange(ref running, 0) != 0)
                watcher.EnableRaisingEvents = false;
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref disposed, 1) != 0)
                return;

            Interlocked.Exchange(ref running, 0);
            watcher.EnableRaisingEvents = false;
            watcher.Dispose();
        }

        private void OnCreated(object sender, FileSystemEventArgs args)
            => Report(new SettingsFileChange(
                SettingsFileChangeType.Created,
                ToRelativePath(args.FullPath)));

        private void OnChanged(object sender, FileSystemEventArgs args)
            => Report(new SettingsFileChange(
                SettingsFileChangeType.Changed,
                ToRelativePath(args.FullPath)));

        private void OnDeleted(object sender, FileSystemEventArgs args)
            => Report(new SettingsFileChange(
                SettingsFileChangeType.Deleted,
                ToRelativePath(args.FullPath)));

        private void OnRenamed(object sender, RenamedEventArgs args)
            => Report(new SettingsFileChange(
                SettingsFileChangeType.Renamed,
                ToRelativePath(args.FullPath),
                ToRelativePath(args.OldFullPath)));

        private void OnError(object sender, ErrorEventArgs args)
        {
            if (Volatile.Read(ref running) != 0)
                error?.Invoke(args.GetException());
        }

        private void Report(SettingsFileChange change)
        {
            if (Volatile.Read(ref running) != 0
                && Volatile.Read(ref disposed) == 0)
                changed(change);
        }

        private string ToRelativePath(string path)
        {
            string relative = System.IO.Path.GetRelativePath(root.Path, path);
            return relative.Replace(
                System.IO.Path.AltDirectorySeparatorChar,
                System.IO.Path.DirectorySeparatorChar);
        }

        private void ThrowIfDisposed()
        {
            if (Volatile.Read(ref disposed) != 0)
                throw new ObjectDisposedException(nameof(SettingsWatcher));
        }
    }
}
