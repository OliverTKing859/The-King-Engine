using System;

using TKingEngine.Abstractions.Core.Frame;

namespace TKingEngine.Infrastructure.Graphics.Backend
{
    /// <summary>
    ///     🤝 Contract defining a graphics rendering backend responsible for resource lifetime,
    ///     surface synchronization, and frame execution.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Acts as the bridge between low-level graphics API implementations (e.g., Vulkan, OpenGL)
    ///         and the high-level engine loop. Implementations receive frame state snapshots without being
    ///         coupled directly to core engine loop abstractions.
    ///     </para>
    ///
    ///     <para>
    ///         The primary rendering cycle executes through explicit steps:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="Initialize"/></term>
    ///                 <description>🟢 <i>Prepares backend resources, hardware connections, and initial pipeline state.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="RenderFrame"/></term>
    ///                 <description>🖥️ <i>Executes frame-based draw calls using supplied frame snapshot data.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Resize"/></term>
    ///                 <description>🪟 <i>Signals surface updates and triggers deferred swapchain recreation.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Shutdown"/></term>
    ///                 <description>🧹 <i>Flushes GPU queues and executes orderly device teardown before disposal.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related interfaces:</i>
    ///         <seealso cref="System.IDisposable"/>
    ///     </para>
    /// </remarks>
    internal interface IGraphicsBackend : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🟢 Initializes the graphics backend and allocates required hardware resources during engine boot.
        /// </summary>
        void Initialize();
        /// <summary>
        ///     🖥️ Executes a single render pass using snapshot data from the engine frame context.
        /// </summary>
        /// <param name="frameContext">⌛ <i>Immutable snapshot of state and timing data for the active frame.</i></param>
        void RenderFrame(FrameContext frameContext);
        /// <summary>
        ///     🪟 Notifies the backend of a window or surface size change to defer swapchain recreation.
        /// </summary>
        void Resize();
        /// <summary>
        ///     🧹 Waits for GPU idle state and disposes backend resources prior to engine shutdown.
        /// </summary>
        void Shutdown();
    }
}
