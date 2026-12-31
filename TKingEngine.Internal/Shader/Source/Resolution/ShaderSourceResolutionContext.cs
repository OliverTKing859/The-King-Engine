using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Source.References;

namespace TKingEngine.Internal.Shader.Source.Resolution;

/// <summary>Context in which a shader source reference is resolved.</summary>
public sealed record ShaderSourceResolutionContext(
    ShaderSourceAssetId       ParentAsset,
    string                    ParentLogicalPath,
    string?                   ParentProvenance,
    ShaderSourceReferenceKind ReferenceKind
    );