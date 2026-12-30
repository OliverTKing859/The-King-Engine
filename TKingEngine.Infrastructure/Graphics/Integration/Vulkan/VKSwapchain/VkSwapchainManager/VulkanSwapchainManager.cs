using System.Diagnostics;

using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.KHR;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VKSwapchain.VkSwapchain;

using VkDeviceHandle = Silk.NET.Vulkan.Device;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VKSwapchain.VkSwapchainManager
{
    /// <summary>
    ///     🧠 Central manager responsible for orchestrating the complete Vulkan swapchain lifecycle.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <b>VulkanSwapchainManager</b> owns the creation, deferred recreation, synchronization boundaries,
    ///         extent invalidation, and teardown of Vulkan swapchain resources.
    ///     </para>
    ///     <para>
    ///         Backend-neutral extent changes are translated into thread-safe dirty flags,
    ///         deferring actual GPU resource allocation until <see cref="EnsureSwapchain"/> is invoked at a safe frame boundary.
    ///     </para>
    ///     <para>
    ///         <list type="bullet">
    ///             <item>
    ///                 <term><see cref="EnsureSwapchain"/></term>
    ///                 <description>🔄 <i>Evaluates dirty state and safe frame execution before rendering.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="OnSwapchainInvalidated"/></term>
    ///                 <description>⛓️ <i>Flags deferred recreation and stores updated dimensions.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Dispose"/></term>
    ///                 <description>🧹 <i>Flushes GPU queues and disposes of active swapchain resources.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IVulkanSwapchainInvalidationHandler"/>
    ///         <seealso cref="VulkanSwapchain"/>
    ///     </para>
    /// </remarks>
    internal sealed unsafe class VulkanSwapchainManager :
        IVulkanSwapchainInvalidationHandler,
        IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger instance.</i></summary>
        private readonly        ILogger     _logger;

        /// <summary>📦 <i>Logging Category for Vulkan operations.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;

        /// <summary>🧭 <i>Logging Context identifier for swapchain management.</i></summary>
        private static readonly string      LogContext  = "SwapchainManager";

        /// <summary>🛠️ <i>Global Silk.NET Vulkan API function loader reference.</i></summary>
        private readonly Vk       _vkApi;

        /// <summary>🪢 <i>Vulkan instance handle owning the presentation surface.</i></summary>
        private readonly Instance _vkInstance;

        /// <summary>📼 <i>Physical GPU handle used for capability queries.</i></summary>
        private readonly PhysicalDevice _vkPhysicalDevice;

        /// <summary>🔌 <i>Logical Vulkan device handle used for swapchain creation.</i></summary>
        private readonly VkDeviceHandle _vkDevice;

        /// <summary>🗃️ <i>VK_KHR_swapchain device extension wrapper.</i></summary>
        private readonly KhrSwapchain _khrSwapchain;

        /// <summary>🗃️ <i>VK_KHR_surface instance extension wrapper for surface capability queries.</i></summary>
        private readonly KhrSurface   _khrSurface;

        /// <summary>🪞 <i>Target presentation window surface handle.</i></summary>
        private readonly SurfaceKHR   _vkSurface;

        /// <summary>🚦 <i>Queue family index used for graphics command submission.</i></summary>
        private readonly uint _graphicsFamily;

        /// <summary>🚦 <i>Queue family index used for presentation to the display surface.</i></summary>
        private readonly uint _presentFamily;

        /// <summary>🔼 <i>Whether presentation synchronizes to the display refresh.</i></summary>
        private readonly bool _vSync;

        /// <summary>⛓️ <i>Currently managed active Vulkan swapchain resource.</i></summary>
        private VulkanSwapchain? _swapchain;

        /// <summary>🚩 <i>Atomic dirty-flag state marking pending swapchain recreation (1 = dirty, 0 = clean).</i></summary>
        private int  _swapchainDirty;

        /// <summary>📋 <i>Pending target framebuffer width in pixels.</i></summary>
        private uint _pendingWidth;

        /// <summary>📋 <i>Pending target framebuffer height in pixels.</i></summary>
        private uint _pendingHeight;

        /// <summary>🔽 <i>Disposal guard state indicating whether this instance has been cleaned up.</i></summary>
        private bool   _isDisposed;
        private long   _invalidationSequence;
        private long   _recreationSequence;
        private string _lastInvalidationTrigger = "Unknown";
        private long   _lastRecreationEndTimestamp;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⛓️ Active Vulkan swapchain resource currently managed by this instance.</summary>
        public VulkanSwapchain? Swapchain => _swapchain;

        /// <summary>🗃️ Device extension wrapper used for swapchain acquire/present operations.</summary>
        public KhrSwapchain KhrSwapchain => _khrSwapchain;

        /// <summary>🚩 Indicates whether the target window is currently minimized with zero extent.</summary>
        public bool IsMinimized { get; private set; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="VulkanSwapchainManager"/> class and constructs the initial swapchain.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Acquires required Vulkan extensions (<c>VK_KHR_swapchain</c> and <c>VK_KHR_surface</c>),
    ///         captures the initial extent and presentation mode, and performs the first swapchain creation.
        ///     </para>
        /// </remarks>
        /// <param name="vkApi">🛠️ <i>Global Vulkan API entry point.</i></param>
        /// <param name="vkInstance">🪢 <i>Vulkan instance owning the presentation surface.</i></param>
        /// <param name="vkPhysicalDevice">📼 <i>Physical GPU selected by the engine.</i></param>
        /// <param name="vkDevice">🔌 <i>Logical Vulkan device context.</i></param>
        /// <param name="vkSurface">🪞 <i>Vulkan window presentation surface.</i></param>
        /// <param name="graphicsFamily">🚦 <i>Queue family index supporting graphics operations.</i></param>
        /// <param name="presentFamily">🚦 <i>Queue family index supporting surface presentation.</i></param>
        /// <param name="logger">🖨️ <i>Engine logging system instance.</i></param>
        /// <param name="initialWidth">📋 <i>Initial target framebuffer width in pixels.</i></param>
        /// <param name="initialHeight">📋 <i>Initial target framebuffer height in pixels.</i></param>
        /// <param name="vSync">🔼 <i>Whether presentation synchronizes to the display refresh.</i></param>
        /// <exception cref="InvalidOperationException">
        ///     💥 Thrown when required Vulkan extensions (<c>VK_KHR_swapchain</c> or <c>VK_KHR_surface</c>) are unavailable.
        /// </exception>
        public VulkanSwapchainManager(
            Vk             vkApi,
            Instance       vkInstance,
            PhysicalDevice vkPhysicalDevice,
            VkDeviceHandle vkDevice,
            SurfaceKHR     vkSurface,
            uint           graphicsFamily,
            uint           presentFamily,
            ILogger        logger,
            uint           initialWidth,
            uint           initialHeight,
            bool           vSync
            )
        {
            this._vkApi            = vkApi;
            this._vkInstance       = vkInstance;
            this._vkPhysicalDevice = vkPhysicalDevice;
            this._vkDevice         = vkDevice;
            this._vkSurface        = vkSurface;
            this._graphicsFamily   = graphicsFamily;
            this._presentFamily    = presentFamily;
            this._vSync            = vSync;
            this._logger           = logger;

            _pendingWidth  = initialWidth;
            _pendingHeight = initialHeight;

            // ═══ Acquire VK_KHR_swapchain device extension
            if (!vkApi.TryGetDeviceExtension(
                vkInstance,
                vkDevice,
                out _khrSwapchain!
                ))
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    "VK_KHR_swapchain extension not available."
                    );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} VK_KHR_swapchain extension not available."
                    );
            }

            // ═══ Acquire VK_KHR_surface instance extension
            if (!vkApi.TryGetInstanceExtension(vkInstance, out KhrSurface khrSurfaceExt))
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    "VK_KHR_surface extension not available."
                    );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} VK_KHR_surface extension not available."
                    );
            }

            _khrSurface = khrSurfaceExt;

            // ═══ Create initial swapchain
            BuildInitialSwapchain();

            logger.Info(
                LogCategory,
                LogContext,
                "Vulkan Swapchain created successfully."
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FRAME-START
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Ensures that a valid swapchain exists before rendering the next frame.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         MUST be invoked on the main render thread prior to recording or submitting rendering commands.
        ///         If the swapchain was invalidated by an extent change, this method triggers <see cref="RecreateSwapchain"/> safely.
        ///     </para>
        /// </remarks>
        /// <returns>
        ///     <b>true</b> if rendering can proceed; otherwise <b>false</b> if rendering must be skipped (e.g., when minimized).
        /// </returns>
        public bool EnsureSwapchain()
        {
            if (IsMinimized)
                return false;

            if (Interlocked.Exchange(ref _swapchainDirty, 0) == 1)
            {
                RecreateSwapchain();
            }

            return true;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SWAPCHAIN INVALIDATION HANDLER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     <para>
        ///         Updates pending swapchain dimensions and atomically sets the dirty flag.
        ///         If dimensions are zero (e.g., window minimization), setting <see cref="IsMinimized"/> disables rendering.
        ///     </para>
        /// </remarks>
        public void OnSwapchainInvalidated(uint width, uint height)
            => OnSwapchainInvalidated(
                width,
                height,
                "Unknown"
                );

        public void OnSwapchainInvalidated(
            uint   width,
            uint   height,
            string triggerSource
            )
        {
            long sequence = Interlocked.Increment(ref _invalidationSequence);
            long timestamp = Stopwatch.GetTimestamp();
            double recreationToInvalidationMs = _lastRecreationEndTimestamp == 0
                ? double.NaN
                : Stopwatch.GetElapsedTime(_lastRecreationEndTimestamp, timestamp).TotalMilliseconds;
            _lastInvalidationTrigger = triggerSource;
            // ═══ Vulkan cannot create a valid swapchain for a minimized window
            if (width == 0 || height == 0)
            {
                IsMinimized = true;

                _logger.Trace(
                    LogCategory,
                    LogContext,
                    $"DIAGNOSTIC SWAPCHAIN INVALIDATED | Timestamp={timestamp} | Sequence={sequence} | " +
                    $"RecreationEndToInvalidationMs={(double.IsNaN(recreationToInvalidationMs) ? "n/a" : recreationToInvalidationMs.ToString("F3"))} | " +
                    $"TriggerSource={triggerSource} | Width={width} | Height={height} | Minimized=true | Rebuild deferred."
                    );

                return;
            }

            IsMinimized = false;

            bool isWindowResize = triggerSource == "WindowResize";
            bool isSuboptimal = triggerSource.Contains("Suboptimal", StringComparison.Ordinal);

            // ═══ SUBOPTIMAL still gets recorded and remains visible in diagnostics, but the
            // ═══ current swapchain is valid. A window resize or OUT_OF_DATE owns recreation;
            // ═══ SUBOPTIMAL must not create a second recreation immediately afterwards.
            if (isSuboptimal)
            {
                _logger.Trace(
                    LogCategory,
                    LogContext,
                    $"DIAGNOSTIC SWAPCHAIN SUBOPTIMAL | Timestamp={timestamp} | Sequence={sequence} | " +
                    $"TriggerSource={triggerSource} | Width={width} | Height={height} | " +
                    "Swapchain remains usable; recreation deferred until an extent change or OUT_OF_DATE."
                    );

                return;
            }

            // ═══ Preserve a newer window-resize extent when OUT_OF_DATE is reported by an
            // ═══ acquire/present operation in the same frame.
            if (isWindowResize || Volatile.Read(ref _swapchainDirty) == 0)
            {
                _pendingWidth  = width;
                _pendingHeight = height;
            }

            Interlocked.Exchange(ref _swapchainDirty, 1);

            _logger.Trace(
                LogCategory,
                LogContext,
                $"DIAGNOSTIC SWAPCHAIN INVALIDATED | Timestamp={timestamp} | Sequence={sequence} | " +
                $"RecreationEndToInvalidationMs={(double.IsNaN(recreationToInvalidationMs) ? "n/a" : recreationToInvalidationMs.ToString("F3"))} | " +
                $"TriggerSource={triggerSource} | Width={width} | Height={height} | Minimized=false"
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Waits for GPU completion and releases all managed swapchain resources.
        /// </summary>
        public void Dispose()
        {
            if (_isDisposed)
                return;

            _vkApi.DeviceWaitIdle(_vkDevice);

            _swapchain?.Destroy();

            _swapchain = null;

            _isDisposed = true;

            _logger.Debug(
                LogCategory,
                LogContext,
                "Vulkan Swapchain destroyed."
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // BUILD
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ Builds the initial swapchain instance without referencing a previous handle.
        /// </summary>
        private void BuildInitialSwapchain()
        {
            SwapchainBuildInfo buildInfo = QueryBuildInfo(previousSwapchain: default);
            _swapchain                    = CreateSwapchain(buildInfo);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SWAPCHAIN LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚙️ Rebuilds the Vulkan swapchain while preserving the previous handle until all dependent resources have been recreated.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Flushes all pending GPU execution queues via <c>DeviceWaitIdle</c>, preserves the old swapchain handle
        ///         for driver memory optimization, recreates dependent framebuffers and image views, and frees obsolete resources.
        ///     </para>
        /// </remarks>
        private void RecreateSwapchain()
        {
            long sequence = Interlocked.Increment(ref _recreationSequence);
            long start = Stopwatch.GetTimestamp();
            _logger.Info(LogCategory, LogContext,
                $"DIAGNOSTIC SWAPCHAIN RECREATE START | Sequence={sequence} | InvalidationSequence={Volatile.Read(ref _invalidationSequence)} | " +
                $"TriggerSource={_lastInvalidationTrigger} | Timestamp={start} | " +
                $"Width={_pendingWidth} | Height={_pendingHeight} | ManagedMemory={GC.GetTotalMemory(false)} | " +
                $"AllocatedBytes={GC.GetTotalAllocatedBytes(false)} | Thread={Thread.CurrentThread.Name ?? "<unnamed>"} | ThreadId={Environment.CurrentManagedThreadId}"
            );
            // ═══ TODO:
            // ═══ Recreate Depth Resources

            // ═══ TODO:
            // ═══ Recreate Graphics Pipeline Viewport/Scissor

            // ═══ TODO:
            // ═══ Re-record Command Buffers

            // ═══ TODO:
            // ═══ Frames In Flight synchronization

            // ════════════════════════════════════════════════════════════════════════════════
            // RECREATE SWAPCHAIN
            // ════════════════════════════════════════════════════════════════════════════════
            _logger.Trace(
                LogCategory,
                LogContext,
                $"Recreating swapchain: {_pendingWidth}×{_pendingHeight}"
                );

            // ═══ Wait until all GPU operations are finished
            _vkApi.DeviceWaitIdle(_vkDevice);

            VulkanSwapchain? oldSwapchain = _swapchain;
            // ═══ Keep old handle alive for Vulkan driver optimization
            SwapchainKHR oldHandle        = oldSwapchain?.Handle ?? default;

            // ═══ Destroy dependent first
            oldSwapchain?.DestroyFrameBuffer();
            oldSwapchain?.DestroyRenderPass();
            oldSwapchain?.DestroyImageViews();

            // ═══ Recreate swapchain
            SwapchainBuildInfo buildInfo = QueryBuildInfo(oldHandle);
            _swapchain                    = CreateSwapchain(buildInfo);

            // ═══ Destroy old swapchain handle last
            if (oldHandle.Handle != 0)
            {
                _khrSwapchain.DestroySwapchain(
                    _vkDevice,
                    oldHandle,
                    null
                    );

                _logger.Trace(
                    LogCategory,
                    LogContext,
                    "Destroyed old swapchain handle."
                    );
            }

            _logger.Info(LogCategory, LogContext,
                $"DIAGNOSTIC SWAPCHAIN RECREATE END | Sequence={sequence} | DurationMs={Stopwatch.GetElapsedTime(start).TotalMilliseconds:F3} | " +
                $"ManagedMemory={GC.GetTotalMemory(false)} | AllocatedBytes={GC.GetTotalAllocatedBytes(false)} | " +
                $"Gen0={GC.CollectionCount(0)} | Gen1={GC.CollectionCount(1)} | Gen2={GC.CollectionCount(2)} | " +
                $"Thread={Thread.CurrentThread.Name ?? "<unnamed>"} | ThreadId={Environment.CurrentManagedThreadId}"
            );
            _lastRecreationEndTimestamp = Stopwatch.GetTimestamp();
        }

        /// <summary>
        ///     🏗️ Instantiates and initializes a new <see cref="VulkanSwapchain"/> instance from build parameters.
        /// </summary>
        /// <param name="buildInfo">📋 <i>Immutable snapshot of query parameters and surface properties.</i></param>
        /// <returns>🚀 <i>Fully constructed Vulkan swapchain resource wrapper.</i></returns>
        private VulkanSwapchain CreateSwapchain(in SwapchainBuildInfo buildInfo)
        {
            _logger.Debug(
                LogCategory,
                LogContext,
                "Creating swapchain resource."
                );

            VulkanSwapchain swapchain = new(
                _vkApi,
                _vkDevice,
                _khrSwapchain,
                _logger
                );

            swapchain.Build(buildInfo);

            _logger.Debug(
                LogCategory,
                LogContext,
                "Swapchain resource created."
                );

            return swapchain;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // QUERY BUILD INFO
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Queries physical GPU surface capabilities, formats, and present modes to form a build parameter snapshot.
        /// </summary>
        /// <param name="previousSwapchain">⛓️ <i>Previous swapchain handle used for driver allocation optimizations.</i></param>
        /// <returns>📦 <i>Immutable snapshot of all swapchain construction parameters.</i></returns>
        /// <exception cref="InvalidOperationException">
        ///     💥 Thrown when physical surface capabilities, formats, or present modes fail to query or return empty.
        /// </exception>
        private SwapchainBuildInfo QueryBuildInfo(
            SwapchainKHR previousSwapchain
            )
        {
            _logger.Debug(
                LogCategory,
                LogContext,
                "Querying swapchain surface capabilities."
                );

            Result capResult = _khrSurface.GetPhysicalDeviceSurfaceCapabilities(
                _vkPhysicalDevice,
                _vkSurface,
                out SurfaceCapabilitiesKHR caps
                );

            if (capResult != Result.Success)
            {
                _logger.Error(
                    LogCategory,
                    LogContext,
                    $"Surface capability query failed: {capResult}"
                    );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Failed to query surface capabilities: {capResult}"
                    );
            }

            // ═══ Query surface formats
            uint formatCount = 0;

            _khrSurface.GetPhysicalDeviceSurfaceFormats(
                _vkPhysicalDevice,
                _vkSurface,
                ref formatCount,
                null
                );

            if (formatCount == 0)
            {
                _logger.Error(
                    LogCategory,
                    LogContext,
                    "Surface returned zero formats."
                    );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} No Vulkan surface formats available."
                    );
            }

            SurfaceFormatKHR[] formats = new SurfaceFormatKHR[formatCount];

            fixed (SurfaceFormatKHR* pFormats = formats)
                _khrSurface.GetPhysicalDeviceSurfaceFormats(
                    _vkPhysicalDevice,
                    _vkSurface,
                    ref formatCount,
                    pFormats
                    );

            // ═══ Query present modes
            uint modeCount = 0;
            _khrSurface.GetPhysicalDeviceSurfacePresentModes(_vkPhysicalDevice,
                _vkSurface,
                ref modeCount,
                null
            );

            if (modeCount == 0)
            {
                _logger.Error(
                    LogCategory,
                    LogContext,
                    "Surface returned zero present modes."
                    );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} No Vulkan present modes available."
                    );
            }

            PresentModeKHR[] presentModes = new PresentModeKHR[modeCount];

            fixed (PresentModeKHR* pModes = presentModes)
                _khrSurface.GetPhysicalDeviceSurfacePresentModes(
                    _vkPhysicalDevice,
                    _vkSurface,
                    ref modeCount,
                    pModes
                    );

            _logger.Debug(
                LogCategory,
                LogContext,
                $"Queried {formatCount} formats and {modeCount} present modes."
                );

            return new SwapchainBuildInfo
            {
                Capabilities   = caps,
                Formats        = formats,
                PresentModes   = presentModes,

                Surface        = _vkSurface,

                OldSwapchain   = previousSwapchain,

                FallbackWidth  = _pendingWidth,
                FallbackHeight = _pendingHeight,

                GraphicsFamily = _graphicsFamily,
                PresentFamily  = _presentFamily,
                VSync          = _vSync
            };
        }
    }
}
