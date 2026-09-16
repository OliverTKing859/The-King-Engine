namespace TKingEngine.Internal.Window.Settings
{
    /// <summary>Internal boundary for applying supported settings to a live window.</summary>
    internal interface IWindowSettingsApplier
    {
        void Apply(WindowSettings settings);
    }
}
