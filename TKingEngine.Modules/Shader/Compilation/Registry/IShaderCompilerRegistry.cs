using TKingEngine.Internal.Shader.Compiler;

namespace TKingEngine.Modules.Shader.Compilation.Registry
{
    internal interface IShaderCompilerRegistry
    {
        IReadOnlyList<IShaderCompiler> Compilers { get; }

        void Register(IShaderCompiler compiler);
    }
}
