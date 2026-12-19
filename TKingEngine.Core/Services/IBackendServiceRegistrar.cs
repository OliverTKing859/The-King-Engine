namespace TKingEngine.Core.Services;

/// <summary>
///     Module-owned backend service registration contract.
/// </summary>
/// <remarks>
///     Each module that requires technical backend services registers them itself during
///     the service registration phase. Composition only invokes this contract; it neither
///     instantiates nor references concrete backend implementations or neutral backend
///     contracts directly. This preserves module ownership and the assembly dependency
///     direction (A3).
/// </remarks>
public interface IBackendServiceRegistrar
{
    /// <summary>Registers the module-owned backend services into the engine service registry.</summary>
    void RegisterBackendServices(IServiceRegistry services);
}