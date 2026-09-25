namespace TKingEngine.Core.HotReload
{
    /// <summary>
    /// Coalesces filesystem bursts per resource and emits changes after a resource is readable.
    /// It never parses, validates, applies, or commits settings.
    /// </summary>
    internal sealed class ResourceChangeStabilizer : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        public static readonly TimeSpan DefaultDebounceWindow = TimeSpan.FromMilliseconds(200);
        public static readonly TimeSpan DefaultRetryDelay     = TimeSpan.FromMilliseconds(50);
        public const  int               DefaultMaxAttempts    = 3;

        private readonly string rootPath;

        private readonly Action<StableResourceChange> stabilized;
        private readonly Action<Exception>?           failed;

        private readonly TimeSpan debounceWindow;
        private readonly TimeSpan retryDelay;

        private readonly int maxAttempts;

        private readonly Func<string, bool> isAccessible;

        private readonly object sync = new();
        private readonly Dictionary<string, PendingChange> pending = new(StringComparer.OrdinalIgnoreCase);

        private int disposed;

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

            this.rootPath       = Path.GetFullPath(rootPath);

            this.stabilized     = stabilized     ?? throw new ArgumentNullException(nameof(stabilized));
            this.failed         = failed;
            this.debounceWindow = debounceWindow ?? DefaultDebounceWindow;
            this.retryDelay     = retryDelay     ?? DefaultRetryDelay;

            if (this.debounceWindow < TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(debounceWindow));

            if (this.retryDelay < TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(retryDelay));

            if (maxAttempts <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxAttempts));

            this.maxAttempts  = maxAttempts;
            this.isAccessible = isAccessible ?? CanRead;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        public void Observe(ResourceChange change)
        {
            ArgumentNullException.ThrowIfNull(change);

            PendingChange current;
            lock (sync)
            {
                ThrowIfDisposed();

                string key = GetKey(change);
                if (!pending.TryGetValue(key, out current!))
                {
                    (key, current) = FindRenamePredecessor(change, key);
                    pending[key]   = current;
                }
                else
                {
                    current.TokenSource.Cancel();

                    current = new PendingChange(
                        Merge(current.Change, change),
                        new CancellationTokenSource()
                    );

                    pending[key] = current;
                }
            }

            _ = StabilizeAsync(GetKey(current.Change), current);
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref disposed, 1) != 0)
                return;

            lock (sync)
            {
                foreach (PendingChange change in pending.Values)
                    change.TokenSource.Cancel();

                pending.Clear();
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPERS
        // ════════════════════════════════════════════════════════════════════════════════
        private async Task StabilizeAsync(string key, PendingChange expected)
        {
            try
            {
                await Task.Delay(debounceWindow, expected.TokenSource.Token).ConfigureAwait(false);

                for (int attempt = 1; attempt <= maxAttempts; attempt++)
                {
                    expected.TokenSource.Token.ThrowIfCancellationRequested();

                    if (expected.Change.ChangeType == ResourceChangeType.Deleted || IsChangeAccessible(expected.Change))
                    {
                        if (TryRemove(key, expected))
                            stabilized(ToStableChange(expected.Change));

                        return;
                    }

                    if (attempt < maxAttempts)
                        await Task.Delay(retryDelay, expected.TokenSource.Token).ConfigureAwait(false);
                }

                if (TryRemove(key, expected))
                    failed?.Invoke(new IOException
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
                    failed?.Invoke(exception);
            }
            finally
            {
                expected.TokenSource.Dispose();
            }
        }

        private bool IsChangeAccessible(ResourceChange change)
        {
            string path = Path.Combine(rootPath, change.Path);
            try
            {
                return isAccessible(path);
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
            lock (sync)
            {
                if (!pending.TryGetValue(key, out PendingChange? current) || !ReferenceEquals(current, expected))
                    return false;

                pending.Remove(key);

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
                foreach ((string existingKey, PendingChange existing) in pending)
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
            if (Volatile.Read(ref disposed) != 0)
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
