using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.KHR;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Graphics.API.SilkNet.Vulkan.Settings;
using TKingEngine.Graphics.API.SilkNet.Vulkan.VkCommand.VkCommandBuffer;
using TKingEngine.Graphics.API.SilkNet.Vulkan.VkCommand.VkCommandPool;
using TKingEngine.Graphics.API.SilkNet.Vulkan.VkCommand.VkCommandRecorder;
using TKingEngine.Graphics.API.SilkNet.Vulkan.VkDevice.VkDeviceContext;
using TKingEngine.Graphics.API.SilkNet.Vulkan.VkDevice.VkPhysicalDevice;
using TKingEngine.Graphics.API.SilkNet.Vulkan.VkPipeline.VkGraphicsPipeline;
using TKingEngine.Graphics.API.SilkNet.Vulkan.VkRender.VkRenderer;
using TKingEngine.Graphics.API.SilkNet.Vulkan.VkResource.VkScene;
using TKingEngine.Graphics.API.SilkNet.Vulkan.VKShader;
using TKingEngine.Graphics.API.SilkNet.Vulkan.VkSurface;
using TKingEngine.Graphics.API.SilkNet.Vulkan.VKSwapchain.VkSwapchainManager;
using TKingEngine.Graphics.API.SilkNet.Vulkan.VkSynchronization;
using TKingEngine.Graphics.Data;
using TKingEngine.Internal.Graphics.Config;
using InternalShaderModule = TKingEngine.Internal.Graphics.Shader.ShaderBinary;

namespace TKingEngine.Graphics.API.SilkNet.Vulkan
{
    /// <summary>
    ///     🏗️ <b>Composition root</b> for all Vulkan runtime objects. Wires subsystems and exposes frame rendering.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🧠 Instantiates and connects all individual Vulkan subsystems in strict construction order,
    ///         exposing a minimal API for <see cref="VulkanBackend"/> without containing raw Vulkan logic.
    ///     </para>
    ///     <para>
    ///         Subsystems are constructed in sequential order:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="VulkanDeviceContext"/></term>
    ///                 <description>🌋 <i>VkInstance and DebugMessenger setup.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="VulkanSurface"/></term>
    ///                 <description>🪞 <i>OS window surface connection (VkSurfaceKHR).</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="VulkanPhysicalLogicalDevice"/></term>
    ///                 <description>📼 <i>Physical and logical device selection and queues.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="VulkanSwapchainManager"/></term>
    ///                 <description>⛓️ <i>Swapchain initialization and recreation handler.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="VulkanCommandPool"/></term>
    ///                 <description>💾 <i>Command memory allocator for graphics queue.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="VulkanCommandBuffer"/></term>
    ///                 <description>📦 <i>Primary buffer allocation for frame rendering commands.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="VulkanCommandRecorder"/></term>
    ///                 <description>📹 <i>GPU command recorder utility.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="VulkanSynchronization"/></term>
    ///                 <description>🔄️ <i>Frame synchronization primitives (Fences, Semaphores).</i></description>
    ///             </item>
    ///             <item>
    ///                 <term>Swapchain RenderPass</term>
    ///                 <description>🛣️ <i>Initial render pass configuration from swapchain.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="VulkanGraphicsPipeline"/></term>
    ///                 <description>🐍 <i>Graphics pipeline and shader state binding.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="VulkanScene"/></term>
    ///                 <description>🌄 <i>Scene geometry and vertex buffers.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="KhrSwapchain"/></term>
    ///                 <description>🗃️ <i>KHR swapchain device extension binding.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="VulkanRenderer"/></term>
    ///                 <description>🪄 <i>Per-frame orchestration renderer.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         ⚠️ Disposal MUST be executed in exact reverse construction order to ensure safe resource teardown.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="VulkanBackend"/>
    ///         <seealso cref="VulkanRenderer"/>
    ///         <seealso cref="VulkanSwapchainManager"/>
    ///     </para>
    /// </remarks>
    internal sealed unsafe class VulkanContext : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger instance.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category for Vulkan context.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        /// <summary>🧭 <i>Logging Context identifier.</i></summary>
        private static readonly string      LogContext  = nameof(VulkanContext);

        /// <summary>🌋 <i>Vulkan API instance and validation layer context.</i></summary>
        private readonly VulkanDeviceContext          vkContext;
        /// <summary>🪞 <i>Native window surface connection.</i></summary>
        private readonly VulkanSurface                vkSurface;
        /// <summary>📼 <i>Physical GPU and logical device representation.</i></summary>
        private readonly VulkanPhysicalLogicalDevice  vkDevice;
        /// <summary>⛓️ <i>Swapchain lifecycle and image presentation manager.</i></summary>
        private readonly VulkanSwapchainManager       vkSwapchain;
        /// <summary>💾 <i>Graphics command pool allocator.</i></summary>
        private readonly VulkanCommandPool            vkCommandPool;
        /// <summary>📦 <i>Primary command buffer container.</i></summary>
        private readonly VulkanCommandBuffer          vkCommandBuffer;
        /// <summary>📹 <i>GPU command recorder pipeline.</i></summary>
        private readonly VulkanCommandRecorder        vkCommandRecorder;
        /// <summary>🔄️ <i>Frame synchronization semaphores and fences.</i></summary>
        private readonly VulkanSynchronization        vkSynchronization;
        /// <summary>🐍 <i>Graphics pipeline layout and shader configuration.</i></summary>
        private readonly VulkanGraphicsPipeline       vkGraphicsPipeline;
        /// <summary>🌄 <i>Scene mesh data and GPU vertex allocation.</i></summary>
        private readonly VulkanScene                  vkScene;
        /// <summary>🪄 <i>Per-frame rendering execution pipeline.</i></summary>
        private readonly VulkanRenderer               vkRenderer;
        /// <summary>🔽 <i>Disposal guard status flag.</i></summary>
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTION CONSTANTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>💻 <i>Embedded resource name of the compiled vertex SPIR-V shader.</i></summary>
        private const string VertexShaderResource =
            "TKingEngine.Graphics.CyA.assets.base.shaders.triangle.triangle.vert.spv";
        /// <summary>💻 <i>Embedded resource name of the compiled fragment SPIR-V shader.</i></summary>
        private const string FragmentShaderResource =
            "TKingEngine.Graphics.CyA.assets.base.shaders.triangle.triangle.frag.spv";

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Constructs the complete Vulkan runtime graph by creating,
        ///     connecting, and initializing all required Vulkan subsystems.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Performs deterministic sequence initialization of device, surface, swapchain, pipeline,
        ///         and synchronization objects.
        ///     </para>
        ///     <para>
        ///         ⚠️ This constructor allocates underlying GPU resources and MUST be called only once per backend lifetime.
        ///     </para>
        /// </remarks>
        /// <param name="logger">🖨️ <i>Logging instance used for Vulkan diagnostic outputs.</i></param>
        /// <param name="surface">🪟 <i>Native target and initial extent for surface creation.</i></param>
        /// <param name="graphicsConfig">⚙️ <i>Backend-independent presentation configuration.</i></param>
        /// <param name="settings">📦 <i>Vulkan API and validation configuration.</i></param>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when initial render pass creation fails or when required device extensions are unavailable.
        /// </exception>
        public VulkanContext(
            ILogger              logger,
            GraphicsSurfaceInfo  surface,
            GraphicsConfig       graphicsConfig,
            VulkanSettings       settings,
            InternalShaderModule vertShader,
            InternalShaderModule fragShader
            )
        {
            this.logger = logger;

            vkContext = new VulkanDeviceContext(settings, logger);

            vkSurface = new VulkanSurface(
                vkContext.Api,
                vkContext.Instance.Handle,
                surface.NativeHandle,
                logger
            );

            vkDevice = new VulkanPhysicalLogicalDevice(
                vkContext.Api,
                vkContext.Instance.Handle,
                vkSurface.Handle,
                logger
            );

            vkSwapchain = new VulkanSwapchainManager(
                vkContext.Api,
                vkContext.Instance.Handle,
                vkDevice.PhysicalDevice,
                vkDevice.LogicalDevice,
                vkSurface.Handle,
                vkDevice.GraphicsFamily,
                vkDevice.PresentFamily,
                logger,
                surface.InitialExtent.Width,
                surface.InitialExtent.Height,
                graphicsConfig.VSync
            );

            vkCommandPool = new VulkanCommandPool(
                vkContext.Api,
                vkDevice.LogicalDevice,
                vkDevice.GraphicsFamily,
                logger
            );

            vkCommandBuffer = new VulkanCommandBuffer(
                vkContext.Api,
                vkDevice.LogicalDevice,
                vkCommandPool.Handle,
                logger
            );

            vkCommandRecorder = new VulkanCommandRecorder(
                vkContext.Api,
                logger
            );

            vkSynchronization = new VulkanSynchronization(
                vkContext.Api,
                vkDevice.LogicalDevice,
                logger
            );

            vkSwapchain.EnsureSwapchain();

            RenderPass initialRenderPass;

            if (vkSwapchain.Swapchain?.RenderPass?.Handle != null)
                initialRenderPass = vkSwapchain.Swapchain.RenderPass.Handle;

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

            using var vkVert = new VulkanShaderBinary(vkContext.Api, vkDevice.LogicalDevice, vertShader, logger);
            using var vkFrag = new VulkanShaderBinary(vkContext.Api, vkDevice.LogicalDevice, fragShader, logger);

            vkGraphicsPipeline = new VulkanGraphicsPipeline(
                vkContext.Api,
                vkDevice.LogicalDevice,
                initialRenderPass,
                vkVert.Handle,
                vkFrag.Handle,
                logger
            );

            vkScene
                = new VulkanScene(
                    vkContext.Api,
                    vkDevice.LogicalDevice,
                    vkDevice.PhysicalDevice,
                    logger
            );

            if (!vkContext.Api.TryGetDeviceExtension(
                    vkContext.Instance.Handle,
                    vkDevice.LogicalDevice,
                    out KhrSwapchain khrSwapchain
                    )
                )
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

            vkRenderer = new VulkanRenderer(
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

        // ════════════════════════════════════════════════════════════════════════════════
        // PUBLIC API  —  consumed by VulkanBackend only
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄️ Executes one complete frame rendering cycle (Acquire → Record → Submit → Present).
        /// </summary>
        /// <remarks>
        ///     Delegates render loop execution to internal <see cref="VulkanRenderer"/> while utilizing frame timing metadata.
        /// </remarks>
        /// <param name="frameContext">⌛ <i>Context providing current frame timing and frame ID metadata.</i></param>
        public void Render(GraphicsFrame frameContext)
        {
            // Frame data is available here for future use,
            // e.g. per-frame uniform buffer updates.
            vkRenderer.RenderFrame();
        }

        /// <summary>
        ///     ⛓️ Flags the current swapchain state as dirty for recreation on the next frame boundary.
        /// </summary>
        /// <remarks>
        ///     Actual GPU surface recreation is deferred until safe execution via <see cref="VulkanSwapchainManager.EnsureSwapchain"/>.
        /// </remarks>
        /// <param name="extent">📋 <i>Target frame dimensions in pixels.</i></param>
        public void RecreateSwapchain(GraphicsExtent extent)
        {
            vkSwapchain.OnSwapchainInvalidated(
                extent.Width,
                extent.Height
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SHADER HELPERS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     💻 Reads an embedded SPIR-V shader and creates a Vulkan shader module.
        /// </summary>
        /// <param name="resourceName">📂 <i>Manifest name of the SPIR-V binary.</i></param>
        /// <returns>💻 <i>The created Vulkan shader module handle.</i></returns>
        /// <exception cref="InvalidOperationException">Thrown when Vulkan shader creation fails.</exception>
        private ShaderModule LoadShaderModule(string resourceName)
        {
            using Stream stream = typeof(VulkanContext).Assembly
                .GetManifestResourceStream(resourceName)
                ?? throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Embedded SPIR-V shader not found: '{resourceName}'."
                );

            byte[] code = new byte[stream.Length];
            stream.ReadExactly(code);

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
                        $"vkCreateShaderModule failed for '{resourceName}'. Result: {result}"
                    );

                    throw new InvalidOperationException(
                        $"{LogCategory}:{LogContext} vkCreateShaderModule failed " +
                        $"for '{resourceName}'. Result: {result}"
                    );
                }

                logger.Debug(
                    LogCategory,
                    LogContext,
                    $"Shader module loaded: '{resourceName}'"
                );

                return module;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DESTROY SHADER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Destroys an allocated Vulkan shader module after pipeline compilation.
        /// </summary>
        /// <param name="module">💻 <i>Shader module to destroy.</i></param>
        private void DestroyShaderModule(ShaderModule module)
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

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Waits for GPU idle and releases all allocated Vulkan resources in reverse construction order.
        /// </summary>
        /// <remarks>
        ///     Blocks CPU execution via <c>vkDeviceWaitIdle</c> before destroying handles to prevent execution errors.
        /// </remarks>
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
            // Disposes owned Vulkan resources.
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
