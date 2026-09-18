using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using TKingEngine.Infrastructure.Configuration.Discovery;

namespace TKingEngine.Infrastructure.Configuration.HotReload
{
    /// <summary>
    /// Coalesces filesystem bursts per file and emits changes after a file is readable.
    /// It never parses, validates, applies, or commits settings.
    /// </summary>
    internal sealed class SettingsChangeStabilizer : IDisposable
    {
        public static readonly TimeSpan DefaultDebounceWindow = TimeSpan.FromMilliseconds(200);
        public static readonly TimeSpan DefaultRetryDelay = TimeSpan.FromMilliseconds(50);
        public const int DefaultMaxAttempts = 3;

        private readonly SettingsRoot root;
        private readonly Action<StableSettingsChange> stabilized;
        private readonly Action<Exception>? failed;
        private readonly TimeSpan debounceWindow;
        private readonly TimeSpan retryDelay;
        private readonly int maxAttempts;
        private readonly Func<string, bool> isAccessible;
        private readonly object sync = new();
        private readonly Dictionary<string, PendingChange> pending = new(StringComparer.OrdinalIgnoreCase);
        private int disposed;

        public SettingsChangeStabilizer(
            SettingsRoot root,
            Action<StableSettingsChange> stabilized,
            TimeSpan? debounceWindow = null,
            TimeSpan? retryDelay = null,
            int maxAttempts = DefaultMaxAttempts,
            Func<string, bool>? isAccessible = null,
            Action<Exception>? failed = null)
        {
            this.root = root ?? throw new ArgumentNullException(nameof(root));
            this.stabilized = stabilized ?? throw new ArgumentNullException(nameof(stabilized));
            this.failed = failed;
            this.debounceWindow = debounceWindow ?? DefaultDebounceWindow;
            this.retryDelay = retryDelay ?? DefaultRetryDelay;

            if (this.debounceWindow < TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(debounceWindow));
            if (this.retryDelay < TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(retryDelay));
            if (maxAttempts <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxAttempts));

            this.maxAttempts = maxAttempts;
            this.isAccessible = isAccessible ?? CanRead;
        }

        public void Observe(SettingsFileChange change)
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
                    pending[key] = current;
                }
                else
                {
                    current.TokenSource.Cancel();
                    current = new PendingChange(
                        Merge(current.Change, change),
                        new CancellationTokenSource());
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

        private async Task StabilizeAsync(string key, PendingChange expected)
        {
            try
            {
                await Task.Delay(debounceWindow, expected.TokenSource.Token)
                    .ConfigureAwait(false);

                for (int attempt = 1; attempt <= maxAttempts; attempt++)
                {
                    expected.TokenSource.Token.ThrowIfCancellationRequested();

                    if (expected.Change.ChangeType == SettingsFileChangeType.Deleted
                        || IsChangeAccessible(expected.Change))
                    {
                        if (TryRemove(key, expected))
                            stabilized(ToStableChange(expected.Change));
                        return;
                    }

                    if (attempt < maxAttempts)
                        await Task.Delay(retryDelay, expected.TokenSource.Token)
                            .ConfigureAwait(false);
                }

                if (TryRemove(key, expected))
                    failed?.Invoke(new IOException(
                        $"Settings file '{expected.Change.Path}' did not stabilize."));
            }
            catch (OperationCanceledException)
            {
                // A newer event or disposal superseded this pending change.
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

        private bool IsChangeAccessible(SettingsFileChange change)
        {
            string path = Path.Combine(root.Path, change.Path);
            try
            {
                return isAccessible(path);
            }
            catch (Exception exception) when (
                exception is IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }

        private bool TryRemove(string key, PendingChange expected)
        {
            lock (sync)
            {
                if (!pending.TryGetValue(key, out PendingChange? current)
                    || !ReferenceEquals(current, expected))
                    return false;

                pending.Remove(key);
                return true;
            }
        }

        private (string Key, PendingChange Pending) FindRenamePredecessor(
            SettingsFileChange change,
            string key)
        {
            if (change.ChangeType == SettingsFileChangeType.Renamed
                && change.PreviousPath is not null)
            {
                foreach ((string existingKey, PendingChange existing) in pending)
                {
                    if (!string.Equals(
                            existing.Change.Path,
                            change.PreviousPath,
                            StringComparison.OrdinalIgnoreCase))
                        continue;

                    existing.TokenSource.Cancel();
                    return (
                        existingKey,
                        new PendingChange(
                            Merge(existing.Change, change),
                            new CancellationTokenSource()));
                }
            }

            return (
                key,
                new PendingChange(change, new CancellationTokenSource()));
        }

        private static string GetKey(SettingsFileChange change)
            => change.PreviousPath ?? change.Path;

        private static SettingsFileChange Merge(
            SettingsFileChange previous,
            SettingsFileChange next)
        {
            if (next.ChangeType == SettingsFileChangeType.Deleted)
                return new SettingsFileChange(
                    SettingsFileChangeType.Deleted,
                    next.Path);

            if (previous.ChangeType == SettingsFileChangeType.Created
                && next.ChangeType is SettingsFileChangeType.Changed
                    or SettingsFileChangeType.Created)
                return new SettingsFileChange(
                    SettingsFileChangeType.Created,
                    next.Path);

            if (previous.ChangeType == SettingsFileChangeType.Renamed
                && next.ChangeType == SettingsFileChangeType.Changed)
                return previous with { Path = next.Path };

            if (next.ChangeType == SettingsFileChangeType.Renamed)
                return new SettingsFileChange(
                    SettingsFileChangeType.Renamed,
                    next.Path,
                    previous.PreviousPath ?? previous.Path);

            return next;
        }

        private static StableSettingsChange ToStableChange(SettingsFileChange change)
            => new(change.ChangeType, change.Path, change.PreviousPath);

        private static bool CanRead(string path)
        {
            using FileStream stream = File.Open(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);
            return stream.CanRead;
        }

        private void ThrowIfDisposed()
        {
            if (Volatile.Read(ref disposed) != 0)
                throw new ObjectDisposedException(nameof(SettingsChangeStabilizer));
        }

        private sealed class PendingChange
        {
            public PendingChange(
                SettingsFileChange change,
                CancellationTokenSource tokenSource)
            {
                Change = change;
                TokenSource = tokenSource;
            }

            public SettingsFileChange Change { get; }

            public CancellationTokenSource TokenSource { get; }
        }
    }
}
