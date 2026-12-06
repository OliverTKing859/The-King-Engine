namespace TKingEngine.API.Module.Shader;

/// <summary>Central public entry point for shader asset, program and variant workflows.</summary>
public interface IShader
    : IShaderAsset,
      IShaderProgramRegistration,
      IShaderProgramQuery,
      IShaderVariantRegistration,
      IShaderVariantQuery,
      IShaderDiagnostics
{
}
