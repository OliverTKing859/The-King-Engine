using TKingEngine.API.Module.Shader;
using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Modules.Shader.Asset;
using TKingEngine.Internal.Mesh.Data;
using TKingEngine.Internal.Texture.Data;
using TKingEngine.Internal.Shader.Binary;
using TKingEngine.Modules.Graphics.Contracts;
using ShaderStage = TKingEngine.Internal.Shader.Stage.ShaderStage;

namespace TKingEngine.Modules.Shader.Registry
{
    internal interface IShaderRegistry : IShaderBinarySource
    {
        bool TryGetAsset(string assetPath, out IShader shader);
        void Register(string assetPath, ShaderData shaderAsset, CompiledShaderArtifact shaderBinary);
        void Publish(ShaderArtifact artifact);
        void PublishCompiled(CompiledShaderArtifact artifact);
        bool TryGet(ShaderArtifactId id, out ShaderArtifact artifact);
        IReadOnlyList<ShaderArtifactId> FindBySource(ShaderSourceAssetId sourceAsset);
        IReadOnlyList<ShaderArtifactId> FindByStage(ShaderStage stage);
        IReadOnlyList<ShaderArtifactId> FindBySourceAndStage(ShaderSourceAssetId sourceAsset, ShaderStage stage);
        IReadOnlyList<ShaderArtifactId> FindBySourceUnitAndStage(ShaderSourceUnitId sourceUnit, ShaderStage stage);
        IReadOnlyList<ShaderArtifactId> FindByStageAndEntryPoint(ShaderStage stage, string entryPoint);
        IReadOnlyList<ShaderArtifactId> FindByTarget(ShaderCompilationTarget target);
        void Clear();
    }
}
