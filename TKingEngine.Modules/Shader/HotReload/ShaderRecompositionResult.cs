using TKingEngine.Internal.Shader.Domain;

namespace TKingEngine.Modules.Shader.HotReload
{
    /// <summary>Outcome of a shader recomposition attempt: programs and variants or a failure.</summary>
    internal sealed record ShaderRecompositionResult(
        bool                                                                                      Succeeded,
        IReadOnlyDictionary<ShaderProgramDomainId, IShaderProgramDefinition>                      Programs,
        IReadOnlyDictionary<ShaderProgramVariantDomainId, ShaderProgramVariantArtifactDefinition> Variants
        )
    {
        public static ShaderRecompositionResult Empty { get; } =
            new(true,
                new Dictionary<ShaderProgramDomainId, IShaderProgramDefinition>(),
                new Dictionary<ShaderProgramVariantDomainId, ShaderProgramVariantArtifactDefinition>()
            );

        public static ShaderRecompositionResult Failure { get; } =
            new(false,
                new Dictionary<ShaderProgramDomainId, IShaderProgramDefinition>(),
                new Dictionary<ShaderProgramVariantDomainId, ShaderProgramVariantArtifactDefinition>()
            );
    }
}
