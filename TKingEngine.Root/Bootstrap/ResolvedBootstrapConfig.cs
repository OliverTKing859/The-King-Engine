using TKingEngine.Internal.Cursor.Settings;
using TKingEngine.Internal.Graphics.Settings;
using TKingEngine.Internal.Input.Backend.Settings;
using TKingEngine.Internal.Window.Backend.Settings;

namespace TKingEngine.Root.Bootstrap;

/// <summary>
///     Fully resolved backend selections produced by <see cref="BootstrapConfigResolver"/>.
/// </summary>
/// <remarks>
///     Each property holds a technology-neutral provider selection. Infrastructure resolves
///     the selected integration and creates its concrete settings internally. Selections are
///     immutable after construction; changing one requires an application restart.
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
