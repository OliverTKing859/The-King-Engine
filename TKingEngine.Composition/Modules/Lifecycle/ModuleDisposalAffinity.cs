namespace TKingEngine.Composition.Modules.Lifecycle;

/// <summary>Execution owner on which a module's final resource-release phase must run.</summary>
public enum ModuleDisposalAffinity
{
    Platform,
    Render
}
