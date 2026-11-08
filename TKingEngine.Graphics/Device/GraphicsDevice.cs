using TKingEngine.Graphics.Commands.Encoder;
using TKingEngine.Graphics.Resources;
using TKingEngine.Graphics.Transfer;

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

        /// <summary>
        ///     Allocates a GPU buffer without uploading any initial data.
        ///     Use with <see cref="CreateTransferBatch"/> to upload data asynchronously.
        /// </summary>
        public abstract GraphicsBuffer CreateBuffer(GraphicsBufferDescriptor descriptor);

        /// <summary>
        ///     Allocates a GPU buffer and synchronously uploads <paramref name="data"/> into it.
        ///     Convenience overload suitable for static resources; prefer
        ///     <see cref="CreateBuffer(GraphicsBufferDescriptor)"/> plus
        ///     <see cref="CreateTransferBatch"/> for streaming or multithreaded uploads.
        /// </summary>
        public abstract GraphicsBuffer CreateBuffer(
            GraphicsBufferDescriptor descriptor,
            ReadOnlySpan<byte>       data
        );

        /// <summary>
        ///     Allocates a GPU image without uploading any initial data.
        ///     Use with <see cref="CreateTransferBatch"/> to upload data asynchronously.
        /// </summary>
        public abstract GraphicsImage CreateImage(GraphicsImageDescriptor descriptor);

        /// <summary>
        ///     Allocates a GPU image and synchronously uploads <paramref name="data"/> into it.
        ///     Convenience overload suitable for static resources.
        /// </summary>
        public abstract GraphicsImage CreateImage(
            GraphicsImageDescriptor descriptor,
            ReadOnlySpan<byte>      data
        );

        public abstract GraphicsImageView      CreateImageView(GraphicsImageViewDescriptor descriptor);

        public abstract GraphicsSampler        CreateSampler(GraphicsSamplerDescriptor descriptor);

        public abstract GraphicsCommandEncoder CreateCommandEncoder();

        // ════════════════════════════════════════════════════════════════════════════════
        // TRANSFER
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     Creates a new <see cref="GraphicsTransferBatch"/> for recording buffer and image uploads.
        ///     The caller owns the batch and is responsible for disposing it.
        /// </summary>
        public abstract GraphicsTransferBatch CreateTransferBatch();

        /// <summary>
        ///     Creates a <see cref="GraphicsTransferFence"/> that signals when all work currently
        ///     submitted to the graphics queue has completed.  Does not block the CPU.
        ///     Use this to safely defer resource destruction without a device-wide stall.
        ///     The caller owns the returned fence and is responsible for disposing it.
        /// </summary>
        public abstract GraphicsTransferFence CreateQueueFence();

        /// <summary>
        ///     Writes <paramref name="data"/> directly into <paramref name="buffer"/>.
        ///     Only valid for buffers created with <see cref="GraphicsBufferKind.DynamicVertex"/>
        ///     or <see cref="GraphicsBufferKind.DynamicIndex"/>. The data must fit within the
        ///     buffer's allocated size.  No GPU synchronization is performed; the caller is
        ///     responsible for ensuring the GPU has finished reading the buffer before writing.
        /// </summary>
        public abstract void WriteBuffer(GraphicsBuffer buffer, ReadOnlySpan<byte> data);

        // ════════════════════════════════════════════════════════════════════════════════
        // DEVICE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public abstract void WaitIdle();

        public abstract void Dispose();
    }
}
