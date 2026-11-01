using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.KHR;

using System.Runtime.InteropServices;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Graphics.Presentation;

namespace TKingEngine.Graphics.Integration.Vulkan.VkSurface
{
    /// <summary>
    ///     🪞 <b>Vulkan presentation surface wrapper</b> responsible for creating
    ///     and managing the lifetime of a native Vulkan <c>VkSurfaceKHR</c> handle.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <b>VulkanSurface</b> encapsulates the creation and destruction of a native <c>VkSurfaceKHR</c> handle.
    ///         Converts platform-specific native window handles into a Vulkan presentation surface required for swapchain creation,
    ///         The created surface acts as the presentation target used by Vulkan swapchains and presentation queues.
    ///     </para>
    ///     <para>
    ///         The creation workflow is dispatched through platform-specific initialization routines:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="CreateSurface"/></term>
    ///                 <description>🛠️ <i>Evaluates host OS platform constraints and routes execution.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="CreateWin32Surface"/></term>
    ///                 <description>🪟 <i>Instantiates native Win32 surface handles via <c>VK_KHR_win32_surface</c>.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         ⚠️ <i>Lifecycle Warning:</i> The surface lifetime is dependent on the parent Vulkan instance.
    ///         The surface must be destroyed before destroying the associated instance.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="GraphicsNativeWindowHandle"/>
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
        /// <param name="window">🪟 <i>Platform-specific native window handle container.</i></param>
        /// <param name="logger">🖨️ <i>Diagnostic logging provider.</i></param>
        /// <exception cref="PlatformNotSupportedException">
        ///     💥 Thrown when execution occurs on an unsupported operating system platform.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        ///     💥 Thrown when the required <c>VK_KHR_surface</c> extension is missing on the instance.
        /// </exception>
        /// <exception cref="ArgumentNullException">
        ///     Thrown when required dependencies are null.
        /// </exception>
        public VulkanSurface(
            Vk                         vkApi,
            Instance                   vkInstance,
            GraphicsNativeWindowHandle nativeWindow,
            ILogger                    logger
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
                    $"{LogCategory}:{LogContext} VK_KHR_surface extension is not available on this instance.");
            }

            this._khrSurface = khrSurface;

            Handle = CreateSurface(nativeWindow);

            logger.Info(
                LogCategory,
                LogContext,
                "Vulkan Surface created successfully."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SURFACE CREATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🛠️ Evaluates host platform runtime environments and dispatches creation to platform-specific extension handlers.
        /// </summary>
        /// <param name="nativeWindow">🪟 <i>Native window handle containing platform-specific window references.</i></param>
        /// <returns>🪞 <i>The newly constructed <see cref="SurfaceKHR"/> handle.</i></returns>
        /// <exception cref="PlatformNotSupportedException">
        ///     💥 Thrown when the current runtime platform lacks native Vulkan presentation support.
        /// </exception>
        private SurfaceKHR CreateSurface(GraphicsNativeWindowHandle nativeWindow)
        {
            // ═══ Dispatch to the platform-specific surface implementation
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                return CreateWin32Surface(nativeWindow);
            }

            // ═══ TODO FUTURE: Other Platforms
            // ═══ Structure prepared for future platform extensions (X11, Wayland)

            _logger.Error(
                LogCategory,
                LogContext,
                $"Vulkan surface creation is not supported on platform: {RuntimeInformation.OSDescription}"
            );

            throw new PlatformNotSupportedException(
                $"{LogCategory}:{LogContext} Vulkan surface creation is not supported on platform: {RuntimeInformation.OSDescription}");
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CREATE WIN32 SURFACE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🪟 Allocates a Win32-specific Vulkan surface using <c>vkCreateWin32SurfaceKHR</c>.
        /// </summary>
        /// <param name="nativeWindow">🪟 <i>Native window container containing valid <c>HWND</c> and <c>HINSTANCE</c> handles.</i></param>
        /// <returns>🪞 <i>The allocated Win32 <see cref="SurfaceKHR"/> handle.</i></returns>
        /// <exception cref="InvalidOperationException">
        ///     💥 Thrown when <c>VK_KHR_win32_surface</c> is missing or window handles are uninitialized.
        /// </exception>
        private SurfaceKHR CreateWin32Surface(GraphicsNativeWindowHandle nativeWindow)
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

            // ═══ Win32 surface creation requires both HWND and HINSTANCE
            if (nativeWindow.Hwnd is null || nativeWindow.HInstance is null)
            {
                _logger.Error(
                    LogCategory,
                    LogContext,
                    "Native Win32 window handle is missing (HWND or HINSTANCE)."
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Native Win32 window handle is missing (HWND or HINSTANCE)."
                );
            }

            // ═══ Configure Win32 window information for Vulkan surface creation
            var createInfoKHR = new Win32SurfaceCreateInfoKHR
            {
                SType     = StructureType.Win32SurfaceCreateInfoKhr,
                Hwnd      = (nint)nativeWindow.Hwnd.Value,
                Hinstance = (nint)nativeWindow.HInstance.Value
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
    }
}
