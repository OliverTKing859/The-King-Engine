namespace TKingEngine.Internal.Shader.Domain;

/// <summary>
///     Optimization level applied by the shader compiler.
/// </summary>
/// <remarks>
///     Engine-internal compilation option; the public API configuration exposes its own
///     optimization contract separately.
/// </remarks>
public enum ShaderCompilationOptimizationLevel
{
    None,
    Size,
    Performance
}

/// <summary>
///     Compiler-neutral compilation options carried by a shader request.
/// </summary>
/// <remarks>
///     Compiler-specific option translation remains the responsibility of the compiler wrapper.
/// </remarks>
public sealed class ShaderCompilationOptions
{

    public ShaderCompilationOptimizationLevel Optimization { get; }

    public bool GenerateDebugInfo { get; }

    public bool WarningsAsErrors { get; }

    public IReadOnlyDictionary<string, string> Defines { get; }
    public ShaderCompilationOptions(
        ShaderCompilationOptimizationLevel   optimization = ShaderCompilationOptimizationLevel.None,
        bool                                 generateDebugInfo = false,
        bool                                 warningsAsErrors = false,
        IReadOnlyDictionary<string, string>? defines = null
        )
    {
        Optimization      = optimization;
        GenerateDebugInfo = generateDebugInfo;
        WarningsAsErrors  = warningsAsErrors;
        Defines           = new System.Collections.ObjectModel.ReadOnlyDictionary<string, string>(
            new Dictionary<string, string>(
                defines ?? new Dictionary<string, string>(),
                StringComparer.Ordinal
                )
            );
    }
}
