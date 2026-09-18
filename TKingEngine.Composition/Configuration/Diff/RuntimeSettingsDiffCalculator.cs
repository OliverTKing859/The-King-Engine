using System.Collections.Generic;
using TKingEngine.Composition.Configuration.Runtime;

namespace TKingEngine.Composition.Configuration.Diff
{
    /// <summary>Compares typed runtime settings without applying or persisting changes.</summary>
    internal sealed class RuntimeSettingsDiffCalculator
    {
        public SettingsDiff Calculate(RuntimeSettingsSnapshot snapshot)
        {
            ArgumentNullException.ThrowIfNull(snapshot);

            RuntimeSettingsState? previous = snapshot.Previous;
            if (previous is null)
                return new SettingsDiff(
                    hasPrevious: false,
                    System.Array.Empty<SettingsChange>());

            return Calculate(previous, snapshot.Current);
        }

        public SettingsDiff Calculate(
            RuntimeSettingsState previous,
            RuntimeSettingsState current)
        {
            ArgumentNullException.ThrowIfNull(previous);
            ArgumentNullException.ThrowIfNull(current);

            var changes = new List<SettingsChange>();

            AddIfChanged(changes, "Window.Title", previous.Window.Title, current.Window.Title);
            AddIfChanged(changes, "Window.Width", previous.Window.Width, current.Window.Width);
            AddIfChanged(changes, "Window.Height", previous.Window.Height, current.Window.Height);
            AddIfChanged(changes, "Window.Resizable", previous.Window.Resizable, current.Window.Resizable);
            AddIfChanged(changes, "Window.Mode", previous.Window.Mode, current.Window.Mode);
            AddIfChanged(changes, "Graphics.VSync", previous.Graphics.VSync, current.Graphics.VSync);

            return new SettingsDiff(hasPrevious: true, changes);
        }

        private static void AddIfChanged<T>(
            ICollection<SettingsChange> changes,
            string path,
            T previous,
            T current)
        {
            if (!EqualityComparer<T>.Default.Equals(previous, current))
                changes.Add(new SettingsChange(path, previous, current));
        }
    }
}
