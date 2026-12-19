using Silk.NET.Vulkan;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.Neutral.Graphics.Presentation;
using TKingEngine.Neutral.Graphics.Primitives;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkSynchronization;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VKSwapchain.VkSwapchainManager;

using TKingEngine.Internal.Graphics.Config;

using EngineGraphicsDevice = TKingEngine.Neutral.Graphics.Device.GraphicsDevice;
using TKingEngine.Neutral.Graphics.Commands.Submission;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan
{
    internal sealed class VulkanPresenter : GraphicsPresenter
    {
        public VulkanGraphicsDevice RuntimeDevice { get; }

        public VulkanSynchronization Synchronization { get; }

        public VulkanSwapchainManager SwapchainManager { get; }

        private Action<GraphicsSubmission>? _submissionHandler;

        public Queue GraphicsQueue => RuntimeDevice.NativeDevice.GraphicsQueue;

        public Queue PresentQueue => RuntimeDevice.NativeDevice.PresentQueue;

        public VulkanPresenter(
            Vk vkApi,
            Instance instance,
            VulkanGraphicsDevice graphicsDevice,
            VulkanSurfaceResource surface,
            GraphicsConfig graphicsConfig,
            ILogger logger)
        {
            RuntimeDevice = graphicsDevice;
            Surface = surface;

            SwapchainManager = new VulkanSwapchainManager(
                vkApi,
                instance,
                graphicsDevice.NativeDevice.PhysicalDevice,
                graphicsDevice.NativeDevice.LogicalDevice,
                surface.NativeSurface.Handle,
                graphicsDevice.NativeDevice.GraphicsFamily,
                graphicsDevice.NativeDevice.PresentFamily,
                logger,
                surface.Description.InitialExtent.Width,
                surface.Description.InitialExtent.Height,
                graphicsConfig.VSync);

            Synchronization = new VulkanSynchronization(vkApi, graphicsDevice.NativeDevice.LogicalDevice, logger);
        }

        public override EngineGraphicsDevice Device => RuntimeDevice;

        public override GraphicsSurface Surface { get; }

        public override GraphicsExtent2D Extent
            => SwapchainManager.Swapchain is null
                ? ((VulkanSurfaceResource)Surface).Description.InitialExtent
                : new GraphicsExtent2D(SwapchainManager.Swapchain.Extent.Width, SwapchainManager.Swapchain.Extent.Height);

        public override void Resize(GraphicsExtent2D extent)
            => SwapchainManager.OnSwapchainInvalidated(extent.Width, extent.Height, "WindowResize");

        internal void AttachSubmissionHandler(Action<GraphicsSubmission> submissionHandler)
        {
            ArgumentNullException.ThrowIfNull(submissionHandler);
            if (this._submissionHandler is not null)
                throw new InvalidOperationException("A graphics submission handler is already attached.");
            this._submissionHandler = submissionHandler;
        }

        public override void Present(GraphicsSubmission submission)
        {
            ArgumentNullException.ThrowIfNull(submission);
            (_submissionHandler ?? throw new InvalidOperationException("The Vulkan submission handler is not initialized."))(submission);
        }

        public override void Dispose()
        {
            Synchronization.Dispose();
            SwapchainManager.Dispose();
            Surface.Dispose();
            _submissionHandler = null;
        }
    }
}
