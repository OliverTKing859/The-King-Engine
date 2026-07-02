using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.KHR;

using System;
using System.Runtime.InteropServices;

using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Window.Handle;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkSurface
{
    /// <summary>
    ///     Creates and manages a Vulkan presentation surface
    ///     (<c>SurfaceKHR</c>).
    ///
    ///     The surface acts as the connection between a native
    ///     operating system window and the Vulkan presentation system,
    ///     allowing rendered images to be displayed on screen.
    /// </summary>
    /// <remarks>
    ///     Supports Windows (Win32) via <c>vkCreateWin32SurfaceKHR</c>.
    ///     The structure is prepared for future platform extensions (X11, Wayland).
    ///     Does not contain rendering or swapchain logic.
    /// </remarks>
    internal sealed unsafe class VulkanSurface : IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        // ═══ Logging Context
        private static readonly string      LogContext  = "Surface";

        // ═══ Silk.NET Vulkan API reference
        private readonly Vk       vkApi;
        // ═══ Vulkan instance owning this surface
        private readonly Instance vkInstance;

        // ═══ Loaded KHR surface extension used for surface management
        private readonly KhrSurface khrSurface;

        // ═══ Disposal guard
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════
        // PUBLIC PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Gets the native <c>SurfaceKHR</c> handle owned by this instance.
        ///     Valid until <see cref="Dispose"/> is called.
        /// </summary>
        public SurfaceKHR Handle { get; private set; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new instance of the <see cref="VulkanSurface"/> class
        ///     and creates a <c>VkSurfaceKHR</c> from the provided native window handle.
        /// </summary>
        /// <param name="vkApi">The active <see cref="Vk"/> API entry point.</param>
        /// <param name="vkInstance">The Vulkan instance to associate the surface with.</param>
        /// <param name="nativeWindow">The platform-specific native window handle.</param>
        /// <param name="logger">The engine logger for diagnostics.</param>
        /// <exception cref="PlatformNotSupportedException">
        ///     Thrown when the current platform is not supported.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when the <c>VK_KHR_surface</c> extension is not available.
        /// </exception>
        public VulkanSurface(
            Vk                  vkApi,
            Instance            vkInstance,
            INativeWindowHandle nativeWindow,
            ILogger             logger
            )
        {
            this.vkApi      = vkApi;
            this.vkInstance = vkInstance;
            this.logger     = logger;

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

            this.khrSurface = khrSurface;

            Handle = CreateSurface(nativeWindow);

            logger.Info(
                LogCategory,
                LogContext,
                "Vulkan Surface created successfully."
            );
        }

        // ════════════════════════════════════════════════════════════
        // SURFACE CREATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Dispatches surface creation to the appropriate platform-specific path.
        /// </summary>
        /// <param name="nativeWindow">The native window handle to create the surface from.</param>
        /// <returns>The created <see cref="SurfaceKHR"/>.</returns>
        private SurfaceKHR CreateSurface(INativeWindowHandle nativeWindow)
        {
            // ═══ Dispatch to the platform-specific surface implementation
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                return CreateWin32Surface(nativeWindow);
            }

            // ═══ TODO FUTURE: Other Platforms
            // ═══ Structure prepared for future platform extensions (X11, Wayland)

            logger.Error(
                LogCategory,
                LogContext,
                $"Vulkan surface creation is not supported on platform: {RuntimeInformation.OSDescription}"
            );

            throw new PlatformNotSupportedException(
                $"{LogCategory}:{LogContext} Vulkan surface creation is not supported on platform: {RuntimeInformation.OSDescription}");
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Creates a Win32 Vulkan surface using <c>vkCreateWin32SurfaceKHR</c>.
        /// </summary>
        /// <param name="nativeWindow">The native window handle containing <c>HWND</c> and <c>HINSTANCE</c>.</param>
        /// <returns>The created <see cref="SurfaceKHR"/>.</returns>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when <c>VK_KHR_win32_surface</c> is not available or surface creation fails.
        /// </exception>
        private SurfaceKHR CreateWin32Surface(INativeWindowHandle nativeWindow)
        {
            // ═══ Load the Win32 surface extension required for HWND presentation
            if (!vkApi.TryGetInstanceExtension(
                vkInstance,
                out KhrWin32Surface khrWin32Surface
                ))
            {
                logger.Error(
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
                logger.Error(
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
                vkInstance,
                in createInfoKHR,
                null,
                out surface
                );

            if (result is not Result.Success)
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    $"Failed to create Win32 Vulkan surface. Vulkan result: {result}"
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Failed to create Win32 Vulkan surface. Vulkan result: {result}"
                );
            }

            logger.Debug(
                LogCategory,
                LogContext,
                "Win32 Vulkan surface created."
            );

            return surface;
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Dispose()
        {
            if (isDisposed)
                return;

            if (Handle.Handle != 0)
            {
                // ═══ Destroy the VkSurfaceKHR handle via the KHR extension
                khrSurface.DestroySurface(
                    vkInstance,
                    Handle,
                    null
                );

                Handle = default;
            }

            isDisposed = true;

            logger.Debug(
                LogCategory,
                LogContext,
                "Vulkan surface destroyed."
            );
        }
    }
}
