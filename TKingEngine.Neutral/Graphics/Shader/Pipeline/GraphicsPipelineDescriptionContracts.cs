using System.Security.Cryptography;
using System.Text;

using TKingEngine.Internal.Shader.Stage;

using TKingEngine.Neutral.Graphics.Pipeline;

namespace TKingEngine.Neutral.Graphics.Shader.Pipeline;

public sealed record class GraphicsPipelineContractDescription : GraphicsPipelineDescription
{
    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public string                                         ConfigurationFingerprint { get; }
    public GraphicsProgramReference                       Program                  { get; }
    public PipelineLayoutDescription                      Layout                   { get; }
    public IReadOnlyList<GraphicsShaderModuleDescription> ShaderModules            { get; }
    public GraphicsVertexLayout?                          VertexInput              { get; }
    public GraphicsPrimitiveTopology                      Topology                 { get; }
    public GraphicsRasterizationState                     Rasterization            { get; }
    public GraphicsDepthStencilState                      DepthStencil             { get; }
    public GraphicsMultisampleState                       Multisample              { get; }
    public GraphicsBlendState                             Blend                    { get; }
    public GraphicsAttachmentRequirements?                Attachments              { get; }

    // ════════════════════════════════════════════════════════════════════════════════
    // RESOURCE BINDING DESCRIPTION 1
    // ════════════════════════════════════════════════════════════════════════════════
    public GraphicsPipelineContractDescription(
        GraphicsProgramReference                     program,
        PipelineLayoutDescription                    layout,
        IEnumerable<GraphicsShaderModuleDescription> shaderModules,
        GraphicsVertexLayout?                        vertexInput   = null,
        GraphicsPrimitiveTopology                    topology      = GraphicsPrimitiveTopology.TriangleList,
        GraphicsRasterizationState?                  rasterization = null,
        GraphicsDepthStencilState?                   depthStencil  = null,
        GraphicsMultisampleState?                    multisample   = null,
        GraphicsBlendState?                          blend         = null,
        GraphicsAttachmentRequirements?              attachments   = null
        )
    {
        if (!program.IsValid)
            throw new ArgumentException("The graphics program reference is invalid.", nameof(program)
            );

        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(shaderModules);

        GraphicsShaderModuleDescription[] modules = shaderModules.ToArray();

        if (modules.GroupBy(static module => module.Stage).Any(static group => group.Count() > 1))
            throw new ArgumentException("A graphics pipeline cannot contain duplicate shader stages.", nameof(shaderModules)
            );

        if (modules.Any(static module => module.Stage == ShaderStage.Compute))
            throw new ArgumentException("A graphics pipeline cannot contain a compute shader module.", nameof(shaderModules)
            );

        if (multisample is not null && !multisample.IsValid)
            throw new ArgumentException("The multisample state is invalid.", nameof(multisample)
            );

        if (attachments is not null && !attachments.IsValid)
            throw new ArgumentException("The attachment requirements are invalid.", nameof(attachments)
            );

        Program                  = program;
        Layout                   = layout;
        ShaderModules            = modules.OrderBy(static module => module.Stage).ToArray();
        VertexInput              = vertexInput;
        Topology                 = topology;
        Rasterization            = rasterization ?? new GraphicsRasterizationState();
        DepthStencil             = depthStencil  ?? new GraphicsDepthStencilState();
        Multisample              = multisample   ?? new GraphicsMultisampleState();
        Blend                    = blend         ?? new GraphicsBlendState(Array.Empty<GraphicsBlendAttachmentState>());
        Attachments              = attachments;
        ConfigurationFingerprint = CalculateFingerprint();
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // CALCULATE FINGERPRINT
    // ════════════════════════════════════════════════════════════════════════════════
    private string CalculateFingerprint()
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(
            stream,
            Encoding.UTF8,
            leaveOpen: true
            ))
        {
            writer.Write(Program.Program.Value);
            writer.Write(Program.CompositionFingerprint);
            writer.Write(Layout.Fingerprint);

            foreach (GraphicsShaderModuleDescription module in ShaderModules)
            {
                writer.Write((int)module.Stage);
                writer.Write(module.Artifact.Value);
                writer.Write(module.Format.Value);
                writer.Write(module.EntryPoint);
            }

            writer.Write((int)Topology);
            writer.Write((int)Rasterization.CullMode);
            writer.Write((int)Rasterization.FrontFace);
            writer.Write((int)Rasterization.PolygonMode);
            writer.Write(DepthStencil.DepthTestEnabled);
            writer.Write(DepthStencil.DepthWriteEnabled);
            writer.Write((int)DepthStencil.DepthCompare);
            writer.Write(DepthStencil.StencilTestEnabled);
            writer.Write(Multisample.SampleCount);
            writer.Write(Multisample.AlphaToCoverageEnabled);
            writer.Write(Blend.Attachments.Count);

            foreach (GraphicsBlendAttachmentState attachment in Blend.Attachments)
            {
                writer.Write(attachment.Enabled);
                writer.Write((int)attachment.SourceColor);
                writer.Write((int)attachment.DestinationColor);
                writer.Write((int)attachment.ColorOperation);
                writer.Write((int)attachment.SourceAlpha);
                writer.Write((int)attachment.DestinationAlpha);
                writer.Write((int)attachment.AlphaOperation);
                writer.Write((int)attachment.WriteMask);
            }

            if (Attachments is not null)
            {
                foreach (string format in Attachments.ColorFormats)
                    writer.Write(format);
                writer.Write(Attachments.DepthFormat ?? string.Empty);
                writer.Write(Attachments.StencilFormat ?? string.Empty);
                writer.Write(Attachments.SampleCount);
            }
        }

        return $"sha256:{Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant()}";
    }
}

// ════════════════════════════════════════════════════════════════════════════════
// COMPUTE PIPELINE DESCRIPTION
// ════════════════════════════════════════════════════════════════════════════════
/// <summary>Backend-neutral compute pipeline description; it contains no graphics-only state.</summary>
public sealed class ComputePipelineDescription
{
    public GraphicsProgramReference        Program                  { get; }
    public PipelineLayoutDescription       Layout                   { get; }
    public GraphicsShaderModuleDescription ShaderModule             { get; }
    public GraphicsWorkgroupRequirements?  Workgroup                { get; }
    public string                          ConfigurationFingerprint { get; }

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

        ConfigurationFingerprint =
            $"sha256:{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            $"{program.Program.Value}\0{program.CompositionFingerprint}\0{layout.Fingerprint}\0{shaderModule.Artifact.Value}\0{shaderModule.EntryPoint}\0{workgroup}"
            )
            )
            ).ToLowerInvariant()}";
    }
}

// ════════════════════════════════════════════════════════════════════════════════
// WORKGROUP REQUIREMENTS
// ════════════════════════════════════════════════════════════════════════════════
public sealed record GraphicsWorkgroupRequirements(
    int? X,
    int? Y,
    int? Z,
    bool IsSpecializationDependent = false
    )
{
    public bool IsValid
        => X is null or > 0
        && Y is null or > 0
        && Z is null or > 0;
}
