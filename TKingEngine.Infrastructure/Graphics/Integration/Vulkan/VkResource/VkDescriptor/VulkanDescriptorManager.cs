using Silk.NET.Vulkan;

using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkResource.VkImage;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkSynchronization;

using TKingEngine.Neutral.Graphics.Binding.Resource;

using VkDeviceHandle = Silk.NET.Vulkan.Device;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkResource.VkDescriptor
{
    /// <summary>
    /// Minimal Vulkan descriptor manager for set 0, binding 0 combined image samplers.
    /// </summary>
    internal sealed unsafe class VulkanDescriptorManager : IDisposable
    {
        private const uint MaxDescriptorSets = 64;

        private readonly Vk                                            _vkApi;
        private readonly VkDeviceHandle                                _vkDevice;
        private readonly DescriptorPool[]                              _pools;
        private readonly Dictionary<DescriptorSetKey, DescriptorSet>[] _descriptorSets;
        private          bool                                          _isDisposed;

        public DescriptorSetLayout Layout { get; }

        public VulkanDescriptorManager(Vk vkApi, VkDeviceHandle vkDevice)
        {
            this._vkApi    = vkApi;
            this._vkDevice = vkDevice;

            DescriptorSetLayoutBinding binding = new()
            {
                Binding = 0,
                DescriptorType = DescriptorType.CombinedImageSampler,
                DescriptorCount = 1,
                StageFlags = ShaderStageFlags.FragmentBit
            };
            DescriptorSetLayoutCreateInfo layoutInfo = new()
            {
                SType = StructureType.DescriptorSetLayoutCreateInfo,
                BindingCount = 1,
                PBindings = &binding
            };
            Check(vkApi.CreateDescriptorSetLayout(
                vkDevice,
                &layoutInfo,
                null,
                out DescriptorSetLayout layout
                ),
                "Failed to create descriptor set layout."
            );
            Layout = layout;

            DescriptorPoolSize poolSize = new()
            {
                Type = DescriptorType.CombinedImageSampler,
                DescriptorCount = MaxDescriptorSets
            };
            _pools          = new DescriptorPool[VulkanSynchronization.MaxFramesInFlight];
            _descriptorSets = new Dictionary<DescriptorSetKey, DescriptorSet>[VulkanSynchronization.MaxFramesInFlight];

            for (int i = 0; i < _pools.Length; i++)
            {
                DescriptorPoolCreateInfo poolInfo = new()
                {
                    SType = StructureType.DescriptorPoolCreateInfo,
                    MaxSets = MaxDescriptorSets,
                    PoolSizeCount = 1,
                    PPoolSizes = &poolSize
                };
                Check(vkApi.CreateDescriptorPool(
                    vkDevice,
                    &poolInfo,
                    null,
                    out _pools[i]
                    ),
                    $"Failed to create descriptor pool for frame slot {i}."
                );
                _descriptorSets[i] = new Dictionary<DescriptorSetKey, DescriptorSet>();
            }
        }

        public void Reset(int frameIndex)
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            ValidateFrameIndex(frameIndex);
            Check(_vkApi.ResetDescriptorPool(
                _vkDevice,
                _pools[frameIndex],
                0
                ),
                $"Failed to reset descriptor pool for frame slot {frameIndex}."
            );
            _descriptorSets[frameIndex].Clear();
        }

        public DescriptorSet GetOrCreate(int frameIndex, GraphicsResourceSet resources)
            => GetOrCreate(
                frameIndex,
                resources,
                Layout
                );

        public DescriptorSet GetOrCreate(
            int                 frameIndex,
            GraphicsResourceSet resources,
            DescriptorSetLayout layout
            )
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            ArgumentNullException.ThrowIfNull(resources);
            ValidateFrameIndex(frameIndex);
            if (layout.Handle == 0)
                throw new ArgumentException(
                    "The descriptor set layout handle is invalid.",
                    nameof(layout)
                    );

            Dictionary<DescriptorSetKey, DescriptorSet> frameDescriptorSets = _descriptorSets[frameIndex];
            DescriptorSetKey key = new(resources, layout);
            if (frameDescriptorSets.TryGetValue(key, out DescriptorSet descriptorSet))
                return descriptorSet;

            if (!resources.Textures.TryGetValue("Albedo", out GraphicsTextureResource? texture))
                throw new InvalidOperationException(
                    "The Vulkan material descriptor requires an 'Albedo' texture."
                    );

            if (texture.ImageView is not VulkanImageView imageView ||
                texture.Sampler is not VulkanSampler sampler)
                throw new InvalidOperationException(
                    "The resource set does not contain Vulkan image resources."
                    );

            DescriptorSetLayout descriptorSetLayout = layout;
            DescriptorSetAllocateInfo allocationInfo = new()
            {
                SType = StructureType.DescriptorSetAllocateInfo,
                DescriptorPool = _pools[frameIndex],
                DescriptorSetCount = 1,
                PSetLayouts = &descriptorSetLayout
            };
            Check(_vkApi.AllocateDescriptorSets(
                _vkDevice,
                &allocationInfo,
                out descriptorSet
                ),
                "Failed to allocate descriptor set."
            );

            DescriptorImageInfo imageInfo = new()
            {
                Sampler = sampler.Handle,
                ImageView = imageView.Handle,
                ImageLayout = ImageLayout.ShaderReadOnlyOptimal
            };
            WriteDescriptorSet write = new()
            {
                SType = StructureType.WriteDescriptorSet,
                DstSet = descriptorSet,
                DstBinding = 0,
                DescriptorCount = 1,
                DescriptorType = DescriptorType.CombinedImageSampler,
                PImageInfo = &imageInfo
            };
            _vkApi.UpdateDescriptorSets(
                _vkDevice,
                1,
                &write,
                0,
                null
                );
            frameDescriptorSets.Add(key, descriptorSet);

            return descriptorSet;
        }

        public void Dispose()
        {
            if (_isDisposed)
                return;

            _isDisposed = true;
            foreach (Dictionary<DescriptorSetKey, DescriptorSet> frameDescriptorSets in _descriptorSets)
                frameDescriptorSets.Clear();
            foreach (DescriptorPool pool in _pools)
            {
                if (pool.Handle != 0)
                    _vkApi.DestroyDescriptorPool(
                        _vkDevice,
                        pool,
                        null
                        );
            }
            if (Layout.Handle != 0)
                _vkApi.DestroyDescriptorSetLayout(
                    _vkDevice,
                    Layout,
                    null
                    );
        }

        private static void ValidateFrameIndex(int frameIndex)
        {
            if ((uint)frameIndex >= VulkanSynchronization.MaxFramesInFlight)
                throw new ArgumentOutOfRangeException(nameof(frameIndex));
        }

        private static void Check(Result result, string message)
        {
            if (result != Result.Success)
                throw new InvalidOperationException(
                    $"{message} Vulkan result: {result}"
                    );
        }

        private readonly record struct DescriptorSetKey(GraphicsResourceSet Resources, DescriptorSetLayout Layout);
    }
}
