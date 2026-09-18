using System.Collections.Generic;
using TKingEngine.Composition.Configuration.Mapping;

namespace TKingEngine.Composition.Configuration.Validation
{
    /// <summary>Validates typed engine settings without changing runtime objects.</summary>
    internal sealed class EngineSettingsValidator
    {
        public SettingsValidationResult Validate(
            MappedEngineSettings settings,
            string? filePath = null)
        {
            ArgumentNullException.ThrowIfNull(settings);

            var errors = new List<SettingsValidationError>();

            if (settings.Window.Width <= 0)
            {
                errors.Add(new SettingsValidationError(
                    filePath,
                    "Window",
                    "Width",
                    settings.Window.Width,
                    "Width > 0",
                    "Window width must be greater than zero."));
            }

            if (settings.Window.Height <= 0)
            {
                errors.Add(new SettingsValidationError(
                    filePath,
                    "Window",
                    "Height",
                    settings.Window.Height,
                    "Height > 0",
                    "Window height must be greater than zero."));
            }

            return errors.Count == 0
                ? SettingsValidationResult.Valid(settings)
                : SettingsValidationResult.Invalid(errors);
        }
    }
}
