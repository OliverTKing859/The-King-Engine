using System;
using System.IO;
using System.Threading;

namespace TKingEngine.Core.HotReload
{
    /// <summary>
    /// Observes filesystem changes below one resource root.
    /// It does not load, parse, validate, diff, or apply settings.
    /// </summary>
    internal sealed class ResourceWatcher : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly string rootPath;
        private readonly Action<ResourceChange> changed;
        private readonly Action<Exception>? error;
        private readonly FileSystemWatcher watcher;
        private int running;
        private int disposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public bool IsRunning => Volatile.Read(ref running) != 0;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public ResourceWatcher(
            string rootPath,
            string filter,
            Action<ResourceChange> changed,
            Action<Exception>? error = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(rootPath);
            ArgumentException.ThrowIfNullOrWhiteSpace(filter);
            this.rootPath = Path.GetFullPath(rootPath);
            this.changed = changed ?? throw new ArgumentNullException(nameof(changed));
            this.error = error;

            watcher = new FileSystemWatcher(this.rootPath, filter)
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

        // ════════════════════════════════════════════════════════════════════════════════
        // METHODS
        // ════════════════════════════════════════════════════════════════════════════════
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

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPERS
        // ════════════════════════════════════════════════════════════════════════════════
        private void OnCreated(object sender, FileSystemEventArgs args)
            => Report(new ResourceChange(
                ResourceChangeType.Created,
                ToRelativePath(args.FullPath)));

        private void OnChanged(object sender, FileSystemEventArgs args)
            => Report(new ResourceChange(
                ResourceChangeType.Changed,
                ToRelativePath(args.FullPath)));

        private void OnDeleted(object sender, FileSystemEventArgs args)
            => Report(new ResourceChange(
                ResourceChangeType.Deleted,
                ToRelativePath(args.FullPath)));

        private void OnRenamed(object sender, RenamedEventArgs args)
            => Report(new ResourceChange(
                ResourceChangeType.Renamed,
                ToRelativePath(args.FullPath),
                ToRelativePath(args.OldFullPath)));

        private void OnError(object sender, ErrorEventArgs args)
        {
            if (Volatile.Read(ref running) != 0)
                error?.Invoke(args.GetException());
        }

        private void Report(ResourceChange change)
        {
            if (Volatile.Read(ref running) != 0
                && Volatile.Read(ref disposed) == 0)
                changed(change);
        }

        private string ToRelativePath(string path)
        {
            string relative = System.IO.Path.GetRelativePath(rootPath, path);
            return relative.Replace(
                System.IO.Path.AltDirectorySeparatorChar,
                System.IO.Path.DirectorySeparatorChar);
        }

        private void ThrowIfDisposed()
        {
            if (Volatile.Read(ref disposed) != 0)
                throw new ObjectDisposedException(nameof(ResourceWatcher));
        }
    }
}
