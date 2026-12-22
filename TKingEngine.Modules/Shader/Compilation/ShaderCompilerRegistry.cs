using TKingEngine.Internal.Shader.Compiler;

namespace TKingEngine.Modules.Shader.Compilation;

internal interface IShaderCompilerRegistry
{
    IReadOnlyList<IShaderCompiler> Compilers { get; }

    void Register(IShaderCompiler compiler);
}

internal sealed class ShaderCompilerRegistry : IShaderCompilerRegistry
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly List<IShaderCompiler> _compilers = new();

    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public IReadOnlyList<IShaderCompiler> Compilers => _compilers;

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderCompilerRegistry(IEnumerable<IShaderCompiler>? compilers = null)
    {
        if (compilers is null)
            return;

        foreach (IShaderCompiler compiler in compilers)
            Register(compiler);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // REGISTRATION
    // ════════════════════════════════════════════════════════════════════════════════
    public void Register(IShaderCompiler compiler)
    {
        ArgumentNullException.ThrowIfNull(compiler);

        string compilerId = compiler.Descriptor.Identity.Id.Value;
        if (_compilers.Any(existing => string.Equals(
                existing.Descriptor.Identity.Id.Value,
                compilerId,
                StringComparison.OrdinalIgnoreCase
        )))
        {
            throw new InvalidOperationException(
                $"A shader compiler with identity '{compilerId}' is already registered."
            );
        }

        _compilers.Add(compiler);
    }
}
