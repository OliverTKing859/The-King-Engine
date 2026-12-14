using TKingEngine.API.Module.Block;
using TKingEngine.API.Module.Material;
using TKingEngine.API.Module.Model;
using TKingEngine.API.Module.Texture;

namespace TKingEngine.API.Resources;

/// <summary>A content registration session. Finalize it before using runtime block IDs.</summary>
public interface IContentRegistry
{
    IReadOnlyBlockRegistry Blocks { get; }
    IReadOnlyResourceRegistry<MaterialDefinition> Materials { get; }
    IReadOnlyResourceRegistry<ModelDefinition> Models { get; }
    IReadOnlyResourceRegistry<TextureDefinition> Textures { get; }
    RegistrationResult RegisterBlockJson(string json, ResourceProvenance provenance);
    RegistrationResult RegisterMaterialJson(string json, ResourceProvenance provenance);
    RegistrationResult RegisterModelJson(string json, ResourceProvenance provenance);
    RegistrationResult RegisterTextureJson(string json, ResourceProvenance provenance);
    RegistrationResult Finalize(ResourceId airId);
    bool TryGetResolvedModel(ResourceId id, out ResolvedModel model);
    /// <summary>Creates a world-scoped resolver for persistent chunk palettes.</summary>
    IWorldBlockSession CreateWorldBlockSession();
}
