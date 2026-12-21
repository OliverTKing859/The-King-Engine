namespace TKingEngine.Core.HotReload
{
    /// <summary>
    /// Coalesces filesystem bursts per resource and emits changes after a resource is readable.
    /// It never parses, validates, applies, or commits settings.
    /// </summary>
    public sealed class ResourceChangeStabilizer : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        public static readonly TimeSpan DefaultDebounceWindow = TimeSpan.FromMilliseconds(200);
        public static readonly TimeSpan DefaultRetryDelay     = TimeSpan.FromMilliseconds(50);
        public const  int               DefaultMaxAttempts    = 3;

        private readonly string _rootPath;

        private readonly Action<StableResourceChange> _stabilized;
        private readonly Action<Exception>?           _failed;

        private readonly TimeSpan _debounceWindow;
        private readonly TimeSpan _retryDelay;

        private readonly int _maxAttempts;

        private readonly Func<string, bool> _isAccessible;

        private readonly object _sync = new();
        private readonly Dictionary<string, PendingChange> _pending = new(StringComparer.OrdinalIgnoreCase);

        private int _disposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public ResourceChangeStabilizer(
            string                       rootPath,
            Action<StableResourceChange> stabilized,
            TimeSpan?                    debounceWindow = null,
            TimeSpan?                    retryDelay     = null,
            int                          maxAttempts    = DefaultMaxAttempts,
            Func<string, bool>?          isAccessible   = null,
            Action<Exception>?           failed         = null
            )
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(rootPath);

            this._rootPath       = Path.GetFullPath(rootPath);

            this._stabilized     = stabilized     ?? throw new ArgumentNullException(nameof(stabilized));
            this._failed         = failed;
            this._debounceWindow = debounceWindow ?? DefaultDebounceWindow;
            this._retryDelay     = retryDelay     ?? DefaultRetryDelay;

            if (this._debounceWindow < TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(debounceWindow));

            if (this._retryDelay < TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(retryDelay));

            if (maxAttempts <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxAttempts));

            this._maxAttempts  = maxAttempts;
            this._isAccessible = isAccessible ?? CanRead;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CHANGE OBSERVATION
        // ════════════════════════════════════════════════════════════════════════════════
        public void Observe(ResourceChange change)
        {
            ArgumentNullException.ThrowIfNull(change);

            PendingChange current;
            lock (_sync)
            {
                ThrowIfDisposed();

                string key = GetKey(change);
                if (!_pending.TryGetValue(key, out current!))
                {
                    (key, current) = FindRenamePredecessor(change, key);
                    _pending[key]   = current;
                }
                else
                {
                    current.TokenSource.Cancel();

                    current = new PendingChange(
                        Merge(current.Change, change),
                        new CancellationTokenSource()
                    );

                    _pending[key] = current;
                }
            }

            _ = StabilizeAsync(GetKey(current.Change), current);
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
                return;

            lock (_sync)
            {
                foreach (PendingChange change in _pending.Values)
                    change.TokenSource.Cancel();

                _pending.Clear();
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        private async Task StabilizeAsync(string key, PendingChange expected)
        {
            try
            {
                await Task.Delay(_debounceWindow, expected.TokenSource.Token).ConfigureAwait(false);

                for (int attempt = 1; attempt <= _maxAttempts; attempt++)
                {
                    expected.TokenSource.Token.ThrowIfCancellationRequested();

                    if (expected.Change.ChangeType == ResourceChangeType.Deleted || IsChangeAccessible(expected.Change))
                    {
                        if (TryRemove(key, expected))
                            _stabilized(ToStableChange(expected.Change));

                        return;
                    }

                    if (attempt < _maxAttempts)
                        await Task.Delay(_retryDelay, expected.TokenSource.Token).ConfigureAwait(false);
                }

                if (TryRemove(key, expected))
                    _failed?.Invoke(new IOException
                        ($"Resource '{expected.Change.Path}' did not stabilize.")
                    );
            }
            catch (OperationCanceledException)
            {
                // ═══ A newer event or disposal superseded this pending change.
            }
            catch (Exception exception)
            {
                if (TryRemove(key, expected))
                    _failed?.Invoke(exception);
            }
            finally
            {
                expected.TokenSource.Dispose();
            }
        }

        private bool IsChangeAccessible(ResourceChange change)
        {
            string path = Path.Combine(_rootPath, change.Path);
            try
            {
                return _isAccessible(path);
            }
            catch (Exception exception) when (
                exception is IOException or UnauthorizedAccessException
                )
            {
                return false;
            }
        }

        private bool TryRemove(string key, PendingChange expected)
        {
            lock (_sync)
            {
                if (!_pending.TryGetValue(key, out PendingChange? current) || !ReferenceEquals(current, expected))
                    return false;

                _pending.Remove(key);

                return true;
            }
        }

        private (string Key, PendingChange Pending) FindRenamePredecessor(
            ResourceChange change,
            string         key
            )
        {
            if (change.ChangeType == ResourceChangeType.Renamed && change.PreviousPath is not null)
            {
                foreach ((string existingKey, PendingChange existing) in _pending)
                {
                    if (!string.Equals(
                            existing.Change.Path,
                            change.PreviousPath,
                            StringComparison.OrdinalIgnoreCase)
                        )
                        continue;

                    existing.TokenSource.Cancel();

                    return (
                        existingKey,
                        new PendingChange(
                            Merge(existing.Change, change),
                            new CancellationTokenSource()
                        )
                    );
                }
            }

            return (
                key,
                new PendingChange(change, new CancellationTokenSource()
                )
            );
        }

        private static string GetKey(ResourceChange change)
            => change.PreviousPath ?? change.Path;

        private static ResourceChange Merge(
            ResourceChange previous,
            ResourceChange next
            )
        {
            if (next.ChangeType == ResourceChangeType.Deleted)
                return new ResourceChange(
                    ResourceChangeType.Deleted,
                    next.Path
            );

            if (previous.ChangeType == ResourceChangeType.Created
                && next.ChangeType is ResourceChangeType.Changed
                    or ResourceChangeType.Created
            )

                return new ResourceChange(
                    ResourceChangeType.Created,
                    next.Path
            );

            if (previous.ChangeType == ResourceChangeType.Renamed && next.ChangeType == ResourceChangeType.Changed)
                return previous with { Path = next.Path };

            if (next.ChangeType == ResourceChangeType.Renamed)
                return new ResourceChange(
                    ResourceChangeType.Renamed,
                    next.Path,
                    previous.PreviousPath ?? previous.Path
            );

            return next;
        }

        private static StableResourceChange ToStableChange(ResourceChange change)
            => new(
                change.ChangeType,
                change.Path,
                change.PreviousPath
        );

        private static bool CanRead(string path)
        {
            using FileStream stream = File.Open(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete
            );

            return stream.CanRead;
        }

        private void ThrowIfDisposed()
        {
            if (Volatile.Read(ref _disposed) != 0)
                throw new ObjectDisposedException(nameof(ResourceChangeStabilizer));
        }

        private sealed class PendingChange
        {
            public PendingChange(
                ResourceChange          change,
                CancellationTokenSource tokenSource
                )
            {
                Change      = change;
                TokenSource = tokenSource;
            }

            public ResourceChange          Change      { get; }

            public CancellationTokenSource TokenSource { get; }
        }
    }
}
