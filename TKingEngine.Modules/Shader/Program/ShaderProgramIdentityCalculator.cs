using System.Security.Cryptography;
using System.Text;

using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Modules.Shader.Program;

internal static class ShaderProgramIdentityCalculator
{
    public static string Calculate(
        ShaderProgramExecutionKind                               kind,
        IEnumerable<KeyValuePair<ShaderStage, ShaderArtifactId>> artifacts
        )
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(
            stream,
            Encoding.UTF8,
            leaveOpen: true
            ))
        {
            writer.Write((int)kind);
            KeyValuePair<ShaderStage, ShaderArtifactId>[] ordered = artifacts
                .OrderBy(pair => pair.Key)
                .ToArray();
            writer.Write(ordered.Length);
            foreach ((ShaderStage stage, ShaderArtifactId artifact) in ordered)
            {
                writer.Write((int)stage);
                writer.Write(artifact.Value);
            }
        }

        return $"sha256:{Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant()}";
    }
}
