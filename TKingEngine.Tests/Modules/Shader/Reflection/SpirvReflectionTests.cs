using System.Buffers.Binary;

using Xunit;

using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Reflection.EntryPoints;
using TKingEngine.Internal.Shader.Reflection.Results;
using TKingEngine.Internal.Shader.Stage;

using TKingEngine.Infrastructure.ShaderCompiler.Reflection;

namespace TKingEngine.Tests.Modules.Shader.Reflection;

public sealed class SpirvReflectionTests
{
    [Fact]
    public void ReflectsEntryPointInterfacesFromMinimalSpirvModule()
    {
        ShaderArtifact artifact = new(
            new ShaderArtifactId("artifact:reflection"),
            null,
            ShaderStage.Vertex,
            "main",
            new ShaderArtifactFormat("SPIR-V"),
            ToBytes(CreateMinimalVertexModule())
            );

        var reflector = new SpirvShaderReflector();
        ShaderReflectionResult result = reflector.Reflect(artifact);

        Assert.True(
            result.Status == ShaderReflectionStatus.Succeeded,
            string.Join(" | ", result.Diagnostics.Select(diagnostic => diagnostic.Code + ":" + diagnostic.Message))
            );
        ShaderEntryPointReflection entry = Assert.Single(result.EntryPoints);
        Assert.Equal("v", entry.Name);
        Assert.Equal(ShaderStage.Vertex, entry.Stage);
        Assert.Contains(entry.Inputs, value => value.Location == 0);
        Assert.Contains(entry.Outputs, value => value.Location == 0);
    }

    [Fact]
    public void RejectsInvalidSpirvHeader()
    {
        ShaderArtifact artifact = new(
            new ShaderArtifactId("artifact:invalid-reflection"),
            null,
            ShaderStage.Vertex,
            "main",
            new ShaderArtifactFormat("SPIR-V"),
            new byte[] { 0, 0, 0, 0 }
            );

        ShaderReflectionResult result = new SpirvShaderReflector().Reflect(artifact);

        Assert.Equal(ShaderReflectionStatus.Invalid, result.Status);
        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Code == "InvalidModuleSize");
    }

    private static uint[] CreateMinimalVertexModule()
    {
        var words = new List<uint>
        {
            0x07230203, 0x00010000, 0, 64, 0,
            Instruction(3, 14), 0, 1,
            Instruction(2, 19), 1,
            Instruction(3, 33), 2, 1,
            Instruction(3, 22), 3, 32,
            Instruction(4, 23), 4, 3, 4,
            Instruction(4, 32), 5, 1, 4,
            Instruction(4, 59), 5, 30, 1,
            Instruction(4, 32), 6, 3, 4,
            Instruction(4, 59), 6, 31, 3,
            Instruction(4, 71), 30, 30, 0,
            Instruction(4, 71), 31, 30, 0,
            Instruction(3, 5), 30, EncodeString("input"),
            Instruction(3, 5), 31, EncodeString("output"),
            Instruction(6, 15), 0, 20, EncodeString("v"), 30, 31
        };

        return words.ToArray();
    }

    private static uint Instruction(int wordCount, int opcode)
        => (uint)((wordCount << 16) | opcode);

    private static uint EncodeString(string value)
    {
        byte[] bytes = System.Text.Encoding.UTF8.GetBytes(value + "\0");
        uint word = 0;
        for (int index = 0; index < bytes.Length; index++)
            word |= (uint)bytes[index] << (index * 8);

        return word;
    }

    private static byte[] ToBytes(IEnumerable<uint> words)
    {
        uint[] values = words.ToArray();
        byte[] bytes = new byte[values.Length * 4];
        for (int index = 0; index < values.Length; index++)
            BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(index * 4, 4), values[index]);

        return bytes;
    }
}
