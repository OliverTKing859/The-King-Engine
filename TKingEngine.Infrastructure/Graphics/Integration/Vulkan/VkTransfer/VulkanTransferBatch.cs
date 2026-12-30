using Silk.NET.Vulkan;

using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkMemory;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkResource.VkBuffer;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkResource.VkImage;

using TKingEngine.Neutral.Graphics.Buffer;
using TKingEngine.Neutral.Graphics.Device;
using TKingEngine.Neutral.Graphics.Image;
using TKingEngine.Neutral.Graphics.Transfer;

using VkDeviceHandle = Silk.NET.Vulkan.Device;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkTransfer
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
            VulkanBuffer        Destination
            );

        private readonly record struct PendingImageUpload(
            VulkanStagingBuffer Staging,
            VulkanImage         Destination,
            bool                HasAuthoredMipChain
            );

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
        private          bool                      _submitted;
        private          bool                      _isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public override GraphicsDevice Device => _device;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public VulkanTransferBatch(
            GraphicsDevice        device,
            Vk                    vkApi,
            VkDeviceHandle        vkDevice,
            Queue                 submitQueue,
            CommandPool           transferCommandPool,
            VulkanMemoryAllocator allocator
            )
        {
            _device              = device;
            _vkApi               = vkApi;
            _vkDevice            = vkDevice;
            _submitQueue         = submitQueue;
            _transferCommandPool = transferCommandPool;
            _allocator           = allocator;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // UPLOAD OPERATIONS
        // ════════════════════════════════════════════════════════════════════════════════
        public override void UploadBuffer(GraphicsBuffer destination, ReadOnlySpan<byte> data)
        {
            ThrowIfSubmittedOrDisposed();

            if (destination is not VulkanBuffer vkBuffer)
                throw new InvalidOperationException(
                    "VulkanTransferBatch: destination must be a VulkanBuffer."
                    );

            if ((vkBuffer.Descriptor.Usage & GraphicsBufferUsage.TransferDestination) == 0)
                throw new InvalidOperationException(
                    "VulkanTransferBatch: destination was not created with TransferDestination usage."
                    );

            if ((ulong)data.Length != vkBuffer.Descriptor.SizeInBytes)
                throw new ArgumentException(
                    "VulkanTransferBatch: data length must match buffer descriptor size.", nameof(data)
                    );

            VulkanStagingBuffer staging = new(_vkApi, _vkDevice, _allocator, (ulong)data.Length);
            try
            {
                fixed (byte* src = data)
                    System.Buffer.MemoryCopy(
                        src,
                        staging.MappedPointer,
                        (long)staging.Size,
                        data.Length
                        );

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
                    "VulkanTransferBatch: destination must be a VulkanImage."
                    );

            long baseLevelBytes = vkImage.Descriptor.GetMipLevel0ByteCount();
            long chainBytes = vkImage.Descriptor.GetTotalMipChainByteCount();
            bool hasAuthoredMipChain = vkImage.Descriptor.MipLevels > 1 && (long)data.Length == chainBytes;
            if ((long)data.Length != baseLevelBytes && !hasAuthoredMipChain)
                throw new ArgumentException(
                    "VulkanTransferBatch: data length must match either mip level 0 " +
                    $"({baseLevelBytes} bytes) or the complete mip chain ({chainBytes} bytes for " +
                    $"{vkImage.Descriptor.Width}x{vkImage.Descriptor.Height} " +
                    $"{vkImage.Descriptor.Format}), but was {data.Length}.",
                    nameof(data)
                    );

            if (vkImage.Descriptor.MipLevels > 1 && !hasAuthoredMipChain)
                vkImage.ValidateMipGenerationSupport();

            VulkanStagingBuffer staging = new(_vkApi, _vkDevice, _allocator, (ulong)data.Length);
            try
            {
                fixed (byte* src = data)
                    System.Buffer.MemoryCopy(
                        src,
                        staging.MappedPointer,
                        (long)staging.Size,
                        data.Length
                        );

                _imageUploads.Add(new PendingImageUpload(
                    staging,
                    vkImage,
                    hasAuthoredMipChain
                    )
                );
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
                    stagingOwnership
                    );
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
                    &region
                    );

                // Memory barrier: transfer write → appropriate read stage.
                (PipelineStageFlags dstStage, AccessFlags dstAccess) = GetBufferBarrierTarget(
                    upload.Destination.Descriptor
                    );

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
                    0, null
                    );
            }
        }

        private void RecordImageCopies(CommandBuffer commandBuffer)
        {
            foreach (PendingImageUpload upload in _imageUploads)
            {
                VulkanImage img = upload.Destination;

                // Transition the complete chain to TransferDst. Level 0 receives the upload;
                // the remaining levels are populated by filtered blits below.
                ImageMemoryBarrier toTransfer = new()
                {
                    SType               = StructureType.ImageMemoryBarrier,
                    OldLayout           = ImageLayout.Undefined,
                    NewLayout           = ImageLayout.TransferDstOptimal,
                    SrcQueueFamilyIndex = Vk.QueueFamilyIgnored,
                    DstQueueFamilyIndex = Vk.QueueFamilyIgnored,
                    Image               = img.Handle,
                    SubresourceRange    = new ImageSubresourceRange(
                        ImageAspectFlags.ColorBit, 0, img.Descriptor.MipLevels, 0, 1
                        ),
                    SrcAccessMask       = 0,
                    DstAccessMask       = AccessFlags.TransferWriteBit
                };

                _vkApi.CmdPipelineBarrier(
                    commandBuffer,
                    PipelineStageFlags.TopOfPipeBit,
                    PipelineStageFlags.TransferBit,
                    0, 0, null, 0, null, 1, &toTransfer
                    );

                if (upload.HasAuthoredMipChain)
                {
                    ulong offset = 0;
                    for (uint level = 0; level < img.Descriptor.MipLevels; level++)
                    {
                        uint width = Math.Max(1u, img.Descriptor.Width >> checked((int)level));
                        uint height = Math.Max(1u, img.Descriptor.Height >> checked((int)level));
                        BufferImageCopy copy = new()
                        {
                            BufferOffset = offset,
                            BufferRowLength = 0,
                            BufferImageHeight = 0,
                            ImageSubresource = new ImageSubresourceLayers(
                                ImageAspectFlags.ColorBit,
                                level,
                                0,
                                1
                                ),
                            ImageOffset = new Offset3D(
                                0,
                                0,
                                0
                                ),
                            ImageExtent = new Extent3D(
                                width,
                                height,
                                1
                                )
                        };
                        _vkApi.CmdCopyBufferToImage(commandBuffer, upload.Staging.Handle, img.Handle,
                            ImageLayout.TransferDstOptimal, 1, &copy
                        );
                        offset += checked((ulong)img.Descriptor.GetMipLevelByteCount(level));
                    }

                    ImageMemoryBarrier toShaderRead = new()
                    {
                        SType = StructureType.ImageMemoryBarrier,
                        OldLayout = ImageLayout.TransferDstOptimal,
                        NewLayout = ImageLayout.ShaderReadOnlyOptimal,
                        SrcQueueFamilyIndex = Vk.QueueFamilyIgnored,
                        DstQueueFamilyIndex = Vk.QueueFamilyIgnored,
                        Image = img.Handle,
                        SubresourceRange = new ImageSubresourceRange(
                            ImageAspectFlags.ColorBit,
                            0,
                            img.Descriptor.MipLevels,
                            0,
                            1
                            ),
                        SrcAccessMask = AccessFlags.TransferWriteBit,
                        DstAccessMask = AccessFlags.ShaderReadBit
                    };
                    _vkApi.CmdPipelineBarrier(commandBuffer, PipelineStageFlags.TransferBit,
                        PipelineStageFlags.FragmentShaderBit, 0, 0, null, 0, null, 1, &toShaderRead
                    );
                }

                else
                {
                    BufferImageCopy copy = new()
                    {
                        BufferOffset = 0,
                        BufferRowLength = 0,
                        BufferImageHeight = 0,
                        ImageSubresource = new ImageSubresourceLayers(
                            ImageAspectFlags.ColorBit,
                            0,
                            0,
                            1
                            ),
                        ImageOffset = new Offset3D(
                            0,
                            0,
                            0
                            ),
                        ImageExtent = new Extent3D(
                            img.Descriptor.Width,
                            img.Descriptor.Height,
                            1
                            )
                    };
                    _vkApi.CmdCopyBufferToImage(commandBuffer, upload.Staging.Handle, img.Handle,
                        ImageLayout.TransferDstOptimal, 1, &copy
                    );
                    GenerateMipmaps(commandBuffer, img);
                }
            }
        }

        private void GenerateMipmaps(CommandBuffer commandBuffer, VulkanImage image)
        {
            uint mipLevels = image.Descriptor.MipLevels;

            for (uint level = 1; level < mipLevels; level++)
            {
                ImageMemoryBarrier sourceReady = new()
                {
                    SType               = StructureType.ImageMemoryBarrier,
                    OldLayout           = ImageLayout.TransferDstOptimal,
                    NewLayout           = ImageLayout.TransferSrcOptimal,
                    SrcQueueFamilyIndex = Vk.QueueFamilyIgnored,
                    DstQueueFamilyIndex = Vk.QueueFamilyIgnored,
                    Image               = image.Handle,
                    SubresourceRange    = new ImageSubresourceRange(
                        ImageAspectFlags.ColorBit, level - 1, 1, 0, 1
                        ),
                    SrcAccessMask       = AccessFlags.TransferWriteBit,
                    DstAccessMask       = AccessFlags.TransferReadBit
                };

                _vkApi.CmdPipelineBarrier(
                    commandBuffer,
                    PipelineStageFlags.TransferBit,
                    PipelineStageFlags.TransferBit,
                    0, 0, null, 0, null, 1, &sourceReady
                    );

                uint sourceWidth  = Math.Max(1u, image.Descriptor.Width >> (int)(level - 1));
                uint sourceHeight = Math.Max(1u, image.Descriptor.Height >> (int)(level - 1));
                uint targetWidth  = Math.Max(1u, image.Descriptor.Width >> (int)level);
                uint targetHeight = Math.Max(1u, image.Descriptor.Height >> (int)level);

                ImageBlit blit = new()
                {
                    SrcSubresource = new ImageSubresourceLayers(
                        ImageAspectFlags.ColorBit, level - 1, 0, 1
                        ),
                    DstSubresource = new ImageSubresourceLayers(
                        ImageAspectFlags.ColorBit, level, 0, 1
                        )
                };
                blit.SrcOffsets[0] = new Offset3D(
                    0,
                    0,
                    0
                    );
                blit.SrcOffsets[1] = new Offset3D(
                    (int)sourceWidth,
                    (int)sourceHeight,
                    1
                    );
                blit.DstOffsets[0] = new Offset3D(
                    0,
                    0,
                    0
                    );
                blit.DstOffsets[1] = new Offset3D(
                    (int)targetWidth,
                    (int)targetHeight,
                    1
                    );

                _vkApi.CmdBlitImage(
                    commandBuffer,
                    image.Handle,
                    ImageLayout.TransferSrcOptimal,
                    image.Handle,
                    ImageLayout.TransferDstOptimal,
                    1,
                    &blit,
                    Filter.Linear
                    );
            }

            if (mipLevels > 1)
            {
                ImageMemoryBarrier generatedLevels = new()
                {
                    SType               = StructureType.ImageMemoryBarrier,
                    OldLayout           = ImageLayout.TransferSrcOptimal,
                    NewLayout           = ImageLayout.ShaderReadOnlyOptimal,
                    SrcQueueFamilyIndex = Vk.QueueFamilyIgnored,
                    DstQueueFamilyIndex = Vk.QueueFamilyIgnored,
                    Image               = image.Handle,
                    SubresourceRange    = new ImageSubresourceRange(
                        ImageAspectFlags.ColorBit, 0, mipLevels - 1, 0, 1
                        ),
                    SrcAccessMask       = AccessFlags.TransferReadBit,
                    DstAccessMask       = AccessFlags.ShaderReadBit
                };

                _vkApi.CmdPipelineBarrier(
                    commandBuffer,
                    PipelineStageFlags.TransferBit,
                    PipelineStageFlags.FragmentShaderBit,
                    0, 0, null, 0, null, 1, &generatedLevels
                    );
            }

            ImageMemoryBarrier lastLevel = new()
            {
                SType               = StructureType.ImageMemoryBarrier,
                OldLayout           = ImageLayout.TransferDstOptimal,
                NewLayout           = ImageLayout.ShaderReadOnlyOptimal,
                SrcQueueFamilyIndex = Vk.QueueFamilyIgnored,
                DstQueueFamilyIndex = Vk.QueueFamilyIgnored,
                Image               = image.Handle,
                SubresourceRange    = new ImageSubresourceRange(
                    ImageAspectFlags.ColorBit, mipLevels - 1, 1, 0, 1
                    ),
                SrcAccessMask       = AccessFlags.TransferWriteBit,
                DstAccessMask       = AccessFlags.ShaderReadBit
            };

            _vkApi.CmdPipelineBarrier(
                commandBuffer,
                PipelineStageFlags.TransferBit,
                PipelineStageFlags.FragmentShaderBit,
                0, 0, null, 0, null, 1, &lastLevel
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // BARRIER HELPERS
        // ════════════════════════════════════════════════════════════════════════════════
        private static (PipelineStageFlags Stage, AccessFlags Access) GetBufferBarrierTarget(
            GraphicsBufferDescriptor descriptor
            )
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

            if (_vkApi.AllocateCommandBuffers(
                _vkDevice,
                ref allocInfo,
                out CommandBuffer cb
                ) != Result.Success)
                throw new InvalidOperationException(
                    "VulkanTransferBatch: Failed to allocate command buffer."
                    );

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
                throw new InvalidOperationException(
                    "VulkanTransferBatch: Failed to begin command buffer."
                    );
        }

        private void EndCommandBuffer(CommandBuffer cb)
        {
            if (_vkApi.EndCommandBuffer(cb) != Result.Success)
                throw new InvalidOperationException(
                    "VulkanTransferBatch: Failed to end command buffer."
                    );
        }

        private Fence CreateFence()
        {
            FenceCreateInfo fenceInfo = new() { SType = StructureType.FenceCreateInfo };

            if (_vkApi.CreateFence(
                _vkDevice,
                ref fenceInfo,
                null,
                out Fence fence
                ) != Result.Success)
                throw new InvalidOperationException(
                    "VulkanTransferBatch: Failed to create fence."
                    );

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

            if (_vkApi.QueueSubmit(
                _submitQueue,
                1,
                ref submitInfo,
                fence
                ) != Result.Success)
                throw new InvalidOperationException(
                    "VulkanTransferBatch: Failed to submit command buffer."
                    );
        }

        private void FreeCommandBuffer(CommandBuffer cb)
        {
            if (cb.Handle != 0)
                _vkApi.FreeCommandBuffers(
                    _vkDevice,
                    _transferCommandPool,
                    1,
                    &cb
                    );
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
                    "VulkanTransferBatch: This batch has already been submitted and cannot accept more operations."
                    );
        }
    }
}
