using Silk.NET.Vulkan;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using Semaphore      = Silk.NET.Vulkan.Semaphore;
using VkDeviceHandle = Silk.NET.Vulkan.Device;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkSynchronization
{
    /// <summary>
    ///     🔄️ <b>Owns and manages the lifecycle of per-frame Vulkan synchronization
    ///     primitives</b> (<see cref="Semaphore"/>, <see cref="Fence"/>) used for CPU-GPU and GPU-GPU synchronization.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ Controls the lifecycle of synchronization objects for multi-frame in-flight rendering.
    ///         It allocates arrays of binary semaphores and fences to allow the CPU to submit work ahead
    ///         without causing resource contention on active GPU command buffers.
    ///     </para>
    ///     <para>
    ///         The synchronization lifecycle during frame execution typically consists of the following operations:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="WaitForFrameFence"/></term>
    ///                 <description>🚧 <i>Blocks the calling thread until the GPU finishes processing the current frame index.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="ResetFrameFence"/></term>
    ///                 <description>🚧 <i>Resets the frame fence to an unsignaled state before queue submission.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Dispose"/> (application shutdown only)</term>
    ///                 <description>🧹 <i>Frees all allocated semaphores and fences in reverse creation order.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         ⚠️ <i>Constraints:</i> This class exclusively owns Vulkan synchronization primitives.
    ///         Rendering, queue submission, swapchain acquisition and presentation remain external responsibilities.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="Vk"/>
    ///         <seealso cref="Device"/>
    ///         <seealso cref="IDisposable"/>
    ///     </para>
    /// </remarks>
    internal sealed unsafe class VulkanSynchronization : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger instance.</i></summary>
        private readonly        ILogger     _logger;

        /// <summary>📦 <i>Logging Category for Vulkan subsystems.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;

        /// <summary>🧭 <i>Logging Context identifier for synchronization operations.</i></summary>
        private static readonly string      LogContext  = "Synchronization";

        /// <summary>🛠️ <i>Silk.NET Vulkan API entry point binding.</i></summary>
        private readonly Vk     _vkApi;

        /// <summary>🔌 <i>Logical Vulkan device handle used to manage synchronization primitives.</i></summary>
        private readonly VkDeviceHandle _vkDevice;

        /// <summary>🔽 <i>Disposal guard state preventing redundant cleanups.</i></summary>
        private bool _isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTANTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔢 Maximum number of concurrent frames processed simultaneously by the GPU pipeline.</summary>
        public const int MaxFramesInFlight = 3;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📡 Gets the array of <see cref="Semaphore"/> handles signaled when swapchain images are acquired.</summary>
        public Semaphore[] ImageAvailableSemaphores { get; private set; } = [];

        /// <summary>📡 Gets the array of <see cref="Semaphore"/> handles signaled when frame execution completes on the GPU.</summary>
        public Semaphore[] RenderFinishedSemaphores { get; private set; } = [];

        /// <summary>🚧 Gets the array of <see cref="Fence"/> handles blocking CPU frame submission until GPU completion.</summary>
        public Fence[]     InFlightFences           { get; private set; } = [];

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Creates and initializes all per-frame <see cref="VulkanSynchronization"/> primitives required for multi-frame rendering.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Constructs <see cref="MaxFramesInFlight"/> instances for <see cref="ImageAvailableSemaphores"/>,
        ///         <see cref="RenderFinishedSemaphores"/>, and <see cref="InFlightFences"/>.
        ///     </para>
        ///     <para>
        ///         Fences are initialized in a signaled state so that the initial execution loop can proceed without stalling.
        ///     </para>
        /// </remarks>
        /// <param name="vkApi">🛠️ <i>Vulkan API instance bindings.</i></param>
        /// <param name="vkDevice">🔌 <i>Logical device handle owning the primitives.</i></param>
        /// <param name="logger">🖨️ <i>Logging interface for diagnostic reporting.</i></param>
        /// <exception cref="InvalidOperationException">
        ///     💥 Thrown when the underlying Vulkan API fails to construct any primitive.
        /// </exception>
        public VulkanSynchronization(
            Vk             vkApi,
            VkDeviceHandle vkDevice,
            ILogger        logger
            ) 
        {
            this._vkApi    = vkApi;
            this._vkDevice = vkDevice;
            this._logger   = logger;

            ImageAvailableSemaphores = new Semaphore[MaxFramesInFlight];
            RenderFinishedSemaphores = new Semaphore[MaxFramesInFlight];
            InFlightFences           = new Fence[MaxFramesInFlight];

            for (int i = 0; i < MaxFramesInFlight; i++)
            {
                ImageAvailableSemaphores[i] = CreateSemaphore("ImageAvailable", i);
                RenderFinishedSemaphores[i] = CreateRenderFinishedSemaphore("RenderFinished", i);
                InFlightFences[i]           = CreateFence("InFlight", i);
            }

            logger.Info(
                LogCategory,
                LogContext,
                $"Vulkan synchronization primitives created ({MaxFramesInFlight} frames in flight)."
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FRAME FENCES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚧 Blocks execution until the GPU has signaled completion of the specified frame index.
        /// </summary>
        /// <remarks>
        ///     Performs an indefinite CPU wait on the specified <see cref="InFlightFences"/> entry using <c>vkWaitForFences</c>.
        /// </remarks>
        /// <param name="frameIndex">🔢 <i>The zero-based frame index to await.</i></param>
        /// <exception cref="InvalidOperationException">
        ///     💥 Thrown when the Vulkan fence wait operation returns a failure result.
        /// </exception>
        public void WaitForFrameFence(int frameIndex)
        {
            // ═══ Capture the fence handle to avoid repeated property access
            Fence vkFence = InFlightFences[frameIndex];

            // ═══ Wait indefinitely for the GPU to signal that the previous frame is complete.
            // ═══ waitAll = true ensures all fences in the array are awaited (only one here).
            Result result = _vkApi.WaitForFences(
                _vkDevice,
                fenceCount: 1,
                &vkFence,
                true,
                ulong.MaxValue
                );

            if (result != Result.Success)
            {
                _logger.Error(
                    LogCategory,
                    LogContext,
                    $"vkWaitForFences failed. Vulkan result: {result}"
                    );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Vulkan vkWaitForFences failed. Vulkan result: {result}"
                    );
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESET FRAME FENCE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚧 Resets the <see cref="InFlightFences"/> handle at the given index to an unsignaled state.
        /// </summary>
        /// <remarks>
        ///     Must be invoked after calling <see cref="WaitForFrameFence"/> and prior to re-submitting commands for the frame.
        /// </remarks>
        /// <param name="frameIndex">🔢 <i>The zero-based frame index whose fence will be reset.</i></param>
        /// <exception cref="InvalidOperationException">
        ///     💥 Thrown when the Vulkan fence reset operation fails.
        /// </exception>
        public void ResetFrameFence(int frameIndex)
        {
            // ═══ Capture the fence handle to avoid repeated property access
            Fence vkFence = InFlightFences[frameIndex];

            Result result = _vkApi.ResetFences(
                _vkDevice,
                fenceCount: 1,
                &vkFence
                );

            if (result != Result.Success)
            {
                _logger.Error(
                    LogCategory,
                    LogContext,
                    $"vkResetFences failed. Vulkan result: {result}"
                    );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Vulkan vkResetFences failed. Vulkan result: {result}"
                    );
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Releases and destroys all owned Vulkan semaphores and fences.
        /// </summary>
        /// <remarks>
        ///     Destroys all owned synchronization primitives for each frame slot in a deterministic order.
        /// </remarks>
        public void Dispose()
        {
            if (_isDisposed)
                return;

            for (int i = 0; i < MaxFramesInFlight; i++)
            {
                // ════════════════════════════════════════════════════════════════════════════════
                // STEP 1 — DESTROY IN-FLIGHT FENCE
                // ════════════════════════════════════════════════════════════════════════════════
                // ═══ Destroy the fence only when the handle is valid
                if (InFlightFences[i].Handle != 0)
                    _vkApi.DestroyFence(
                        _vkDevice,
                        InFlightFences[i],
                        null
                        );

                // ════════════════════════════════════════════════════════════════════════════════
                // STEP 2 — DESTROY RENDER FINISHED SEMAPHORE
                // ════════════════════════════════════════════════════════════════════════════════
                if (RenderFinishedSemaphores[i].Handle != 0)
                    _vkApi.DestroySemaphore(
                        _vkDevice,
                        RenderFinishedSemaphores[i],
                        null
                        );

                // ════════════════════════════════════════════════════════════════════════════════
                // STEP 3 — DESTROY IMAGE AVAILABLE SEMAPHORE
                // ════════════════════════════════════════════════════════════════════════════════
                if (ImageAvailableSemaphores[i].Handle != 0)
                    _vkApi.DestroySemaphore(
                        _vkDevice,
                        ImageAvailableSemaphores[i],
                        null
                        );
            }

            _isDisposed = true;

            _logger.Debug(
                LogCategory,
                LogContext,
                "Destroyed Vulkan synchronization primitives (Fence, RenderFinishedSemaphore, ImageAvailableSemaphore)."
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SEMAPHORE CREATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📡 Allocates a new native Vulkan binary semaphore.
        /// </summary>
        /// <param name="role">📄 <i>Diagnostic role designation of the semaphore.</i></param>
        /// <param name="index">🔢 <i>The array index position associated with the frame slot.</i></param>
        /// <returns>📡 <i>The newly created native <see cref="Semaphore"/> handle.</i></returns>
        /// <exception cref="InvalidOperationException">
        ///     💥 Thrown when Vulkan semaphore allocation fails.
        /// </exception>
        private Semaphore CreateSemaphore(string role, int index)
        {
            // ════════════════════════════════════════════════════════════════════════════════
            // STEP 1 — SEMAPHORE CREATE INFO
            // ════════════════════════════════════════════════════════════════════════════════
            SemaphoreCreateInfo semaphoreCreateInfo = new()
            {
                // ═══ Required structure type identifier
                SType = StructureType.SemaphoreCreateInfo,

                // ═══ No flags required for a standard binary semaphore
                Flags = SemaphoreCreateFlags.None
            };

            // ════════════════════════════════════════════════════════════════════════════════
            // STEP 2 — CREATE THE SEMAPHORE
            // ════════════════════════════════════════════════════════════════════════════════
            Semaphore vkSemaphore;
            Result result = _vkApi.CreateSemaphore(
                _vkDevice,
                &semaphoreCreateInfo,
                null,
                &vkSemaphore
                );

            if (result != Result.Success)
            {
                _logger.Error(
                    LogCategory,
                    LogContext,
                    $"Failed to create {role}[{index}]. Vulkan result: {result}"
                    );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Failed to create {role}[{index}]. Vulkan result: {result}"
                    );
            }

            _logger.Debug(
                LogCategory,
                LogContext,
                $"VkSemaphore created | Role: {role} | Index: {index}"
                );

            return vkSemaphore;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CREATE RENDER FINISHED SEMAPHORE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📡 Convenience wrapper creating a semaphore intended for render-completion signaling.
        /// </summary>
        /// <param name="role">📄 <i>Diagnostic role designation of the semaphore.</i></param>
        /// <param name="index">🔢 <i>The array index position associated with the frame slot.</i></param>
        /// <returns>📡 <i>The newly created render finished <see cref="Semaphore"/> handle.</i></returns>
        /// <exception cref="InvalidOperationException">
        ///     💥 Thrown when Vulkan semaphore allocation fails.
        /// </exception>
        private Semaphore CreateRenderFinishedSemaphore(string role, int index)
            => CreateSemaphore(role, index);

        // ════════════════════════════════════════════════════════════════════════════════
        // FENCE CREATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚧 Allocates a native Vulkan fence initialized in a signaled state.
        /// </summary>
        /// <param name="role">📄 <i>Diagnostic role designation of the fence.</i></param>
        /// <param name="index">🔢 <i>The array index position associated with the frame slot.</i></param>
        /// <returns>🚧 <i>The newly created <see cref="Fence"/> handle.</i></returns>
        /// <exception cref="InvalidOperationException">
        ///     💥 Thrown when Vulkan fence allocation fails.
        /// </exception>
        private Fence CreateFence(string role, int index)
        {
            // ════════════════════════════════════════════════════════════════════════════════
            // STEP 1 — FENCE CREATE INFO
            // ════════════════════════════════════════════════════════════════════════════════
            FenceCreateInfo fenceCreateInfo = new()
            {
                // ═══ Required structure type identifier
                SType = StructureType.FenceCreateInfo,

                // ═══ Start in the signaled state so the first frame does not stall
                Flags = FenceCreateFlags.SignaledBit
            };

            // ════════════════════════════════════════════════════════════════════════════════
            // STEP 2 — CREATE THE FENCE
            // ════════════════════════════════════════════════════════════════════════════════
            Fence vkFence;

            Result result = _vkApi.CreateFence(
                _vkDevice,
                &fenceCreateInfo,
                null,
                &vkFence
                );

            if (result != Result.Success)
            {
                _logger.Error(
                    LogCategory,
                    LogContext,
                    $"Failed to create {role}[{index}]. Vulkan result: {result}"
                    );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Failed to create {role}[{index}]. Vulkan result: {result}"
                    );
            }

            _logger.Debug(
                LogCategory,
                LogContext,
                $"VkFence created | Role: {role} | Index: {index} | InitialState: Signaled"
                );

            return vkFence;
        }
    }
}
