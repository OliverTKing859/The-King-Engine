using TKingEngine.Neutral.Graphics.Buffer;
using TKingEngine.Neutral.Graphics.Device;
using TKingEngine.Neutral.Graphics.Image;

namespace TKingEngine.Neutral.Graphics.Transfer
{
    /// <summary>
    ///     Records a set of buffer and image upload operations for batched submission to the GPU.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         A <see cref="GraphicsTransferBatch"/> decouples CPU-side data preparation from GPU-side
    ///         execution.  All CPU data is copied into staging memory when
    ///         <see cref="UploadBuffer"/> or <see cref="UploadImage"/> is called.
    ///         The actual GPU transfer is deferred until <see cref="Submit"/> is invoked.
    ///     </para>
    ///     <para>
    ///         Workflow:
    ///         <code>
    ///         using var batch = device.CreateTransferBatch();
    ///         batch.UploadBuffer(vertexBuffer, vertexData);
    ///         batch.UploadImage(image, imageData);
    ///         using GraphicsTransferFence fence = batch.Submit();
    ///         // … continue CPU work …
    ///         fence.Wait();   // or let Dispose() wait implicitly
    ///         </code>
    ///     </para>
    ///     <para>
    ///         <see cref="Submit"/> may only be called once. After submission the batch is consumed
    ///         and must be disposed.
    ///     </para>
    /// </remarks>
    public abstract class GraphicsTransferBatch : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>The <see cref="GraphicsDevice"/> that owns this batch.</summary>
        public abstract GraphicsDevice Device { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // UPLOAD OPERATIONS
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     Schedules a buffer upload operation.  The contents of <paramref name="data"/> are
        ///     copied into a staging region immediately; the caller may release the source span
        ///     after this call returns.
        /// </summary>
        /// <param name="destination">
        ///     The target buffer.  Must have been created without initial data and must be
        ///     in a state that allows a GPU-side write (device-local or host-visible).
        /// </param>
        /// <param name="data">CPU-side bytes to transfer. Length must equal the buffer's allocated size.</param>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when the batch has already been submitted or disposed.
        /// </exception>
        public abstract void UploadBuffer(GraphicsBuffer destination, ReadOnlySpan<byte> data);

        /// <summary>
        ///     Schedules an image upload operation.  The contents of <paramref name="data"/> are
        ///     copied into a staging region immediately; the caller may release the source span
        ///     after this call returns.
        ///     Performs the required image layout transitions as part of the submitted command.
        /// </summary>
        /// <param name="destination">
        ///     The target image.  Must have been created without initial data.
        /// </param>
        /// <param name="data">
        ///     CPU-side pixel bytes to transfer.  Length must equal the image's mip level 0 size
        ///     (<c>Width x Height x BytesPerPixel</c> as described by the image descriptor).
        ///     Additional mip levels are allocated but are not filled by this operation.
        /// </param>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when the batch has already been submitted or disposed.
        /// </exception>
        public abstract void UploadImage(GraphicsImage destination, ReadOnlySpan<byte> data);

        // ════════════════════════════════════════════════════════════════════════════════
        // SUBMISSION
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     Submits all queued upload operations to the GPU as a single batch.
        ///     Returns a <see cref="GraphicsTransferFence"/> for tracking completion.
        /// </summary>
        /// <remarks>
        ///     After <see cref="Submit"/> returns, the batch is consumed and no further upload
        ///     operations may be recorded.  The caller owns the returned fence.
        /// </remarks>
        /// <returns>
        ///     A fence that signals when the GPU has finished all transferred operations in this batch.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when the batch has already been submitted or disposed.
        /// </exception>
        public abstract GraphicsTransferFence Submit();

        // ════════════════════════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     Releases staging resources held by this batch.
        ///     If <see cref="Submit"/> has not been called, any pending operations are discarded.
        ///     Safe to call multiple times.
        /// </summary>
        public abstract void Dispose();
    }
}
