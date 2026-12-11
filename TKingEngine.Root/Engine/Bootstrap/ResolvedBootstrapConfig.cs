using TKingEngine.Internal.Cursor.Settings;
using TKingEngine.Internal.Graphics.Settings;
using TKingEngine.Internal.Input.Backend.Settings;
using TKingEngine.Internal.Window.Backend.Settings;

namespace TKingEngine.Root.Engine.Bootstrap;

/// <summary>
///     Fully resolved backend selections produced by <see cref="BootstrapConfigResolver"/>.
/// </summary>
/// <remarks>
///     Each property holds the concrete settings marker that the matching backend resolver
///     uses to construct the actual provider implementation. All selections are immutable
///     after construction: changing them requires an application restart.
/// </remarks>
internal sealed record ResolvedBootstrapConfig(
    /// <summary>Windowing provider (e.g. Silk.NET).</summary>
    WindowBackendSettings WindowProvider,
    /// <summary>Input provider (e.g. Silk.NET).</summary>
    InputSettings         InputProvider,
    /// <summary>Cursor provider (e.g. Silk.NET).</summary>
    CursorSettings        CursorProvider,
    /// <summary>Graphics GPU API (e.g. Vulkan, OpenGL).</summary>
    GraphicsSettings      GraphicsGpuApi);
