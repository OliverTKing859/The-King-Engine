using System.Threading;

namespace TKingEngine.Composition.Configuration.Runtime
{
    /// <summary>
    /// Owns the previous and current immutable runtime settings snapshots.
    /// </summary>
    internal sealed class RuntimeSettingsSnapshot
    {
        private SnapshotValues values;

        private RuntimeSettingsSnapshot(RuntimeSettingsState current)
        {
            values = new SnapshotValues(null, current);
        }

        public RuntimeSettingsState? Previous
            => Volatile.Read(ref values).Previous;

        public RuntimeSettingsState Current
            => Volatile.Read(ref values).Current;

        public static RuntimeSettingsSnapshot CreateInitial(
            RuntimeSettingsState current)
        {
            ArgumentNullException.ThrowIfNull(current);
            return new RuntimeSettingsSnapshot(current);
        }

        /// <summary>
        /// Commits one complete candidate as the new current state.
        /// </summary>
        public void Commit(RuntimeSettingsState candidate)
        {
            ArgumentNullException.ThrowIfNull(candidate);

            SnapshotValues previous = Volatile.Read(ref values);
            Interlocked.Exchange(
                ref values,
                new SnapshotValues(previous.Current, candidate));
        }

        private sealed record SnapshotValues(
            RuntimeSettingsState? Previous,
            RuntimeSettingsState Current);
    }
}
