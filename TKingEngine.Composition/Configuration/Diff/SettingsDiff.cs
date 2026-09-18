using System.Collections.Generic;

namespace TKingEngine.Composition.Configuration.Diff
{
    /// <summary>Result of comparing two valid runtime settings states.</summary>
    internal sealed class SettingsDiff
    {
        public SettingsDiff(
            bool hasPrevious,
            IReadOnlyList<SettingsChange> changes)
        {
            HasPrevious = hasPrevious;
            Changes = changes;
        }

        public bool HasPrevious { get; }

        public IReadOnlyList<SettingsChange> Changes { get; }

        public bool HasChanges => Changes.Count != 0;
    }
}
