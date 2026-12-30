using Silk.NET.Core.Native;
using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.KHR;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkCore.VkExtensions;

using VulkanDevice = Silk.NET.Vulkan.Device;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkDevice.VkPhysicalDevice
{
    /// <summary>
    ///     🔌 Hardware adapter responsible for physical GPU selection, queue family resolution, and logical device creation.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Executes physical GPU enumeration to find devices supporting mandatory presentation and
    ///         graphics queue families. Constructs the logical Vulkan <see cref="Device"/> and retrieves the required queue handles.
    ///     </para>
    ///     <para>
    ///         The selection process follows a multi-step resolution pipeline:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="SelectPhysicalDevice"/></term>
    ///                 <description>📼 <i>Enumerates system hardware and selects a compatible GPU.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="TryFindQueueFamilies"/></term>
    ///                 <description>🚦 <i>Queries queue family indices supporting graphics and surface presentation.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="CreateLogicalDevice"/></term>
    ///                 <description>🔌 <i>Constructs the logical device context and retrieves queue handles.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="VulkanDeviceContext"/>
    ///         <seealso cref="VulkanExtensions"/>
    ///         <seealso cref="IDisposable"/>
    ///     </para>
    /// </remarks>
    internal sealed unsafe class VulkanPhysicalLogicalDevice : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly        ILogger     _logger;

        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;

        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "DeviceContext";

        /// <summary>🛠️ <i>Silk.NET Vulkan API entry point for direct queue commands.</i></summary>
        private readonly Vk _vkApi;

        /// <summary>🔽 <i>Tracks the disposal state of the device context.</i></summary>
        private bool _isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📼 Selected physical GPU adapter handle.</summary>
        public PhysicalDevice PhysicalDevice { get; private set; }

        /// <summary>🔌 Active logical Vulkan device instance for hardware execution.</summary>
        public VulkanDevice   LogicalDevice  { get; private set; }
        
        /// <summary>🚦 Queue family index utilized for graphics operations.</summary>
        public uint GraphicsFamily { get; private set; }

        /// <summary>🚦 Queue family index utilized for surface presentation.</summary>
        public uint PresentFamily  { get; private set; }

        /// <summary>🎯 Queue handle used to submit rendering and graphics commands.</summary>
        public Queue GraphicsQueue { get; private set; }

        /// <summary>🎯 Queue handle used to submit presentation commands to display surfaces.</summary>
        public Queue PresentQueue  { get; private set; }

        /// <summary>🏷️ Human-readable GPU name extracted from device properties.</summary>
        public string             DeviceName     { get; private set; } = string.Empty;

        /// <summary>🏭 PCI vendor identifier of the selected physical device.</summary>
        public uint               DeviceVendorId { get; private set; }

        /// <summary>📐 Vulkan device type of the selected physical device.</summary>
        public PhysicalDeviceType DeviceType     { get; private set; }

        /// <summary>📏 Hardware limits queried from the selected physical device.</summary>
        public PhysicalDeviceLimits   DeviceLimits      { get; private set; }

        /// <summary>🎛️ Optional features supported by the selected physical device.</summary>
        public PhysicalDeviceFeatures SupportedFeatures { get; private set; }

        /// <summary>✅ Optional features actually enabled on the logical device.</summary>
        public PhysicalDeviceFeatures EnabledFeatures   { get; private set; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="VulkanPhysicalLogicalDevice"/> class.
        /// </summary>
        /// <remarks>
        ///     Performs full device setup by selecting a viable <see cref="PhysicalDevice"/> matching surface
        ///     requirements, initializing the native <see cref="Device"/>, and extracting dispatch queues.
        /// </remarks>
        /// <param name="vkApi">🛠️ <i>Silk.NET Vulkan API entry point instance.</i></param>
        /// <param name="vkInstance">🪢 <i>Active Vulkan native instance.</i></param>
        /// <param name="surfaceKHR">🪞 <i>Target display surface for queue support matching.</i></param>
        /// <param name="logger">🖨️ <i>Engine logger instance for graphics diagnostics.</i></param>
        public VulkanPhysicalLogicalDevice(
            Vk         vkApi,
            Instance   vkInstance,
            SurfaceKHR surfaceKHR,
            ILogger    logger
            )
        {
            this._vkApi  = vkApi;
            this._logger = logger;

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

        // ════════════════════════════════════════════════════════════════════════════════
        // WAIT IDLE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚧 Blocks execution until all submitted operations on the logical device have finished.
        /// </summary>
        public void WaitIdle()
        {
            _vkApi.DeviceWaitIdle(LogicalDevice);

            _logger.Debug(
                LogCategory,
                LogContext,
                "DeviceWaitIdle completed."
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Releases the logical Vulkan device and all queue handles owned by this object.
        /// </summary>
        /// <remarks>
        ///     The physical device itself is not destroyed because it is owned by the Vulkan implementation.
        /// </remarks>
        public void Dispose()
        {
            if (_isDisposed)
                return;

            _vkApi.DestroyDevice(
                LogicalDevice,
                null
                );

            LogicalDevice  = default;
            GraphicsQueue  = default;
            PresentQueue   = default;
            PhysicalDevice = default;

            _isDisposed = true;

            _logger.Info(
                LogCategory,
                LogContext,
                "VulkanDeviceContext disposed."
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PHYSICAL DEVICE SELECTION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Enumerates available GPU physical devices and selects the first adapter fulfilling queue requirements.
        /// </summary>
        /// <param name="instance">🪢 <i>Native Vulkan instance handle.</i></param>
        /// <param name="vkSurface">🪞 <i>Native display surface handle.</i></param>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when no Vulkan-capable GPU or mandatory surface extension is found on the host system.
        /// </exception>
        private void SelectPhysicalDevice(
            Instance   instance,
            SurfaceKHR vkSurface
            )
        {
            uint deviceCount = 0;

            _vkApi.EnumeratePhysicalDevices(
                instance,
                ref deviceCount,
                null
                );

            if (deviceCount == 0)
            {
                _logger.Error(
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
                _vkApi.EnumeratePhysicalDevices(
                    instance,
                    ref deviceCount,
                    pDevices
                    );

            if (!_vkApi.TryGetInstanceExtension<KhrSurface>(
                instance,
                out var khrSurface
                ))
            {
                _logger.Error(
                    LogCategory,
                    LogContext,
                    "VK_KHR_surface extension not available."
                    );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} VK_KHR_surface extension not available."
                    );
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

                    _vkApi.GetPhysicalDeviceProperties(vkDevice, out var properties);

                    DeviceName     = SilkMarshal.PtrToString((nint)properties.DeviceName) ?? "Unknown GPU";
                    DeviceVendorId = properties.VendorID;
                    DeviceType     = properties.DeviceType;
                    DeviceLimits   = properties.Limits;

                    _vkApi.GetPhysicalDeviceFeatures(vkDevice, out var supportedFeatures);
                    SupportedFeatures = supportedFeatures;

                    _logger.Info(
                        LogCategory,
                        LogContext,
                        $"Selected GPU: {DeviceName} | " +
                         "Graphics family: {graphicsFamily} | " + 
                         "Present family: {presentFamily}"
                        );

                    return;
                }
            }

            _logger.Error(
                LogCategory,
                LogContext,
                "No suitable GPU with required queue families found."
                );

            throw new InvalidOperationException(
                $"{LogCategory}:{LogContext} No suitable GPU with required queue families found."
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // TRY FIND QUEUE FAMILIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Evaluates a physical device to locate compatible graphics and presentation queue family indices.
        /// </summary>
        /// <param name="vkDevice">📼 <i>Physical device to evaluate.</i></param>
        /// <param name="vkSurface">🪞 <i>Display surface context.</i></param>
        /// <param name="khrSurface">🗃️ <i>Surface KHR extension instance.</i></param>
        /// <param name="graphicsFamily">🚦 <i>Output graphics family index if resolved.</i></param>
        /// <param name="presentFamily">🚦 <i>Output presentation family index if resolved.</i></param>
        /// <returns><see langword="true"/> if both required queue families are supported; otherwise, <see langword="false"/>.</returns>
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

            _vkApi.GetPhysicalDeviceQueueFamilyProperties(
                vkDevice,
                ref familyCount,
                null
                );

            var families = new QueueFamilyProperties[
                familyCount
            ];

            fixed (QueueFamilyProperties* pFamilies = families)
            {
                _vkApi.GetPhysicalDeviceQueueFamilyProperties(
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

                    // ═══ Optional early exit (only when both are found)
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

        // ════════════════════════════════════════════════════════════════════════════════
        // LOGICAL DEVICE CREATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ Creates the logical Vulkan device, enables required device extensions and retrieves graphics and presentation queue handles.
        /// </summary>
        /// <param name="vkSurface">🪞 <i>Native display surface handle.</i></param>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when native logical device creation fails.
        /// </exception>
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
                priorities[i] = 1.0f;

            byte** deviceExtensions = VulkanExtensions.ToPointerArray(VulkanExtensions.DeviceExtensions);

            try
            {
                PhysicalDeviceFeatures features = new()
                {
                    // ═══ Optional: devices without sampler anisotropy remain usable, while the
                    // ═══ enabled-feature contract accurately reports whether it can be requested.
                    SamplerAnisotropy = SupportedFeatures.SamplerAnisotropy,
                    // ═══ Required for polygon mode Line/Point (wireframe/vertex debug visualization).
                    FillModeNonSolid  = SupportedFeatures.FillModeNonSolid
                };

                fixed (float* pPriorities = priorities)
                    fixed (DeviceQueueCreateInfo* pQueueInfos = queueCreateInfos)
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

                        var createInfo = new DeviceCreateInfo
                    {
                        SType                   = StructureType.DeviceCreateInfo,
                        QueueCreateInfoCount    = (uint)queueCreateInfos.Length,
                        PQueueCreateInfos       = pQueueInfos,

                        EnabledExtensionCount   = (uint)VulkanExtensions.DeviceExtensions.Length,
                        PpEnabledExtensionNames = deviceExtensions,

                        PEnabledFeatures        = &features
                    };

                        if (_vkApi.CreateDevice(
                        PhysicalDevice,
                        in createInfo,
                        null,
                        out var vkDevice
                        )
                        != Result.Success)
                        {
                            _logger.Error(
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

                    // ═══ Capture exactly the features that were requested and passed to vkCreateDevice
                        EnabledFeatures = features;
                    }
            }

            finally
            {
                VulkanExtensions.FreePointerArray(
                    deviceExtensions,
                    VulkanExtensions.DeviceExtensions.Length
                    );
            }

            // ═══ Retrieve graphics queue handle from logical device
            _vkApi.GetDeviceQueue(
                LogicalDevice,
                GraphicsFamily,
                0,
                out var graphicQueue
                );

            // ═══ Retrieve presentation queue handle from logical device
            _vkApi.GetDeviceQueue(
                LogicalDevice,
                PresentFamily,
                0,
                out var presentQueue
                );

            GraphicsQueue = graphicQueue;
            PresentQueue  = presentQueue;

            _logger.Info(
                LogCategory,
                LogContext,
                "Logical device and queues created."
                );
        }
    }
}
