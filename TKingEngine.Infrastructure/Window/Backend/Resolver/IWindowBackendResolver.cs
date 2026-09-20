using TKingEngine.Internal.Window.Backend;
using TKingEngine.Internal.Window.Backend.Settings;

namespace TKingEngine.Infrastructure.Window.Backend.Resolver
{
    /// <summary>Resolves an interchangeable technical Window backend.</summary>
    internal interface IWindowBackendResolver
    {
        IWindowBackend Resolve(WindowBackendSettings settings);
    }
}
