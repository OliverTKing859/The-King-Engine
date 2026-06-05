using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.KHR;

using System;
using System.Runtime.InteropServices;

using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Abstractions.Engine.Infrastructure.Window.Handle;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.Core.Surface
{
    /// <summary>
    /// Manages the creation and lifetime of a Vulkan surface (<c>SurfaceKHR</c>).
    /// Translates a platform-specific native window handle into a Vulkan-compatible surface.
    /// </summary>
    /// <remarks>
    /// Supports Windows (Win32) via <c>vkCreateWin32SurfaceKHR</c>.
    /// The structure is prepared for future platform extensions (X11, Wayland).
    /// Does not contain rendering or swapchain logic.
    /// </remarks>
    public sealed unsafe class VulkanSurface : IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Silk.NET Vulkan API reference
        private readonly Vk vkApi;
        // ═══ Vulkan instance owning this surface
        private readonly Silk.NET.Vulkan.Instance vkInstance;

        // ═══ KHR surface extension for surface destruction
        private readonly KhrSurface khrSurface;

        // ═══ Engine logger
        private readonly ILogger logger;

        // ═══ Disposal guard
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════
        // PUBLIC PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the native <c>SurfaceKHR</c> handle created for the target window.
        /// </summary>
        public SurfaceKHR Handle { get; private set; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new instance of the <see cref="VulkanSurface"/> class
        /// and creates a <c>VkSurfaceKHR</c> from the provided native window handle.
        /// </summary>
        /// <param name="vkApi">The active <see cref="Vk"/> API entry point.</param>
        /// <param name="vkInstance">The Vulkan instance to associate the surface with.</param>
        /// <param name="nativeWindow">The platform-specific native window handle.</param>
        /// <param name="logger">The engine logger for diagnostics.</param>
        /// <exception cref="PlatformNotSupportedException">
        /// Thrown when the current platform is not supported.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the <c>VK_KHR_surface</c> extension is not available.
        /// </exception>
        public VulkanSurface(
            Vk vkApi,
            Silk.NET.Vulkan.Instance vkInstance,
            INativeWindowHandle nativeWindow,
            ILogger logger
            )
        {
            this.vkApi      = vkApi;
            this.vkInstance = vkInstance;
            this.logger     = logger;

            if(!vkApi.TryGetInstanceExtension(vkInstance, out KhrSurface khrSurface))
            {
                throw new InvalidOperationException(
                    "VK_KHR_surface extension is not available on this instance.");
            }

            this.khrSurface = khrSurface;

            Handle = CreateSurface(nativeWindow);

            logger.Info("VULKAN:Surface", "Vulkan Surface created successfully.");
        }

        // ════════════════════════════════════════════════════════════
        // SURFACE CREATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Dispatches surface creation to the appropriate platform-specific path.
        /// </summary>
        /// <param name="nativeWindow">The native window handle to create the surface from.</param>
        /// <returns>The created <see cref="SurfaceKHR"/>.</returns>
        private SurfaceKHR CreateSurface(INativeWindowHandle nativeWindow)
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                return CreateWin32Surface(nativeWindow);
            }

            // ═══ TODO FUTURE: Other Platforms
            // ═══ Structure prepared for future platform extensions (X11, Wayland)
            throw new PlatformNotSupportedException(
                $"Vulkan surface creation is not supported on platform: {RuntimeInformation.OSDescription}");
        }

        /// <summary>
        /// Creates a Win32 Vulkan surface using <c>vkCreateWin32SurfaceKHR</c>.
        /// </summary>
        /// <param name="nativeWindow">The native window handle containing <c>HWND</c> and <c>HINSTANCE</c>.</param>
        /// <returns>The created <see cref="SurfaceKHR"/>.</returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when <c>VK_KHR_win32_surface</c> is not available or surface creation fails.
        /// </exception>
        private SurfaceKHR CreateWin32Surface(INativeWindowHandle nativeWindow)
        {
            if (!vkApi.TryGetInstanceExtension(vkInstance, out KhrWin32Surface khrWin32Surface))
            {
                throw new InvalidOperationException(
                    "VK_KHR_win32_surface extension is not available. " +
                    "Ensure it is included in the instance extension list.");
            }

            if (nativeWindow.Hwnd is null || nativeWindow.HInstance is null)
            {
                throw new InvalidOperationException(
                    "Native Win32 window handle is missing (HWND or HINSTANCE).");
            }

            var createInfoKHR = new Win32SurfaceCreateInfoKHR
            {
                SType = StructureType.Win32SurfaceCreateInfoKhr,
                Hwnd = (nint)nativeWindow.Hwnd.Value,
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
                throw new InvalidOperationException($"Failed to create Win32 Vulkan surface. Vulkan result: {result}");
            }

            logger.Debug("VULKAN:Surface", "Win32 Vulkan surface created.");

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
                khrSurface.DestroySurface(vkInstance, Handle, null);
            }

            isDisposed = true;

            logger.Debug("VULKAN:Surface", "Vulkan surface destroyed.");
        }
    }
}
