using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.KHR;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Infrastructure.Graphics.Presentation.Targets;

using TKingEngine.Neutral.Graphics.Presentation;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkSurface
{
    /// <summary>
    ///     🪞 <b>Vulkan presentation surface wrapper</b> responsible for creating
    ///     and managing the lifetime of a native Vulkan <c>VkSurfaceKHR</c> handle.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <b>VulkanSurface</b> encapsulates the creation and destruction of a native <c>VkSurfaceKHR</c> handle.
    ///         Converts a platform-specific <see cref="INativePresentationTarget"/> into a Vulkan presentation surface
    ///         required for swapchain creation. The created surface acts as the presentation target used by Vulkan
    ///         swapchains and presentation queues.
    ///     </para>
    ///     <para>
    ///         The creation workflow dispatches on the concrete target type:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="CreateSurface"/></term>
    ///                 <description>🛠️ <i>Pattern-matches the native target type and routes to the platform handler.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="CreateWin32Surface"/></term>
    ///                 <description>🪟 <i>Instantiates a Win32 surface handle via <c>VK_KHR_win32_surface</c>.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         ⚠️ <i>Lifecycle Warning:</i> The surface lifetime is dependent on the parent Vulkan instance.
    ///         The surface must be destroyed before destroying the associated instance.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="INativePresentationTarget"/>
    ///         <seealso cref="Win32PresentationTarget"/>
    ///         <seealso cref="IDisposable"/>
    ///     </para>
    /// </remarks>
    internal sealed unsafe class VulkanSurface : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly        ILogger     _logger;

        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;

        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "Surface";

        /// <summary>🛠️ <i>Silk.NET Vulkan API entry point reference.</i></summary>
        private readonly Vk       _vkApi;

        /// <summary>🪢 <i>Parent Vulkan instance owning this surface handle.</i></summary>
        private readonly Instance _vkInstance;

        /// <summary>🗃️ <i>Loaded KHR surface extension dispatch table.</i></summary>
        private readonly KhrSurface _khrSurface;

        /// <summary>🚩 <i>Disposal status guard.</i></summary>
        private bool _isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🪞 Native Vulkan presentation surface handle owned by this instance.</summary>
        public SurfaceKHR Handle { get; private set; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="VulkanSurface"/> class and creates an operational native surface handle.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Validates required Vulkan surface extensions and creates a platform-specific
        ///         presentation surface from the supplied native window handle.
        ///     </para>
        /// </remarks>
        /// <param name="vkApi">🛠️ <i>Active Vulkan API entry point instance.</i></param>
        /// <param name="vkInstance">🪢 <i>Vulkan instance associated with the surface lifetime.</i></param>
        /// <param name="nativeTarget">🪟 <i>Platform-specific native presentation target.</i></param>
        /// <param name="logger">🖨️ <i>Diagnostic logging provider.</i></param>
        /// <exception cref="NotSupportedException">
        ///     💥 Thrown when the target type has no registered Vulkan surface creation handler.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        ///     💥 Thrown when the required <c>VK_KHR_surface</c> extension is missing on the instance.
        /// </exception>
        /// <exception cref="ArgumentNullException">
        ///     Thrown when required dependencies are null.
        /// </exception>
        public VulkanSurface(
            Vk                        vkApi,
            Instance                  vkInstance,
            INativePresentationTarget nativeTarget,
            ILogger                   logger
            )
        {
            this._vkApi      = vkApi;
            this._vkInstance = vkInstance;
            this._logger     = logger;

            if(!vkApi.TryGetInstanceExtension(
                vkInstance,
                out KhrSurface khrSurface
                ))
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    "VK_KHR_surface extension is not available on this instance."
                    );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} VK_KHR_surface extension is not available on this instance."
                    );
            }

            this._khrSurface = khrSurface;

            Handle = CreateSurface(nativeTarget);

            logger.Info(
                LogCategory,
                LogContext,
                "Vulkan Surface created successfully."
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Destroys the underlying native <see cref="SurfaceKHR"/> handle and releases associated surface resources.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Safely invokes <c>DestroySurface</c> on the KHR surface extension dispatch table if the handle is valid.
        ///         Guarantees idempotent execution through internal state protection.
        ///     </para>
        /// </remarks>
        public void Dispose()
        {
            if (_isDisposed)
                return;

            if (Handle.Handle != 0)
            {
                // ═══ Destroy the VkSurfaceKHR handle via the KHR extension
                _khrSurface.DestroySurface(
                    _vkInstance,
                    Handle,
                    null
                    );

                Handle = default;
            }

            _isDisposed = true;

            _logger.Debug(
                LogCategory,
                LogContext,
                "Vulkan surface destroyed."
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SURFACE CREATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🛠️ Dispatches surface creation by pattern-matching the concrete <see cref="INativePresentationTarget"/> type.
        /// </summary>
        /// <param name="nativeTarget">🪟 <i>Platform-specific native presentation target.</i></param>
        /// <returns>🪞 <i>The newly constructed <see cref="SurfaceKHR"/> handle.</i></returns>
        /// <exception cref="NotSupportedException">
        ///     💥 Thrown when the target type has no registered Vulkan surface creation handler.
        /// </exception>
        private SurfaceKHR CreateSurface(INativePresentationTarget nativeTarget)
        {
            if (nativeTarget is Win32PresentationTarget win32)
                return CreateWin32Surface(win32);

            // ═══ TODO FUTURE: Add X11PresentationTarget and WaylandPresentationTarget cases here

            _logger.Error(
                LogCategory,
                LogContext,
                $"Vulkan surface creation is not supported for presentation target type: {nativeTarget.GetType().Name}"
                );

            throw new NotSupportedException(
                $"{LogCategory}:{LogContext} Vulkan surface creation is not supported for presentation target type: {nativeTarget.GetType().Name}"
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CREATE WIN32 SURFACE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🪟 Allocates a Win32-specific Vulkan surface using <c>vkCreateWin32SurfaceKHR</c>.
        /// </summary>
        /// <param name="target">🪟 <i>Win32 presentation target providing the validated <c>HWND</c> and <c>HINSTANCE</c>.</i></param>
        /// <returns>🪞 <i>The allocated Win32 <see cref="SurfaceKHR"/> handle.</i></returns>
        /// <exception cref="InvalidOperationException">
        ///     💥 Thrown when <c>VK_KHR_win32_surface</c> is missing or surface creation fails.
        /// </exception>
        private SurfaceKHR CreateWin32Surface(Win32PresentationTarget target)
        {
            // ═══ Load the Win32 surface extension required for HWND presentation
            if (!_vkApi.TryGetInstanceExtension(
                _vkInstance,
                out KhrWin32Surface khrWin32Surface
                ))
            {
                _logger.Error(
                    LogCategory,
                    LogContext,
                    "VK_KHR_win32_surface extension is not available." +
                    "Ensure it is included in the instance extension list."

                    );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} VK_KHR_win32_surface extension is not available. " +
                    $"{LogCategory}:{LogContext} Ensure it is included in the instance extension list."
                    );
            }

            // ═══ HWND and HINSTANCE are guaranteed non-zero by Win32PresentationTarget construction
            var createInfoKHR = new Win32SurfaceCreateInfoKHR
            {
                SType     = StructureType.Win32SurfaceCreateInfoKhr,
                Hwnd      = target.Hwnd,
                Hinstance = target.HInstance
            };

            SurfaceKHR surface;

            Result result = khrWin32Surface.CreateWin32Surface(
                _vkInstance,
                in createInfoKHR,
                null,
                out surface
                );

            if (result is not Result.Success)
            {
                _logger.Error(
                    LogCategory,
                    LogContext,
                    $"Failed to create Win32 Vulkan surface. Vulkan result: {result}"
                    );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Failed to create Win32 Vulkan surface. Vulkan result: {result}"
                    );
            }

            _logger.Debug(
                LogCategory,
                LogContext,
                "Win32 Vulkan surface created."
                );

            return surface;
        }
    }
}
