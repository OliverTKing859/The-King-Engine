using TKingEngine.API.Module.Shader;

namespace TKingEngine.Modules.Material.Facade
{
    /// <summary>
    ///     Adapts a registered shader program and its owner module to the shader contract.
    /// </summary>
    internal sealed class ProgramShaderAdapter(IShaderProgram program, IShader owner) : IShader
    {
        public string Path => program.Stages.TryGetValue(ShaderStageKind.Vertex, out ShaderStageSource? source)
            ? source.Path : string.Empty;

        public string EntryPoint => program.Stages.TryGetValue(ShaderStageKind.Vertex, out ShaderStageSource? source)
            ? source.EntryPoint : "main";

        public ShaderRegistrationResult<IShaderProgram> RegisterGraphicsProgram(GraphicsShaderProgramDefinition definition)
            => owner.RegisterGraphicsProgram(definition);

        public ShaderRegistrationResult<IShaderProgram> RegisterComputeProgram(ComputeShaderProgramDefinition definition)
            => owner.RegisterComputeProgram(definition);

        public bool TryGetProgram(ShaderProgramId id, out IShaderProgram result)
            => owner.TryGetProgram(id, out result);

        public ShaderRegistrationResult<IShaderProgramVariant> RegisterVariant(ShaderProgramVariantDefinition definition)
            => owner.RegisterVariant(definition);

        public bool TryGetVariant(ShaderProgramVariantId id, out IShaderProgramVariant result)
            => owner.TryGetVariant(id, out result);

        public ShaderDiagnostics GetDiagnostics(ShaderResourceId resource)
            => owner.GetDiagnostics(resource);
    }
}