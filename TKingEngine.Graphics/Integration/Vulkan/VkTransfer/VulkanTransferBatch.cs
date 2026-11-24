using Silk.NET.Vulkan;

using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Resources;
using TKingEngine.Graphics.Transfer;
using TKingEngine.Graphics.Integration.Vulkan.VkMemory;
using TKingEngine.Graphics.Integration.Vulkan.VkResource.VkBuffer;
using TKingEngine.Graphics.Integration.Vulkan.VkResource.VkImage;

using VkDeviceHandle = Silk.NET.Vulkan.Device;

namespace TKingEngine.Graphics.Integration.Vulkan.VkTransfer
{
    /// <summary>
    ///     Vulkan implementation of <see cref="GraphicsTransferBatch"/>.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Records buffer and image copy commands into a single one-time command buffer
    ///         allocated from a dedicated transfer <c>VkCommandPool</c>, then submits the
    ///         batch to the graphics queue in a single <c>vkQueueSubmit</c> call.
    ///         No <c>vkQueueWaitIdle</c> or <c>vkDeviceWaitIdle</c> is issued by this class.
    ///     </para>
    ///     <para>
    ///         The returned <see cref="VulkanTransferFence"/> owns all staging buffers and the
    ///         command buffer until the GPU signals completion.
    ///     </para>
    /// </remarks>
    internal sealed unsafe class VulkanTransferBatch : GraphicsTransferBatch
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PENDING RECORDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly record struct PendingBufferUpload(
            VulkanStagingBuffer Staging,
            VulkanBuffer        Destination);

        private readonly record struct PendingImageUpload(
            VulkanStagingBuffer Staging,
            VulkanImage         Destination);

        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly Vk                    _vkApi;
        private readonly VkDeviceHandle        _vkDevice;
        private readonly Queue                 _submitQueue;
        private readonly CommandPool           _transferCommandPool;
        private readonly VulkanMemoryAllocator _allocator;
        private readonly GraphicsDevice        _device;

        private readonly List<PendingBufferUpload> _bufferUploads = new();
        private readonly List<PendingImageUpload>  _imageUploads  = new();
        private bool _submitted;
        private bool _isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public VulkanTransferBatch(
            GraphicsDevice        device,
            Vk                    vkApi,
            VkDeviceHandle        vkDevice,
            Queue                 submitQueue,
            CommandPool           transferCommandPool,
            VulkanMemoryAllocator allocator)
        {
            _device              = device;
            _vkApi               = vkApi;
            _vkDevice            = vkDevice;
            _submitQueue         = submitQueue;
            _transferCommandPool = transferCommandPool;
            _allocator           = allocator;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public override GraphicsDevice Device => _device;

        // ════════════════════════════════════════════════════════════════════════════════
        // UPLOAD OPERATIONS
        // ════════════════════════════════════════════════════════════════════════════════
        public override void UploadBuffer(GraphicsBuffer destination, ReadOnlySpan<byte> data)
        {
            ThrowIfSubmittedOrDisposed();

            if (destination is not VulkanBuffer vkBuffer)
                throw new InvalidOperationException(
                    "VulkanTransferBatch: destination must be a VulkanBuffer.");

            if ((vkBuffer.Descriptor.Usage & GraphicsBufferUsage.TransferDestination) == 0)
                throw new InvalidOperationException(
                    "VulkanTransferBatch: destination was not created with TransferDestination usage.");

            if ((ulong)data.Length != vkBuffer.Descriptor.SizeInBytes)
                throw new ArgumentException(
                    "VulkanTransferBatch: data length must match buffer descriptor size.", nameof(data));

            VulkanStagingBuffer staging = new(_vkApi, _vkDevice, _allocator, (ulong)data.Length);
            try
            {
                fixed (byte* src = data)
                    System.Buffer.MemoryCopy(src, staging.MappedPointer, (long)staging.Size, data.Length);

                _bufferUploads.Add(new PendingBufferUpload(staging, vkBuffer));
            }
            catch
            {
                staging.Dispose();
                throw;
            }
        }

        public override void UploadImage(GraphicsImage destination, ReadOnlySpan<byte> data)
        {
            ThrowIfSubmittedOrDisposed();

            if (destination is not VulkanImage vkImage)
                throw new InvalidOperationException(
                    "VulkanTransferBatch: destination must be a VulkanImage.");

            VulkanStagingBuffer staging = new(_vkApi, _vkDevice, _allocator, (ulong)data.Length);
            try
            {
                fixed (byte* src = data)
                    System.Buffer.MemoryCopy(src, staging.MappedPointer, (long)staging.Size, data.Length);

                _imageUploads.Add(new PendingImageUpload(staging, vkImage));
            }
            catch
            {
                staging.Dispose();
                throw;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SUBMISSION
        // ════════════════════════════════════════════════════════════════════════════════
        public override GraphicsTransferFence Submit()
        {
            ThrowIfSubmittedOrDisposed();
            _submitted = true;

            CommandBuffer commandBuffer = AllocateCommandBuffer();
            try
            {
                BeginCommandBuffer(commandBuffer);
                RecordBufferCopies(commandBuffer);
                RecordImageCopies(commandBuffer);
                EndCommandBuffer(commandBuffer);

                Fence fence = CreateFence();
                SubmitCommandBuffer(commandBuffer, fence);

                // Collect all staging buffers owned by the fence.
                List<VulkanStagingBuffer> stagingOwnership = new(_bufferUploads.Count + _imageUploads.Count);
                foreach (PendingBufferUpload upload in _bufferUploads)
                    stagingOwnership.Add(upload.Staging);
                foreach (PendingImageUpload upload in _imageUploads)
                    stagingOwnership.Add(upload.Staging);

                _bufferUploads.Clear();
                _imageUploads.Clear();

                return new VulkanTransferFence(
                    _vkApi,
                    _vkDevice,
                    fence,
                    commandBuffer,
                    _transferCommandPool,
                    stagingOwnership);
            }
            catch
            {
                // Cleanup on failure so staging buffers are not leaked.
                FreeCommandBuffer(commandBuffer);
                DisposeAllPendingStaging();
                throw;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // COMMAND RECORDING
        // ════════════════════════════════════════════════════════════════════════════════
        private void RecordBufferCopies(CommandBuffer commandBuffer)
        {
            foreach (PendingBufferUpload upload in _bufferUploads)
            {
                BufferCopy region = new()
                {
                    SrcOffset = 0,
                    DstOffset = 0,
                    Size      = upload.Destination.Descriptor.SizeInBytes
                };

                _vkApi.CmdCopyBuffer(
                    commandBuffer,
                    upload.Staging.Handle,
                    upload.Destination.Handle,
                    1,
                    &region);

                // Memory barrier: transfer write → appropriate read stage.
                (PipelineStageFlags dstStage, AccessFlags dstAccess) = GetBufferBarrierTarget(
                    upload.Destination.Descriptor);

                BufferMemoryBarrier barrier = new()
                {
                    SType               = StructureType.BufferMemoryBarrier,
                    SrcAccessMask       = AccessFlags.TransferWriteBit,
                    DstAccessMask       = dstAccess,
                    SrcQueueFamilyIndex = Vk.QueueFamilyIgnored,
                    DstQueueFamilyIndex = Vk.QueueFamilyIgnored,
                    Buffer              = upload.Destination.Handle,
                    Offset              = 0,
                    Size                = upload.Destination.Descriptor.SizeInBytes
                };

                _vkApi.CmdPipelineBarrier(
                    commandBuffer,
                    PipelineStageFlags.TransferBit,
                    dstStage,
                    0,
                    0, null,
                    1, &barrier,
                    0, null);
            }
        }

        private void RecordImageCopies(CommandBuffer commandBuffer)
        {
            foreach (PendingImageUpload upload in _imageUploads)
            {
                VulkanImage img = upload.Destination;

                // Transition: Undefined → TransferDst
                ImageMemoryBarrier toTransfer = new()
                {
                    SType               = StructureType.ImageMemoryBarrier,
                    OldLayout           = ImageLayout.Undefined,
                    NewLayout           = ImageLayout.TransferDstOptimal,
                    SrcQueueFamilyIndex = Vk.QueueFamilyIgnored,
                    DstQueueFamilyIndex = Vk.QueueFamilyIgnored,
                    Image               = img.Handle,
                    SubresourceRange    = new ImageSubresourceRange(
                        ImageAspectFlags.ColorBit, 0, img.Descriptor.MipLevels, 0, 1),
                    SrcAccessMask       = 0,
                    DstAccessMask       = AccessFlags.TransferWriteBit
                };

                _vkApi.CmdPipelineBarrier(
                    commandBuffer,
                    PipelineStageFlags.TopOfPipeBit,
                    PipelineStageFlags.TransferBit,
                    0, 0, null, 0, null, 1, &toTransfer);

                // Copy buffer → image
                BufferImageCopy copy = new()
                {
                    BufferOffset      = 0,
                    BufferRowLength   = 0,
                    BufferImageHeight = 0,
                    ImageSubresource  = new ImageSubresourceLayers(
                        ImageAspectFlags.ColorBit, 0, 0, 1),
                    ImageOffset       = new Offset3D(0, 0, 0),
                    ImageExtent       = new Extent3D(img.Descriptor.Width, img.Descriptor.Height, 1)
                };

                _vkApi.CmdCopyBufferToImage(
                    commandBuffer,
                    upload.Staging.Handle,
                    img.Handle,
                    ImageLayout.TransferDstOptimal,
                    1,
                    &copy);

                // Transition: TransferDst → ShaderReadOnly
                ImageMemoryBarrier toShaderRead = toTransfer;
                toShaderRead.OldLayout      = ImageLayout.TransferDstOptimal;
                toShaderRead.NewLayout      = ImageLayout.ShaderReadOnlyOptimal;
                toShaderRead.SrcAccessMask  = AccessFlags.TransferWriteBit;
                toShaderRead.DstAccessMask  = AccessFlags.ShaderReadBit;

                _vkApi.CmdPipelineBarrier(
                    commandBuffer,
                    PipelineStageFlags.TransferBit,
                    PipelineStageFlags.FragmentShaderBit,
                    0, 0, null, 0, null, 1, &toShaderRead);
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // BARRIER HELPERS
        // ════════════════════════════════════════════════════════════════════════════════
        private static (PipelineStageFlags Stage, AccessFlags Access) GetBufferBarrierTarget(
            GraphicsBufferDescriptor descriptor)
        {
            PipelineStageFlags stage = 0;
            AccessFlags access = 0;

            if ((descriptor.Usage & GraphicsBufferUsage.Vertex) != 0)
            {
                stage |= PipelineStageFlags.VertexInputBit;
                access |= AccessFlags.VertexAttributeReadBit;
            }

            if ((descriptor.Usage & GraphicsBufferUsage.Index) != 0)
            {
                stage |= PipelineStageFlags.VertexInputBit;
                access |= AccessFlags.IndexReadBit;
            }

            if ((descriptor.Usage & GraphicsBufferUsage.Indirect) != 0)
            {
                stage |= PipelineStageFlags.DrawIndirectBit;
                access |= AccessFlags.IndirectCommandReadBit;
            }

            if ((descriptor.Usage & (GraphicsBufferUsage.Uniform | GraphicsBufferUsage.Storage)) != 0)
            {
                stage |= PipelineStageFlags.ComputeShaderBit | PipelineStageFlags.FragmentShaderBit;
                access |= AccessFlags.ShaderReadBit;
            }

            if (stage == 0)
                return (PipelineStageFlags.AllCommandsBit, AccessFlags.MemoryReadBit);

            return (stage, access);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // VULKAN HELPERS
        // ════════════════════════════════════════════════════════════════════════════════
        private CommandBuffer AllocateCommandBuffer()
        {
            CommandBufferAllocateInfo allocInfo = new()
            {
                SType              = StructureType.CommandBufferAllocateInfo,
                CommandPool        = _transferCommandPool,
                Level              = CommandBufferLevel.Primary,
                CommandBufferCount = 1
            };

            if (_vkApi.AllocateCommandBuffers(_vkDevice, ref allocInfo, out CommandBuffer cb) != Result.Success)
                throw new InvalidOperationException("VulkanTransferBatch: Failed to allocate command buffer.");

            return cb;
        }

        private void BeginCommandBuffer(CommandBuffer cb)
        {
            CommandBufferBeginInfo beginInfo = new()
            {
                SType = StructureType.CommandBufferBeginInfo,
                Flags = CommandBufferUsageFlags.OneTimeSubmitBit
            };

            if (_vkApi.BeginCommandBuffer(cb, ref beginInfo) != Result.Success)
                throw new InvalidOperationException("VulkanTransferBatch: Failed to begin command buffer.");
        }

        private void EndCommandBuffer(CommandBuffer cb)
        {
            if (_vkApi.EndCommandBuffer(cb) != Result.Success)
                throw new InvalidOperationException("VulkanTransferBatch: Failed to end command buffer.");
        }

        private Fence CreateFence()
        {
            FenceCreateInfo fenceInfo = new() { SType = StructureType.FenceCreateInfo };

            if (_vkApi.CreateFence(_vkDevice, ref fenceInfo, null, out Fence fence) != Result.Success)
                throw new InvalidOperationException("VulkanTransferBatch: Failed to create fence.");

            return fence;
        }

        private void SubmitCommandBuffer(CommandBuffer cb, Fence fence)
        {
            SubmitInfo submitInfo = new()
            {
                SType              = StructureType.SubmitInfo,
                CommandBufferCount = 1,
                PCommandBuffers    = &cb
            };

            if (_vkApi.QueueSubmit(_submitQueue, 1, ref submitInfo, fence) != Result.Success)
                throw new InvalidOperationException("VulkanTransferBatch: Failed to submit command buffer.");
        }

        private void FreeCommandBuffer(CommandBuffer cb)
        {
            if (cb.Handle != 0)
                _vkApi.FreeCommandBuffers(_vkDevice, _transferCommandPool, 1, &cb);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        public override void Dispose()
        {
            if (_isDisposed)
                return;

            _isDisposed = true;

            // If Submit() was never called, discard pending staging buffers.
            DisposeAllPendingStaging();
        }

        private void DisposeAllPendingStaging()
        {
            foreach (PendingBufferUpload upload in _bufferUploads)
                upload.Staging.Dispose();
            _bufferUploads.Clear();

            foreach (PendingImageUpload upload in _imageUploads)
                upload.Staging.Dispose();
            _imageUploads.Clear();
        }

        private void ThrowIfSubmittedOrDisposed()
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);

            if (_submitted)
                throw new InvalidOperationException(
                    "VulkanTransferBatch: This batch has already been submitted and cannot accept more operations.");
        }
    }
}
