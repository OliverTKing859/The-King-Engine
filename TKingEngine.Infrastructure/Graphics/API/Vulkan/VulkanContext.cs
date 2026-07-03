using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.KHR;

using System;
using System.IO;

using TKingEngine.Abstractions.Core.Event;
using TKingEngine.Abstractions.Core.Frame;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Window.Handle;

using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCommand.VkCommandBuffer;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCommand.VkCommandPool;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCommand.VkCommandRecorder;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDevice.VkDeviceContext;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDevice.VkPhysicalLogicalDevice;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkPipeline.VkGraphicsPipeline;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkRender.VkRenderer;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkRender.VkRendererResources;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkResource.VkScene;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkSurface;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VKSwapchain.VkSwapchainManager;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkSynchronization;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan
{
    /// <summary>
    ///     Composition root for all Vulkan runtime objects.
    /// </summary>
    /// <remarks>
    ///     Wires together the existing Vulkan subsystems in the correct
    ///     construction order and exposes a minimal frame-rendering API to
    ///     <see cref="VulkanBackend"/>.
    ///
    ///     This class is the ONLY place where individual Vulkan subsystems are
    ///     instantiated.  It does not contain any Vulkan logic itself — it only
    ///     connects existing components.
    ///
    ///     Construction order (must be preserved for correct resource lifetimes):
    ///       1. VulkanContext        — VkInstance + DebugMessenger
    ///       2. VulkanSurface        — VkSurfaceKHR
    ///       3. VulkanDeviceContext  — physical/logical device, queues
    ///       4. VulkanSwapchainManager
    ///       5. VulkanCommandPool
    ///       6. VulkanCommandBuffer
    ///       7. VulkanCommandRecorder
    ///       8. VulkanSynchronization
    ///       9. Initial swapchain build  → render pass handle
    ///      10. VulkanGraphicsPipeline
    ///      11. VulkanScene
    ///      12. VulkanRendererResources  (data container, no ownership)
    ///      13. KhrSwapchain extension   (for VulkanRenderer)
    ///      14. VulkanRenderer
    ///
    ///     Disposal is performed in reverse order.
    ///
    ///     Layer: TKingEngine.Infrastructure (Vulkan integration seam)
    /// </remarks>
    internal sealed unsafe class VulkanContext :
        IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        // ═══ Logging Context
        private static readonly string      LogContext  = "CoreContext";

        // ═══ Owned Vulkan subsystems (dispose in reverse construction order)
        private readonly VulkanDeviceContext          vkContext;
        private readonly VulkanSurface                vkSurface;
        private readonly VulkanPhysicalLogicalDevice  vkDevice;
        private readonly VulkanSwapchainManager       vkSwapchain;
        private readonly VulkanCommandPool            vkCommandPool;
        private readonly VulkanCommandBuffer          vkCommandBuffer;
        private readonly VulkanCommandRecorder        vkCommandRecorder;
        private readonly VulkanSynchronization        vkSynchronization;
        private readonly VulkanGraphicsPipeline       vkGraphicsPipeline;
        private readonly VulkanScene                  vkScene;

        // ═══ Per-frame renderer (stateless apart from currentFrame index)
        private readonly VulkanRenderer renderer;

        // ═══ Disposal guard
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTION CONSTANTS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Fallback dimensions passed to the swapchain manager on startup.
        ///     The first window-resize event replaces these with the real values.
        /// </summary>
        private const uint DefaultWidth  = 1280;
        private const uint DefaultHeight = 720;

        /// <summary>
        ///     SPIR-V shader paths relative to the application working directory.
        ///     These files must be copied to the output folder by the build system.
        /// </summary>
        private const string VertexShaderPath   = "Graphics/API/Vulkan/Assets/Shaders/Triangle/triangle.vert.spv";
        private const string FragmentShaderPath = "Graphics/API/Vulkan/Assets/Shaders/Triangle/triangle.frag.spv";

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Constructs and wires all Vulkan subsystems.
        ///     GPU resources are allocated here — call only once per backend lifetime.
        /// </summary>
        public VulkanContext(
            ILogger             logger,
            INativeWindowHandle nativeWindowHandle,
            IEventBus           eventBus
            )
        {
            this.logger = logger;

            vkContext
                = new VulkanDeviceContext(logger);

            vkSurface
                = new VulkanSurface(
                vkContext.Api,
                vkContext.Instance.Handle,
                nativeWindowHandle,
                logger
            );

            vkDevice
                = new VulkanPhysicalLogicalDevice(
                vkContext.Api,
                vkContext.Instance.Handle,
                vkSurface.Handle,
                logger
            );

            vkSwapchain
                = new VulkanSwapchainManager(
                vkContext.Api,
                vkContext.Instance.Handle,
                vkDevice.PhysicalDevice,
                vkDevice.LogicalDevice,
                vkSurface.Handle,
                vkDevice.GraphicsFamily,
                vkDevice.PresentFamily,
                eventBus,
                logger,
                DefaultWidth,
                DefaultHeight
            );

            vkCommandPool
                = new VulkanCommandPool(
                vkContext.Api,
                vkDevice.LogicalDevice,
                vkDevice.GraphicsFamily,
                logger
            );

            vkCommandBuffer
                = new VulkanCommandBuffer(
                vkContext.Api,
                vkDevice.LogicalDevice,
                vkCommandPool.Handle,
                logger
            );

            vkCommandRecorder
                = new VulkanCommandRecorder(
                vkContext.Api,
                logger
            );

            vkSynchronization
                = new VulkanSynchronization(
                vkContext.Api,
                vkDevice.LogicalDevice,
                logger
            );

            vkSwapchain.EnsureSwapchain();

            RenderPass initialRenderPass; 
            
            if (vkSwapchain.Swapchain?.RenderPass?.Handle != null)
            {
                initialRenderPass = vkSwapchain.Swapchain.RenderPass.Handle;
            }
            else
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    "Initial swapchain build succeeded " +
                    "but RenderPass handle is null. Engine state is inconsistent."
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Initial swapchain build succeeded " +
                    "but RenderPass handle is null. Engine state is inconsistent."
                );
            }

            ShaderModule vertShader = LoadShaderModule(VertexShaderPath);
            ShaderModule fragShader = LoadShaderModule(FragmentShaderPath);

            vkGraphicsPipeline = new VulkanGraphicsPipeline(
                vkContext.Api,
                vkDevice.LogicalDevice,
                initialRenderPass,
                vertShader,
                fragShader,
                logger
            );

            DestroyShaderModule(vertShader);
            DestroyShaderModule(fragShader);

            vkScene
                = new VulkanScene(
                vkContext.Api,
                vkDevice.LogicalDevice,
                vkDevice.PhysicalDevice,
                logger
            );

            var resources
                = new VulkanRendererResources(
                vkContext,
                vkSurface,
                vkDevice,
                vkSwapchain,
                vkCommandPool,
                vkCommandBuffer,
                vkCommandRecorder,
                vkSynchronization,
                vkGraphicsPipeline,
                vkScene
            );

            if (!vkContext.Api.TryGetDeviceExtension(
                vkContext.Instance.Handle,
                vkDevice.LogicalDevice,
                out KhrSwapchain khrSwapchain))
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    "VK_KHR_swapchain device extension " +
                    "is unavailable on the selected device."
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} VK_KHR_swapchain device extension " +
                    "is unavailable on the selected device."
                );
            }

            renderer
                = new VulkanRenderer(
                vkContext.Api,
                vkDevice.LogicalDevice,
                vkDevice.GraphicsQueue,
                vkDevice.PresentQueue,
                khrSwapchain,
                vkSwapchain,
                vkCommandBuffer,
                vkCommandRecorder,
                vkSynchronization,
                vkGraphicsPipeline,
                vkScene,
                logger
            );

            logger.Info(
                LogCategory,
                LogContext,
                "VulkanCoreContext ready."
            );
        }

        // ════════════════════════════════════════════════════════════
        // PUBLIC API  —  consumed by VulkanBackend only
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Executes one complete Vulkan render frame (Acquire → Record → Submit → Present).
        ///     The <paramref name="frameContext"/> carries engine-level timing; GPU resources
        ///     are managed internally.
        /// </summary>
        public void Render(
            FrameContext frameContext
            )
        {
            // FrameContext data (FrameId, DeltaTime) is available here for future use,
            // e.g. per-frame uniform buffer updates.
            renderer.RenderFrame();
        }

        /// <summary>
        ///     Marks the swapchain as dirty with the new target size.
        ///     Actual GPU recreation is deferred to the next safe frame boundary via
        ///     <see cref="VulkanSwapchainManager.EnsureSwapchain"/>.
        /// </summary>
        public void RecreateSwapchain(
            uint width = DefaultWidth,
            uint height = DefaultHeight
            )
        {
            vkSwapchain.OnSwapchainInvalidated(
                width,
                height
            );
        }

        // ════════════════════════════════════════════════════════════
        // SHADER HELPERS
        // ════════════════════════════════════════════════════════════
        private ShaderModule LoadShaderModule(
            string path
            )
        {
            if (!File.Exists(path))
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    $"SPIR-V shader not found: '{path}'." +
                    "Ensure compiled shader files are copied to the output directory."
                );

                throw new FileNotFoundException(
                    $"{LogCategory}:{LogContext} SPIR-V shader not found: '{path}'. " +
                    "Ensure compiled shader files are copied to the output directory.",
                    path
                );
            }

            byte[] code = File.ReadAllBytes(
                path
            );

            fixed (byte* codePtr = code)
            {
                var createInfo = new ShaderModuleCreateInfo
                {
                    SType    = StructureType.ShaderModuleCreateInfo,
                    CodeSize = (nuint)code.Length,
                    PCode    = (uint*)codePtr
                };

                Result result = vkContext.Api.CreateShaderModule(
                    vkDevice.LogicalDevice,
                    &createInfo,
                    null,
                    out ShaderModule module
                );

                if (result != Result.Success)
                {
                    logger.Error(
                        LogCategory,
                        LogContext,
                        $"vkCreateShaderModule failed for '{path}'. Result: {result}"
                    );

                    throw new InvalidOperationException(
                        $"{LogCategory}:{LogContext} vkCreateShaderModule failed " +
                        $"for '{path}'. Result: {result}"
                    );
                }

                logger.Debug(
                    LogCategory,
                    LogContext,
                    $"Shader module loaded: '{path}'"
                );

                return module;
            }
        }

        private void DestroyShaderModule(
            ShaderModule module
            )
        {
            if (module.Handle != 0)
            {
                vkContext.Api.DestroyShaderModule(
                    vkDevice.LogicalDevice,
                    module,
                    null
                );
            }
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Dispose()
        {
            if (isDisposed) return;
            isDisposed = true;

            logger.Info(
                LogCategory,
                LogContext,
                "Disposing VulkanCoreContext..."
            );

            // Block the CPU until all GPU work is complete before releasing resources.
            vkContext.Api.DeviceWaitIdle(
                vkDevice.LogicalDevice
            );

            // Dispose in strict reverse construction order.
            vkScene.Dispose();
            vkGraphicsPipeline.Dispose();
            vkSynchronization.Dispose();
            vkCommandBuffer.Dispose();
            vkCommandPool.Dispose();
            vkSwapchain.Dispose();
            vkDevice.Dispose();
            vkSurface.Dispose();
            vkContext.Dispose();

            logger.Info(
                LogCategory,
                LogContext,
                "VulkanCoreContext disposed."
            );
        }

    }
}
