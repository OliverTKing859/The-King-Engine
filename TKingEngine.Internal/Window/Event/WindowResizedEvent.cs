using TKingEngine.API.Module.Window;

namespace TKingEngine.Internal.Window.Event
{
    /// <summary>
    ///     🎆 Event payload published to the engine event bus whenever the primary window dimensions change.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         📋 GPU-agnostic data transfer object (DTO) that carries only explicit pixel framebuffer measurements.
    ///     </para>
    ///     <para>
    ///         This event is typically consumed by the rendering pipeline, viewport managers, 
    ///         and user interface components to adjust projection matrices and render target buffers upon window resize.
    ///     </para>
    /// </remarks>
    public readonly struct WindowResizedEvent
    {
        /// <summary>Identity of the window whose extent changed.</summary>
        public WindowId WindowId { get; init; }

        /// <summary>🧮 New framebuffer width extent in pixels.</summary>
        public uint Width { get; init; }

        /// <summary>🧮 New framebuffer height extent in pixels.</summary>
        public uint Height { get; init; }

        /// <summary>Whether the window currently has a zero-sized extent.</summary>
        public bool IsMinimized { get; init; }
    }
}
