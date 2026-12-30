using Xunit;

using TKingEngine.API.Module.Shader;

using TKingEngine.Modules.Shader.Facade.View.Runtime;
using TKingEngine.Modules.Shader.Facade.View.Variant;

namespace TKingEngine.Tests.Modules.Shader.Public;

public sealed class ShaderPublicApiTests
{
    [Fact]
    public void GraphicsProgramDefinition_IsExplicitAndBackendNeutral()
    {
        var definition = new GraphicsShaderProgramDefinition(
            new ShaderProgramId("game:cube"),
            new ShaderStageSource("shaders/cube.vert"),
            new ShaderStageSource("shaders/cube.frag")
            );

        IShaderProgram program = new ShaderProgramView(
            definition.Id,
            ShaderProgramKind.Graphics,
            "Cube",
            new Dictionary<ShaderStageKind, ShaderStageSource>
            {
                [ShaderStageKind.Vertex] = definition.Vertex,
                [ShaderStageKind.Fragment] = definition.Fragment
            }
            );

        Assert.Equal("game:cube", program.Id.Value);
        Assert.Equal("shaders/cube.vert", program.Stages[ShaderStageKind.Vertex].Path);
        Assert.Equal("shaders/cube.frag", program.Stages[ShaderStageKind.Fragment].Path);
        Assert.DoesNotContain(program.GetType().Assembly.GetReferencedAssemblies(),
            assembly => assembly.Name is "Silk.NET.Vulkan" or "Silk.NET.Shaderc"
        );
    }

    [Fact]
    public void Variant_IsOwnedByProgramAndConfigurationIsDeterministic()
    {
        IShaderProgram program = new ShaderProgramView(
            new ShaderProgramId("game:cube"),
            ShaderProgramKind.Graphics,
            null,
            new Dictionary<ShaderStageKind, ShaderStageSource>()
            );
        var configuration = new ShaderVariantConfiguration(
            new Dictionary<string, string> { ["USE_ALBEDO"] = "1" }
            );
        IShaderProgramVariant variant = new ShaderProgramVariantView(
            program,
            new ShaderProgramVariantId("game:cube:textured"),
            configuration,
            "Textured"
            );

        Assert.Same(program, variant.Program);
        Assert.Equal("1", variant.Configuration.Values["USE_ALBEDO"]);
        Assert.NotEqual(program.Id.Value, variant.Id.Value);
    }
}
