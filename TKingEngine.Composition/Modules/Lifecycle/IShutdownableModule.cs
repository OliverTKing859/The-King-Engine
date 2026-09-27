namespace TKingEngine.Composition.Modules.Lifecycle;

/// <summary>Defines a module that quiesces owned runtime activity during engine shutdown.</summary>
public interface IShutdownableModule
{
    /// <summary>Stops runtime activity without destroying owned resources.</summary>
    void Shutdown();
}
