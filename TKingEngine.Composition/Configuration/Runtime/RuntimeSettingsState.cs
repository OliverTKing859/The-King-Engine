using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Window.Config;
using TKingEngine.Composition.Configuration.Validation;

namespace TKingEngine.Composition.Configuration.Runtime
{
    /// <summary>
    /// Immutable, per-runtime settings snapshot used after mapping and validation.
    /// </summary>
    internal sealed record RuntimeSettingsState
    {
        private RuntimeSettingsState(WindowConfig window, GraphicsConfig graphics)
        {
            Window = window;
            Graphics = graphics;
        }

        public WindowConfig Window { get; }

        public GraphicsConfig Graphics { get; }

        internal RuntimeSettingsState WithWindow(WindowConfig window)
        {
            ArgumentNullException.ThrowIfNull(window);
            return new RuntimeSettingsState(window, Graphics);
        }

        internal static RuntimeSettingsState FromValidated(
            ValidatedEngineSettings validatedSettings)
        {
            ArgumentNullException.ThrowIfNull(validatedSettings);

            return new RuntimeSettingsState(
                validatedSettings.Value.Window,
                validatedSettings.Value.Graphics);
        }
    }
}
