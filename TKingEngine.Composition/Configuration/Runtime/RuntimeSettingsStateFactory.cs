using TKingEngine.Composition.Configuration.Validation;

namespace TKingEngine.Composition.Configuration.Runtime
{
    /// <summary>Creates runtime state only from a validated settings candidate.</summary>
    internal static class RuntimeSettingsStateFactory
    {
        public static RuntimeSettingsState Create(
            ValidatedEngineSettings validatedSettings)
        {
            ArgumentNullException.ThrowIfNull(validatedSettings);

            return RuntimeSettingsState.FromValidated(validatedSettings);
        }
    }
}
