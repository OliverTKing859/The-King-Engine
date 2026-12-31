using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Source.Diagnostics;

namespace TKingEngine.Internal.Shader.Source.Resolution;

/// <summary>Outcome of resolving a single shader source reference.</summary>
public sealed class ShaderSourceResolution
{
    public bool Succeeded { get; }

    public IShaderSourceAsset? Asset { get; }

    public IShaderSourceUnit? Unit { get; }

    public IReadOnlyList<ShaderSourceDiagnostic> Diagnostics { get; }

    private ShaderSourceResolution(
        bool                                  succeeded,
        IShaderSourceAsset?                   asset,
        IShaderSourceUnit?                    unit,
        IReadOnlyList<ShaderSourceDiagnostic> diagnostics
        )
    {
        Succeeded   = succeeded;
        Asset       = asset;
        Unit        = unit;
        Diagnostics = diagnostics;
    }

    public static ShaderSourceResolution Success(
        IShaderSourceAsset asset,
        IShaderSourceUnit  unit
        )
        => new(true, asset, unit, Array.Empty<ShaderSourceDiagnostic>());

    public static ShaderSourceResolution Failure(
        IEnumerable<ShaderSourceDiagnostic> diagnostics
        )
    {
        ShaderSourceDiagnostic[] values = diagnostics.ToArray();

        return new(false, null, null, values);
    }
}