using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Neutral.Graphics.Shader.Pipeline;

/// <summary>Backend-neutral compute pipeline description; it contains no graphics-only state.</summary>
public sealed class ComputePipelineDescription
{
    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public GraphicsProgramReference        Program                  { get; }
    public PipelineLayoutDescription       Layout                   { get; }
    public GraphicsShaderModuleDescription ShaderModule             { get; }
    public GraphicsWorkgroupRequirements?  Workgroup                { get; }
    public string                          ConfigurationFingerprint { get; }

    // ════════════════════════════════════════════════════════════════════════════════
    // COMPUTE PIPELINE DESCRIPTION
    // ════════════════════════════════════════════════════════════════════════════════
    public ComputePipelineDescription(
        GraphicsProgramReference        program,
        PipelineLayoutDescription       layout,
        GraphicsShaderModuleDescription shaderModule,
        GraphicsWorkgroupRequirements?  workgroup = null
        )
    {
        if (!program.IsValid)
            throw new ArgumentException("The compute program reference is invalid.", nameof(program)
            );

        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(shaderModule);

        if (shaderModule.Stage != ShaderStage.Compute)
            throw new ArgumentException("The shader module must represent the compute stage.", nameof(shaderModule)
            );

        Program      = program;
        Layout       = layout;
        ShaderModule = shaderModule;
        Workgroup    = workgroup;

        ConfigurationFingerprint = GraphicsContractFingerprint.Compute(
            writer =>
            {
                writer.Write(Program.Program.Value);
                writer.Write(Program.CompositionFingerprint);
                writer.Write(Layout.Fingerprint);
                writer.Write(ShaderModule.Artifact.Value);
                writer.Write(ShaderModule.EntryPoint);
                writer.Write(Workgroup?.ToString() ?? string.Empty);
            }
            );
    }
}
