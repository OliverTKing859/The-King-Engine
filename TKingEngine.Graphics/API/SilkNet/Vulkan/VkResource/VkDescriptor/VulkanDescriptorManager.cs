using Silk.NET.Vulkan;
using VkDeviceHandle = global::Silk.NET.Vulkan.Device;
using TKingEngine.Graphics.Binding;
using TKingEngine.Graphics.API.SilkNet.Vulkan.VkResource.VkImage;

namespace TKingEngine.Graphics.API.SilkNet.Vulkan.VkResource.VkDescriptor
{
    /// <summary>
    /// Minimal Vulkan descriptor manager for set 0, binding 0 combined image samplers.
    /// </summary>
    internal sealed unsafe class VulkanDescriptorManager : IDisposable
    {
        private const uint MaxDescriptorSets = 64;

        private readonly Vk vkApi;
        private readonly VkDeviceHandle vkDevice;
        private readonly Dictionary<GraphicsResourceSet, DescriptorSet> descriptorSets = new();
        private bool isDisposed;

        public VulkanDescriptorManager(Vk vkApi, VkDeviceHandle vkDevice)
        {
            this.vkApi = vkApi;
            this.vkDevice = vkDevice;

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
            Check(vkApi.CreateDescriptorSetLayout(vkDevice, &layoutInfo, null, out DescriptorSetLayout layout),
                "Failed to create descriptor set layout.");
            Layout = layout;

            DescriptorPoolSize poolSize = new()
            {
                Type = DescriptorType.CombinedImageSampler,
                DescriptorCount = MaxDescriptorSets
            };
            DescriptorPoolCreateInfo poolInfo = new()
            {
                SType = StructureType.DescriptorPoolCreateInfo,
                MaxSets = MaxDescriptorSets,
                PoolSizeCount = 1,
                PPoolSizes = &poolSize
            };
            Check(vkApi.CreateDescriptorPool(vkDevice, &poolInfo, null, out DescriptorPool pool),
                "Failed to create descriptor pool.");
            Pool = pool;
        }

        public DescriptorSetLayout Layout { get; }

        private DescriptorPool Pool { get; }

        public void Reset()
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);
            Check(vkApi.ResetDescriptorPool(vkDevice, Pool, 0), "Failed to reset descriptor pool.");
            descriptorSets.Clear();
        }

        public DescriptorSet GetOrCreate(GraphicsResourceSet resources)
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);
            ArgumentNullException.ThrowIfNull(resources);
            if (descriptorSets.TryGetValue(resources, out DescriptorSet descriptorSet))
                return descriptorSet;

            if (!resources.Textures.TryGetValue("Albedo", out GraphicsTextureResource? texture))
                throw new InvalidOperationException("The Vulkan material descriptor requires an 'Albedo' texture.");

            if (texture.ImageView is not VulkanImageView imageView ||
                texture.Sampler is not VulkanSampler sampler)
                throw new InvalidOperationException("The resource set does not contain Vulkan image resources.");

            DescriptorSetLayout layout = Layout;
            DescriptorSetAllocateInfo allocationInfo = new()
            {
                SType = StructureType.DescriptorSetAllocateInfo,
                DescriptorPool = Pool,
                DescriptorSetCount = 1,
                PSetLayouts = &layout
            };
            Check(vkApi.AllocateDescriptorSets(vkDevice, &allocationInfo, out descriptorSet),
                "Failed to allocate descriptor set.");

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
            vkApi.UpdateDescriptorSets(vkDevice, 1, &write, 0, null);
            descriptorSets.Add(resources, descriptorSet);
            return descriptorSet;
        }

        public void Dispose()
        {
            if (isDisposed)
                return;
            isDisposed = true;
            descriptorSets.Clear();
            if (Pool.Handle != 0)
                vkApi.DestroyDescriptorPool(vkDevice, Pool, null);
            if (Layout.Handle != 0)
                vkApi.DestroyDescriptorSetLayout(vkDevice, Layout, null);
        }

        private static void Check(Result result, string message)
        {
            if (result != Result.Success)
                throw new InvalidOperationException($"{message} Vulkan result: {result}");
        }
    }
}
