namespace TKingEngine.Core.HotReload
{
    /// <summary>
    /// Observes filesystem changes below one resource root.
    /// It does not load, parse, validate, diff, or apply settings.
    /// </summary>
    public sealed class ResourceWatcher : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly string                 _rootPath;
        private readonly Action<ResourceChange> _changed;
        private readonly Action<Exception>?     _error;
        private readonly FileSystemWatcher      _watcher;
        private          int                    _running;
        private          int                    _disposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public bool IsRunning => Volatile.Read(ref _running) != 0;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public ResourceWatcher(
            string                 rootPath,
            string                 filter,
            Action<ResourceChange> changed,
            Action<Exception>?     error = null
            )
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(rootPath);
            ArgumentException.ThrowIfNullOrWhiteSpace(filter);
            this._rootPath = Path.GetFullPath(rootPath);
            this._changed  = changed ?? throw new ArgumentNullException(nameof(changed));
            this._error    = error;

            _watcher = new FileSystemWatcher(this._rootPath, filter)
            {
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.LastWrite
                    | NotifyFilters.FileName
                    | NotifyFilters.Size
                    | NotifyFilters.CreationTime,
                EnableRaisingEvents = false
            };

            _watcher.Created += OnCreated;
            _watcher.Changed += OnChanged;
            _watcher.Deleted += OnDeleted;
            _watcher.Renamed += OnRenamed;
            _watcher.Error += OnError;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        public void Start()
        {
            ThrowIfDisposed();

            if (Interlocked.Exchange(ref _running, 1) == 0)
                _watcher.EnableRaisingEvents = true;
        }

        public void Stop()
        {
            if (Volatile.Read(ref _disposed) != 0)
                return;

            if (Interlocked.Exchange(ref _running, 0) != 0)
                _watcher.EnableRaisingEvents = false;
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
                return;

            Interlocked.Exchange(ref _running, 0);
            _watcher.EnableRaisingEvents = false;
            _watcher.Dispose();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPERS
        // ════════════════════════════════════════════════════════════════════════════════
        private void OnCreated(object sender, FileSystemEventArgs args)
            => Report(new ResourceChange(
                ResourceChangeType.Created,
                ToRelativePath(args.FullPath)
                )
            );

        private void OnChanged(object sender, FileSystemEventArgs args)
            => Report(new ResourceChange(
                ResourceChangeType.Changed,
                ToRelativePath(args.FullPath)
                )
            );

        private void OnDeleted(object sender, FileSystemEventArgs args)
            => Report(new ResourceChange(
                ResourceChangeType.Deleted,
                ToRelativePath(args.FullPath)
                )
            );

        private void OnRenamed(object sender, RenamedEventArgs args)
            => Report(new ResourceChange(
                ResourceChangeType.Renamed,
                ToRelativePath(args.FullPath),
                ToRelativePath(args.OldFullPath)
                )
            );

        private void OnError(object sender, ErrorEventArgs args)
        {
            if (Volatile.Read(ref _running) != 0)
                _error?.Invoke(args.GetException());
        }

        private void Report(ResourceChange change)
        {
            if (Volatile.Read(ref _running) != 0
                && Volatile.Read(ref _disposed) == 0)
                _changed(change);
        }

        private string ToRelativePath(string path)
        {
            string relative = System.IO.Path.GetRelativePath(_rootPath, path);

            return relative.Replace(
                System.IO.Path.AltDirectorySeparatorChar,
                System.IO.Path.DirectorySeparatorChar
                );
        }

        private void ThrowIfDisposed()
        {
            if (Volatile.Read(ref _disposed) != 0)
                throw new ObjectDisposedException(nameof(ResourceWatcher));
        }
    }
}
