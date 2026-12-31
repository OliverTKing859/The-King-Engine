namespace TKingEngine.Internal.Shader.Domain;

/// <summary>
///     Logical association between a shader program and a future pipeline configuration.
/// </summary>
/// <remarks>
///     This is not a GPU object and intentionally contains no backend or native API state.
/// </remarks>
public interface IShaderPipeline
{
    ShaderPipelineId Id { get; }

    ShaderProgramDomainId Program { get; }

    string? Label { get; }
}

public sealed class ShaderPipeline : IShaderPipeline
{
    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderPipelineId Id { get; }

    public ShaderProgramDomainId Program { get; }

    public string? Label { get; }

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderPipeline(
        ShaderPipelineId      id,
        ShaderProgramDomainId program,
        string?               label = null
        )
    {
        if (!id.IsValid)
            throw new ArgumentException(
                "The pipeline identity is invalid.",
                nameof(id)
                );

        if (!program.IsValid)
            throw new ArgumentException(
                "The program identity is invalid.",
                nameof(program)
                );

        Id      = id;
        Program = program;
        Label   = string.IsNullOrWhiteSpace(label) ? null : label;
    }
}
