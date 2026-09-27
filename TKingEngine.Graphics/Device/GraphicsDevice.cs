using TKingEngine.Graphics.Commands;
using TKingEngine.Graphics.Resources;

namespace TKingEngine.Graphics.Device
{
    /// <summary>
    ///     Represents the active GPU device used by the engine's graphics infrastructure.
    /// </summary>
    /// <remarks>
    ///     The device is the engine-facing entry point for GPU-side capabilities.
    ///     It does not own scene logic, render ordering, assets, shader compilation, or gameplay meaning.
    ///     Additional resource and pipeline creation APIs are introduced incrementally as later phases define their contracts.
    /// </remarks>
    internal abstract class GraphicsDevice : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public abstract GraphicsAdapter      Adapter      { get; }

        public abstract GraphicsCapabilities Capabilities { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE AND COMMAND CREATION
        // ════════════════════════════════════════════════════════════════════════════════
        public abstract GraphicsBuffer CreateBuffer(
            GraphicsBufferDescriptor descriptor,
            ReadOnlySpan<byte>       data
        );

        public abstract GraphicsImage CreateImage(
            GraphicsImageDescriptor descriptor,
            ReadOnlySpan<byte>      data
        );

        public abstract GraphicsImageView CreateImageView(
            GraphicsImageViewDescriptor descriptor
        );

        public abstract GraphicsSampler CreateSampler(
            GraphicsSamplerDescriptor descriptor
        );

        public abstract GraphicsCommandEncoder CreateCommandEncoder();

        // ════════════════════════════════════════════════════════════════════════════════
        // DEVICE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public abstract void WaitIdle();

        public abstract void Dispose();
    }
}
