using System;

namespace TKingEngine.Composition.Configuration.Validation
{
    /// <summary>Describes one failed typed-settings validation rule.</summary>
    internal sealed record SettingsValidationError(
        string? FilePath,
        string Section,
        string Key,
        object? Value,
        string Rule,
        string Reason);
}
