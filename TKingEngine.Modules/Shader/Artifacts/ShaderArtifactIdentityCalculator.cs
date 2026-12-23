using System.Security.Cryptography;
using System.Text;

using TKingEngine.Internal.Shader.Compiler;
using TKingEngine.Internal.Shader.Domain;

namespace TKingEngine.Modules.Shader.Artifacts;

internal static class ShaderArtifactIdentityCalculator
{
    // ════════════════════════════════════════════════════════════════════════════════
    // IDENTITY CALCULATION
    // ════════════════════════════════════════════════════════════════════════════════
    public static string Calculate(
        IShaderCompilationRequest request,
        ShaderCompilerIdentity    compiler,
        string                    outputFormat
        )
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(compiler);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputFormat);

        using var stream = new MemoryStream();
        using (
            var writer = new BinaryWriter(
                stream,
                Encoding.UTF8,
                leaveOpen: true
                )
            )
        {
            Write(writer, request.SourceUnit?.Content ?? string.Empty);
            Write(writer, request.SourceUnit?.Language ?? string.Empty);
            Write(writer, request.SourceUnit?.LanguageVersion);
            Write(writer, request.EntryPoint);
            Write(writer, request.Target.Api);
            Write(writer, request.Target.Format);
            Write(writer, request.Target.Profile);

            writer.Write((int)request.Stage);
            writer.Write((int)request.Options.Optimization);
            writer.Write(request.Options.GenerateDebugInfo);
            writer.Write(request.Options.WarningsAsErrors);

            writer.Write(request.Options.Defines.Count);
            foreach ((string key, string value) in request.Options.Defines.OrderBy(pair => pair.Key, StringComparer.Ordinal))
            {
                Write(writer, key);
                Write(writer, value);
            }

            Write(writer, request.Variant?.Value);
            Write(writer, request.VariantConfiguration?.Fingerprint);
            Write(writer, compiler.Id.Value);
            Write(writer, compiler.Technology);
            Write(writer, compiler.WrapperVersion);
            Write(writer, compiler.NativeVersion);
            Write(writer, compiler.BuildInformation);
            Write(writer, outputFormat);
        }

        return $"sha256:{Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant()}";
    }

    public static string Fingerprint(string content)
        => $"sha256:{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content))).ToLowerInvariant()}";

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPER METHODS
    // ════════════════════════════════════════════════════════════════════════════════
    private static void Write(BinaryWriter writer, string? value)
    {
        writer.Write(value is not null);
        if (value is not null)
            writer.Write(value);
    }
}
