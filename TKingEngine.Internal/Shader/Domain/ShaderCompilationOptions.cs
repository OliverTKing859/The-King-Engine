namespace TKingEngine.Internal.Shader.Domain;

public enum ShaderOptimizationLevel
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
    public ShaderCompilationOptions(
        ShaderOptimizationLevel optimization = ShaderOptimizationLevel.None,
        bool generateDebugInfo = false,
        bool warningsAsErrors = false,
        IReadOnlyDictionary<string, string>? defines = null)
    {
        Optimization = optimization;
        GenerateDebugInfo = generateDebugInfo;
        WarningsAsErrors = warningsAsErrors;
        Defines = new System.Collections.ObjectModel.ReadOnlyDictionary<string, string>(
            new Dictionary<string, string>(
                defines ?? new Dictionary<string, string>(),
                StringComparer.Ordinal));
    }

    public ShaderOptimizationLevel Optimization { get; }

    public bool GenerateDebugInfo { get; }

    public bool WarningsAsErrors { get; }

    public IReadOnlyDictionary<string, string> Defines { get; }
}
