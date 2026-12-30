namespace TKingEngine.API.Module.Shader;

public sealed record ShaderCompilationConfiguration(
    ShaderOptimizationLevel              Optimization = ShaderOptimizationLevel.None,
    bool                                 GenerateDebugInfo = false,
    bool                                 WarningsAsErrors = false,
    IReadOnlyDictionary<string, string>? Defines = null
    );
