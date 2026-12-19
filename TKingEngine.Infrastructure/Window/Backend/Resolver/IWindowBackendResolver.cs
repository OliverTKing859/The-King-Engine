using TKingEngine.Internal.Window.Backend.Settings;

namespace TKingEngine.Infrastructure.Window.Backend.Resolver
{
    /// <summary>Resolves an interchangeable technical Window backend.</summary>
    public interface IWindowBackendResolver
    {
        IWindowBackend Resolve(WindowBackendSettings settings);
    }
}
