using TKingEngine.Composition.Configuration.Mapping;

namespace TKingEngine.Composition.Configuration.Validation
{
    /// <summary>Typed engine settings that passed all configured validation rules.</summary>
    internal sealed record ValidatedEngineSettings(MappedEngineSettings Value);
}
