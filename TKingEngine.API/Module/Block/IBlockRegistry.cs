using TKingEngine.API.Resources;

namespace TKingEngine.API.Module.Block;

/// <summary>A block registry whose numeric handles are valid only for its frozen generation.</summary>
public interface IReadOnlyBlockRegistry : IReadOnlyResourceRegistry<BlockDefinition>
{
    bool TryGetRuntimeId(ResourceId id, out BlockRuntimeId runtimeId);
    bool TryGet(BlockRuntimeId runtimeId, out BlockDefinition definition);
}

/// <summary>Registration interface for a stand-alone block registry.</summary>
public interface IBlockRegistry : IReadOnlyBlockRegistry
{
    RegistrationResult Register(BlockDefinition definition, ResourceProvenance provenance);
    RegistrationResult Finalize(ResourceId airId);
}
