namespace TKingEngine.Neutral.Graphics.Transfer
{
    /// <summary>
    ///     Represents the completion handle for a submitted GPU transfer operation or queue fence.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         A <see cref="GraphicsTransferFence"/> is returned by
    ///         <see cref="GraphicsTransferBatch.Submit"/> or
    ///         <see cref="Device.GraphicsDevice.CreateQueueFence"/>.
    ///         It tracks whether the associated GPU work has finished without blocking the CPU.
    ///     </para>
    ///     <para>
    ///         All staging memory and temporary command resources owned by the fence are released
    ///         when <see cref="Dispose"/> is called. <see cref="Dispose"/> implicitly calls
    ///         <see cref="Wait"/> if the GPU work has not yet completed.
    ///     </para>
    ///     <para>
    ///         The caller owns the fence and is responsible for disposing it.
    ///         Fences must be disposed before the originating <see cref="Device.GraphicsDevice"/> is destroyed.
    ///     </para>
    /// </remarks>
    public abstract class GraphicsTransferFence : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     Returns <see langword="true"/> when all GPU work tracked by this fence has completed.
        ///     Non-blocking — does not stall the CPU.
        /// </summary>
        public abstract bool IsComplete { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // SYNCHRONIZATION
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     Blocks the calling thread until all GPU work tracked by this fence has completed.
        /// </summary>
        public abstract void Wait();

        // ════════════════════════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     Waits for completion if not already signalled, then releases all resources owned
        ///     by this fence (staging allocations, command buffers, backend synchronization objects).
        ///     Safe to call multiple times.
        /// </summary>
        public abstract void Dispose();
    }
}
