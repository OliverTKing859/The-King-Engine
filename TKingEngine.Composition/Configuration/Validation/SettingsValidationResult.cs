using System.Collections.Generic;
using System.Linq;
using TKingEngine.Composition.Configuration.Mapping;

namespace TKingEngine.Composition.Configuration.Validation
{
    /// <summary>Complete result of validating one typed settings candidate.</summary>
    internal sealed class SettingsValidationResult
    {
        private SettingsValidationResult(
            ValidatedEngineSettings? validatedSettings,
            IReadOnlyList<SettingsValidationError> errors)
        {
            ValidatedSettings = validatedSettings;
            Errors = errors;
        }

        public bool IsValid => ValidatedSettings is not null;

        public ValidatedEngineSettings? ValidatedSettings { get; }

        public IReadOnlyList<SettingsValidationError> Errors { get; }

        public static SettingsValidationResult Valid(MappedEngineSettings settings)
            => new(
                new ValidatedEngineSettings(settings),
                System.Array.Empty<SettingsValidationError>());

        public static SettingsValidationResult Invalid(
            IEnumerable<SettingsValidationError> errors)
        {
            ArgumentNullException.ThrowIfNull(errors);
            var materialized = errors.ToArray();

            if (materialized.Length == 0)
                throw new ArgumentException(
                    "An invalid validation result requires at least one error.",
                    nameof(errors));

            return new(null, materialized);
        }
    }
}
