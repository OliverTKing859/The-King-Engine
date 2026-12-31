namespace TKingEngine.Core.Module;

/// <summary>Read-only lookup for module instances registered in one engine composition.</summary>
public interface IModuleContext
{
    /// <summary>Gets a registered module by its concrete module type.</summary>
    TModule Get<TModule>() where TModule : class, IModule;

    /// <summary>Attempts to get a registered module by its concrete module type.</summary>
    bool TryGet<TModule>(out TModule? module) where TModule : class, IModule;

    /// <summary>Checks whether a module of the requested concrete type is registered.</summary>
    bool Has<TModule>() where TModule : class, IModule;

    /// <summary>Gets one provider-owned contract implemented by a registered module.</summary>
    TContract GetContract<TContract>() where TContract : class;

    /// <summary>Attempts to get one provider-owned contract implemented by a registered module.</summary>
    bool TryGetContract<TContract>(out TContract? contract) where TContract : class;

    /// <summary>Gets all provider-owned contracts of this type registered by modules or Composition.</summary>
    IReadOnlyList<TContract> GetContracts<TContract>() where TContract : class;
}
