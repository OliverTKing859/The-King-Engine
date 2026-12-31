using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Source.Dependencies;
using TKingEngine.Internal.Shader.Source.Diagnostics;

namespace TKingEngine.Internal.Shader.Source.Results;

/// <summary>Complete outcome of processing a shader source root.</summary>
public interface IShaderSourceProcessingResult
{
    IShaderSourceAsset RootAsset { get; }

    IShaderSourceUnit RawRootSource { get; }

    IShaderSourceUnit ProcessedRootSource { get; }

    IShaderDependencyGraph Dependencies { get; }

    IReadOnlyList<ShaderSourceDiagnostic> Diagnostics { get; }

    IReadOnlyDictionary<string, string> Metadata { get; }

    bool Succeeded { get; }
}