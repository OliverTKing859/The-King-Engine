using Silk.NET.Core.Native;
using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.KHR;

using System;
using System.Linq;

using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCoreModule.VkExtensionsSubModule;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDeviceModule.VkDeviceSubModule
{
    /// <summary>
    ///     Handles Vulkan physical device selection, logical device creation,
    ///     and queue family resolution for graphics and presentation.
    /// </summary>
    /// <remarks>
    ///     Owns: <c>VkPhysicalDevice</c> selection, <c>VkDevice</c>, graphics queue, present queue,
    ///     and the resolved queue family indices.<br/>
    ///     Does NOT own the <c>VkInstance</c> or <c>VkSurfaceKHR</c> — those are injected.
    /// </remarks>
    public sealed unsafe class VulkanDeviceContext : IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        // ═══ Logging Context
        private static readonly string      LogContext  = "DeviceContext";

        // ═══ Silk.NET Vulkan API entry point — required for raw vkQueueSubmit
        private readonly Vk vkApi;

        // ═══ Disposal guard
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════
        // PUBLIC PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Selected physical GPU.
        /// </summary>
        public PhysicalDevice PhysicalDevice { get; private set; }
        /// <summary>
        ///     Created logical Vulkan device.
        /// </summary>
        public Device         LogicalDevice  { get; private set; }
        /// <summary>
        ///     Queue family index for graphics commands.
        /// </summary>
        
        public uint GraphicsFamily { get; private set; }
        /// <summary>
        ///     Queue family index for presentation.
        /// </summary>
        public uint PresentFamily  { get; private set; }
        
        /// <summary>
        ///     Graphics submission queue.
        /// </summary>
        public Queue GraphicsQueue { get; private set; }

        /// <summary>
        ///     Presentation queue.
        /// </summary>
        public Queue PresentQueue  { get; private set; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Selects a suitable physical device, creates a logical device,
        ///     and retrieves the graphics and present queues.
        /// </summary>
        /// <param name="vkApi">Silk.NET Vulkan API entry point.</param>
        /// <param name="vkInstance">The active <c>VkInstance</c>.</param>
        /// <param name="surfaceKHR">The presentation surface used to query present support.</param>
        /// <param name="logger">Engine logger.</param>
        public VulkanDeviceContext(
            Vk         vkApi,
            Instance   vkInstance,
            SurfaceKHR surfaceKHR,
            ILogger    logger
            )
        {
            this.vkApi  = vkApi;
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
        private void SelectPhysicalDevice(
            Instance instance,
            SurfaceKHR vkSurface
            )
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
                    $"{LogCategory}:{LogContext} No Vulkan-capable GPU found."
                );
            }

            var devices = new PhysicalDevice[deviceCount];

            fixed (PhysicalDevice* pDevices = devices)
                vkApi.EnumeratePhysicalDevices(
                    instance,
                    ref deviceCount,
                    pDevices
                );

            if (!vkApi.TryGetInstanceExtension<KhrSurface>(
                instance,
                out var khrSurface
                ))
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
                    out uint graphicsFamily,
                    out uint presentFamily
                    ))
                {
                    PhysicalDevice = vkDevice;
                    GraphicsFamily = graphicsFamily;
                    PresentFamily  = presentFamily;

                    vkApi.GetPhysicalDeviceProperties(vkDevice, out var properties);

                    string gpuName = SilkMarshal.PtrToString((nint)properties.DeviceName) ?? "Unknown GPU";

                    logger.Info(
                        LogCategory,
                        LogContext,
                        $"Selected GPU: {gpuName} | " +
                         "Graphics family: {graphicsFamily} | " + 
                         "Present family: {presentFamily}"
                    );

                    return;
                }
            }

            logger.Error(
                LogCategory,
                LogContext,
                "No suitable GPU with required queue families found."
            );

            throw new InvalidOperationException(
                $"{LogCategory}:{LogContext} No suitable GPU with required queue families found."
            );
        }

        private bool TryFindQueueFamilies(
            PhysicalDevice vkDevice,
            SurfaceKHR     vkSurface,
            KhrSurface     khrSurface,
            out uint       graphicsFamily,
            out uint       presentFamily
            )
        {
            graphicsFamily = uint.MaxValue;
            presentFamily  = uint.MaxValue;

            uint familyCount = 0;

            vkApi.GetPhysicalDeviceQueueFamilyProperties(
                vkDevice,
                ref familyCount,
                null
            );

            var families = new QueueFamilyProperties[
                familyCount
            ];

            fixed (QueueFamilyProperties* pFamilies = families)
            {
                vkApi.GetPhysicalDeviceQueueFamilyProperties(
                    vkDevice,
                    ref familyCount,
                    pFamilies
                );

                for (uint i = 0; i < familyCount; i++)
                {
                    if (graphicsFamily == uint.MaxValue &&
                        (families[i].QueueFlags & QueueFlags.GraphicsBit) != 0)
                    {
                        graphicsFamily = i;
                    }

                    if (presentFamily == uint.MaxValue)
                    {
                        khrSurface.GetPhysicalDeviceSurfaceSupport(
                            vkDevice,
                            i,
                            vkSurface,
                            out var presentSupport
                        );

                        if (presentSupport == Vk.True)
                        {
                            presentFamily = i;
                        }
                    }

                    // optional early exit (nur wenn beide gefunden)
                    if (graphicsFamily != uint.MaxValue &&
                        presentFamily != uint.MaxValue)
                    {
                        return true;
                    }
                }
            }

            return graphicsFamily != uint.MaxValue &&
                   presentFamily != uint.MaxValue;
        }

        // ════════════════════════════════════════════════════════════
        // LOGICAL DEVICE CREATION
        // ════════════════════════════════════════════════════════════
        private void CreateLogicalDevice(SurfaceKHR vkSurface)
        {
            // ═══ Unique queue families (graphics may equal present)
            var uniqueFamilies = new[]
            {
                GraphicsFamily, PresentFamily}
                    .Distinct()
                    .ToArray();

            DeviceQueueCreateInfo[] queueCreateInfos = new DeviceQueueCreateInfo[uniqueFamilies.Length];

            float[] priorities = new float[uniqueFamilies.Length];

            for (int i = 0; i < priorities.Length; i++)
            {
                priorities[i] = 1.0f;
            }

            fixed (float* pPriorities = priorities)
            {
                for (int i = 0; i < uniqueFamilies.Length; i++)
                {
                    queueCreateInfos[i] = new DeviceQueueCreateInfo
                    {
                        SType            = StructureType.DeviceQueueCreateInfo,
                        QueueFamilyIndex = uniqueFamilies[i],
                        QueueCount       = 1,
                        PQueuePriorities = &pPriorities[i]
                    };
                }
            }

            byte** deviceExtensions = VulkanExtensions.ToPointerArray(
                VulkanExtensions.DeviceExtensions
            );

            PhysicalDeviceFeatures features = new();

            fixed (DeviceQueueCreateInfo* pQueueInfos = queueCreateInfos)
            {
                var createInfo = new DeviceCreateInfo
                {
                    SType                   = StructureType.DeviceCreateInfo,
                    QueueCreateInfoCount    = (uint)queueCreateInfos.Length,
                    PQueueCreateInfos       = pQueueInfos,

                    EnabledExtensionCount   = (uint)VulkanExtensions.DeviceExtensions.Length,
                    PpEnabledExtensionNames = deviceExtensions,

                    PEnabledFeatures        = &features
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

                // ═══ Logical device is owned by this context and used for all GPU operations
                LogicalDevice = vkDevice;
            }

            // ═══ Retrieve graphics queue handle from logical device
            vkApi.GetDeviceQueue(
                LogicalDevice,
                GraphicsFamily,
                0,
                out var graphicQueue
            );

            // ═══ Retrieve presentation queue handle from logical device
            vkApi.GetDeviceQueue(
                LogicalDevice,
                PresentFamily,
                0,
                out var presentQueue
            );

            GraphicsQueue = graphicQueue;
            PresentQueue  = presentQueue;

            logger.Info(
                LogCategory,
                LogContext,
                "Logical device and queues created."
            );
        }

        // ════════════════════════════════════════════════════════════
        // WAIT IDLE
        // ════════════════════════════════════════════════════════════
        public void WaitIdle()
        {
            vkApi.DeviceWaitIdle(LogicalDevice);

            logger.Debug(
                LogCategory,
                LogContext,
                "DeviceWaitIdle completed."
            );
        }


        // ════════════════════════════════════════════════════════════
        // Dispose
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Dispose()
        {
            if (isDisposed) return;

            vkApi.DestroyDevice(
                LogicalDevice,
                null
            );

            LogicalDevice  = default;
            GraphicsQueue  = default;
            PresentQueue   = default;
            PhysicalDevice = default;

            isDisposed = true;

            logger.Info(
                LogCategory,
                LogContext,
                "VulkanDeviceContext disposed."
            );
        }
    }
}
