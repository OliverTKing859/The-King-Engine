using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.KHR;

using System;
using System.Linq;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.DeviceServices
{
    /// <summary>
    /// Selects the physical GPU, creates the logical Vulkan device,
    /// and retrieves the graphics and present queues.
    /// </summary>
    /// <remarks>
    /// Owns: <c>VkPhysicalDevice</c> selection, <c>VkDevice</c>, graphics queue, present queue,
    /// and the resolved queue family indices.<br/>
    /// Does NOT own the <c>VkInstance</c> or <c>VkSurfaceKHR</c> — those are injected.
    /// </remarks>
    public sealed unsafe class VulkanDeviceContext : IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly ILogger logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Input;
        // ═══ Logging Context
        private static readonly string LogContext = "DeviceContext";

        // ═══ Silk.NET Vulkan API entry point — required for raw vkQueueSubmit
        private readonly Vk vkApi;

        // ═══ Disposal guard
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════
        // PUBLIC PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>Selected physical GPU.</summary>
        public PhysicalDevice PhysicalDevice { get; private set; }

        /// <summary>Created logical Vulkan device.</summary>
        public Device LogicalDevice { get; private set; }
        /// <summary>Queue family index for graphics commands.</summary>
        
        public uint GraphicsFamily { get; private set; }
        /// <summary>Queue family index for presentation.</summary
        public uint PresentFamily { get; private set; }
        
        /// <summary>Graphics submission queue.</summary>
        public Queue GraphicsQueue { get; private set; }

        /// <summary>Presentation queue.</summary>
        public Queue PresentQueue { get; private set; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Selects a suitable physical device, creates a logical device,
        /// and retrieves the graphics and present queues.
        /// </summary>
        /// <param name="vkApi">Silk.NET Vulkan API entry point.</param>
        /// <param name="vkInstance">The active <c>VkInstance</c>.</param>
        /// <param name="surfaceKHR">The presentation surface used to query present support.</param>
        /// <param name="logger">Engine logger.</param>
        public VulkanDeviceContext(
            Vk vkApi,
            Instance vkInstance,
            SurfaceKHR surfaceKHR,
            ILogger logger
            )
        {
            this.vkApi = vkApi;
            this.logger = logger;

            SelectPhysicalDevice(
                vkInstance,
                surfaceKHR
            );

            CreateLogicalDevice(surfaceKHR);

            logger.Info(
                LogCategory,
                LogContext,
                "VulkanDeviceContext initialized."
            );
        }

        // ════════════════════════════════════════════════════════════
        // PHYSICAL DEVICE SELECTION
        // ════════════════════════════════════════════════════════════
        private void SelectPhysicalDevice(Instance instance, SurfaceKHR vkSurface)
        {
            uint deviceCount = 0;
            vkApi.EnumeratePhysicalDevices(
                instance,
                ref deviceCount,
                null
            );

            if (deviceCount == 0)
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    "No Vulkan-capable GPU found."
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{ LogContext} No Vulkan-capable GPU found."
                );
            }

            var devices = new PhysicalDevice[deviceCount];
            fixed (PhysicalDevice* pDevices = devices)
                vkApi.EnumeratePhysicalDevices(
                    instance,
                    ref deviceCount,
                    pDevices
                );

            if (!vkApi.TryGetInstanceExtension<KhrSurface>(instance, out var khrSurface))
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    "VK_KHR_surface extension not available."
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} VK_KHR_surface extension not available.");
            }

            for (int i = 0; i < devices.Length; i++)
            {
                var vkDevice = devices[i];

                if (TryFindQueueFamilies(
                    vkDevice,
                    vkSurface,
                    khrSurface,
                    out uint graphicsFamily, out uint presentFamily))
                {
                    PhysicalDevice = vkDevice;
                    GraphicsFamily = graphicsFamily;
                    PresentFamily = presentFamily;

                    vkApi.GetPhysicalDeviceProperties(vkDevice, out var properties);
                    logger.Info(
                        LogCategory,
                        LogContext,
                        $"Selected GPU: {*properties.DeviceName} | " +
                        $"Graphics family: {graphicsFamily} | Present family: {presentFamily}"
                    );

                    return;
                }
            }

            throw new InvalidOperationException(
                $"{LogCategory}:{LogContext} No suitable GPU with required queue families found.");
        }

        private bool TryFindQueueFamilies(
            PhysicalDevice vkDevice,
            SurfaceKHR vkSurface,
            KhrSurface khrSurface,
            out uint graphicsFamily,
            out uint presentFamily
            )
        {
            graphicsFamily = presentFamily = uint.MaxValue;

            uint familyCount = 0;
            vkApi.GetPhysicalDeviceQueueFamilyProperties(
                vkDevice,
                ref familyCount,
                null
            );

            var families = new QueueFamilyProperties[familyCount];
            fixed (QueueFamilyProperties* pFamilies = families)
                vkApi.GetPhysicalDeviceQueueFamilyProperties(
                    vkDevice,
                    ref familyCount,
                    pFamilies
                );

            for (uint i = 0; i < familyCount; i++)
            {
                if (families[i].QueueFlags.HasFlag(QueueFlags.GraphicsBit))
                    graphicsFamily = i;

                khrSurface.GetPhysicalDeviceSurfaceSupport(
                    vkDevice,
                    i,
                    vkSurface,
                    out var presentSupport
                );

                if (presentSupport == Vk.True)
                    presentFamily = i;

                if (graphicsFamily != uint.MaxValue && presentFamily != uint.MaxValue)
                    return true;
            }

            return false;
        }

        // ════════════════════════════════════════════════════════════
        // LOGICAL DEVICE CREATION
        // ════════════════════════════════════════════════════════════
        private void CreateLogicalDevice(SurfaceKHR vkSurface)
        {
            // ═══ Unique queue families (graphics may equal present)
            var uniqueFamilies = new[] { GraphicsFamily, PresentFamily }.Distinct().ToArray();

            float priority = 1.0f;
            var queueCreateInfos = new DeviceQueueCreateInfo[uniqueFamilies.Length];
            
            for (int i = 0; i < uniqueFamilies.Length; i++)
            {
                 queueCreateInfos[i] = new DeviceQueueCreateInfo
                 {
                     SType            = StructureType.DeviceQueueCreateInfo,
                     QueueFamilyIndex = uniqueFamilies[i],
                     QueueCount       = 1,
                    PQueuePriorities = &priority
                 };
            }

            PhysicalDeviceFeatures features = new();

            // ═══ Required extension: VK_KHR_swapchain
            var swapchainExt = System.Text.Encoding.UTF8.GetBytes("VK_KHR_swapchain\0");

            fixed (DeviceQueueCreateInfo* pQueueInfos = queueCreateInfos)
                fixed (byte* pSwapchainExt = swapchainExt)
            {
                byte* ppExtensions = pSwapchainExt;

                var createInfo = new DeviceCreateInfo
                {
                    SType = StructureType.DeviceCreateInfo,
                    QueueCreateInfoCount = (uint)queueCreateInfos.Length,
                    PQueueCreateInfos = pQueueInfos,
                    EnabledExtensionCount = 1,
                    PpEnabledExtensionNames = &ppExtensions,
                    PEnabledFeatures = &features
                };

                if (vkApi.CreateDevice(
                    PhysicalDevice,
                    in createInfo,
                    null,
                    out var vkDevice)
                    != Result.Success)
                {
                    logger.Error(
                        LogCategory,
                        LogContext,
                        "Failed to create logical Vulkan device."
                    );

                    throw new InvalidOperationException(
                        $"{LogCategory}:{LogContext} Failed to create logical Vulkan device."
                    );

                }
                LogicalDevice = vkDevice;
            }
            
            vkApi.GetDeviceQueue(LogicalDevice, GraphicsFamily, 0, out var graphicQueue);
            vkApi.GetDeviceQueue(LogicalDevice, PresentFamily, 0, out var presentQueue);
            GraphicsQueue = graphicQueue;
            PresentQueue = presentQueue;

            logger.Info(
                LogCategory,
                LogContext,
                "Logical device and queues created."
            );
        }

        // ════════════════════════════════════════════════════════════
        // IDisposable
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Dispose()
        {
            if (isDisposed) return;

            vkApi.DestroyDevice(
                LogicalDevice,
                null
            );

            isDisposed = true;

            logger.Info(
                LogCategory,
                LogContext,
                "VulkanDeviceContext disposed."
            );
        }
    }
}
