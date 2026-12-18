namespace TKingEngine.Core.Module.Registry;

/// <summary>Write-only registration contract used while assembling one engine composition.</summary>
public interface IModuleRegistry
{
    /// <summary>Registers a module instance before lifecycle execution begins.</summary>
    void Register<TModule>(TModule module) where TModule : class, IModule;
}
