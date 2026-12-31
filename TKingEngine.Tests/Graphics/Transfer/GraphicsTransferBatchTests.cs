using Xunit;

using TKingEngine.Neutral.Graphics.Buffer;
using TKingEngine.Neutral.Graphics.Commands.Encoder;
using TKingEngine.Neutral.Graphics.Device;
using TKingEngine.Neutral.Graphics.Image;
using TKingEngine.Neutral.Graphics.Sampler;
using TKingEngine.Neutral.Graphics.Transfer;

namespace TKingEngine.Tests.Graphics.Transfer
{
    /// <summary>
    ///     Unit tests for <see cref="GraphicsTransferBatch"/> and <see cref="GraphicsTransferFence"/>
    ///     contract semantics using stub implementations.
    ///     These tests verify the generic API contract without requiring a live Vulkan device.
    /// </summary>
    public sealed class GraphicsTransferBatchTests
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // TEST DOUBLES
        // ════════════════════════════════════════════════════════════════════════════════
        private sealed class StubDevice : GraphicsDevice
        {
            public override GraphicsAdapter      Adapter      => new() { Name = "Stub" };
            public override GraphicsCapabilities Capabilities => new();

            public override GraphicsBuffer CreateBuffer(GraphicsBufferDescriptor d)                         => throw new NotImplementedException();
            public override GraphicsBuffer CreateBuffer(GraphicsBufferDescriptor d, ReadOnlySpan<byte> data)=> throw new NotImplementedException();
            public override GraphicsImage  CreateImage(GraphicsImageDescriptor d)                           => throw new NotImplementedException();
            public override GraphicsImage  CreateImage(GraphicsImageDescriptor d, ReadOnlySpan<byte> data)  => throw new NotImplementedException();
            public override GraphicsImageView   CreateImageView(GraphicsImage image, GraphicsImageViewDescriptor d) => throw new NotImplementedException();
            public override GraphicsSampler     CreateSampler(GraphicsSamplerDescriptor d)        => throw new NotImplementedException();
            public override GraphicsCommandEncoder CreateCommandEncoder()                         => throw new NotImplementedException();
            public override GraphicsTransferBatch  CreateTransferBatch()                         => new StubTransferBatch(this);
            public override GraphicsTransferFence  CreateQueueFence()                            => new StubAlreadySignalledFence();
            public override void WriteBuffer(GraphicsBuffer buffer, ReadOnlySpan<byte> data)
            {
            }
            public override void WaitIdle()
            {
            }
            public override void Dispose()
            {
            }
        }

        private sealed class StubAlreadySignalledFence : GraphicsTransferFence
        {
            private bool _disposed;

            public override bool IsComplete => true;

            public bool IsDisposed => _disposed;
            public override void Wait()
            {
            }
            public override void Dispose()
            {
                _disposed = true;
            }
        }

        private sealed class StubTransferBatch : GraphicsTransferBatch
        {
            private readonly List<(string Kind, int Size)> _operations = new();
            private          bool                          _submitted;
            private          bool                          _disposed;

            public override GraphicsDevice Device { get; }

            public IReadOnlyList<(string Kind, int Size)> RecordedOperations => _operations;

            public bool IsSubmitted => _submitted;
            public bool IsDisposed  => _disposed;

            public StubTransferBatch(GraphicsDevice device) => Device = device;

            public override void UploadBuffer(GraphicsBuffer destination, ReadOnlySpan<byte> data)
            {
                ThrowIfSubmittedOrDisposed();
                _operations.Add(("Buffer", data.Length));
            }

            public override void UploadImage(GraphicsImage destination, ReadOnlySpan<byte> data)
            {
                ThrowIfSubmittedOrDisposed();
                _operations.Add(("Image", data.Length));
            }

            public override GraphicsTransferFence Submit()
            {
                ThrowIfSubmittedOrDisposed();
                _submitted = true;

                return new StubAlreadySignalledFence();
            }

            public override void Dispose()
            {
                _disposed = true;
                _operations.Clear();
            }

            private void ThrowIfSubmittedOrDisposed()
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                if (_submitted)
                    throw new InvalidOperationException(
                        "Batch already submitted."
                        );
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // TRANSFER BATCH — LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        [Fact]
        public void CreateTransferBatch_ReturnsNonNull()
        {
            using var device = new StubDevice();
            using var batch  = device.CreateTransferBatch();
            Assert.NotNull(batch);
        }

        [Fact]
        public void CreateTransferBatch_DeviceReferenceIsPreserved()
        {
            using var device = new StubDevice();
            using var batch  = device.CreateTransferBatch();
            Assert.Same(device, batch.Device);
        }

        [Fact]
        public void Submit_WithNoOperations_ReturnsNonNullFence()
        {
            using var device = new StubDevice();
            using var batch  = device.CreateTransferBatch();
            using var fence  = batch.Submit();
            Assert.NotNull(fence);
        }

        [Fact]
        public void Submit_CalledTwice_Throws()
        {
            using var device = new StubDevice();
            var batch = (StubTransferBatch)device.CreateTransferBatch();
            using (batch.Submit())
            {
            }

            Assert.Throws<InvalidOperationException>(() => batch.Submit());
        }

        [Fact]
        public void Dispose_WithoutSubmit_IsIdempotent()
        {
            using var device = new StubDevice();
            var batch = (StubTransferBatch)device.CreateTransferBatch();
            batch.Dispose();
            batch.Dispose();
        }

        [Fact]
        public void Dispose_ClearsRecordedOperations()
        {
            using var device = new StubDevice();
            var batch = (StubTransferBatch)device.CreateTransferBatch();
            batch.Dispose();
            Assert.Empty(batch.RecordedOperations);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // TRANSFER BATCH — OPERATION RECORDING
        // ════════════════════════════════════════════════════════════════════════════════
        [Fact]
        public void UploadBuffer_AfterSubmit_Throws()
        {
            using var device = new StubDevice();
            var batch = (StubTransferBatch)device.CreateTransferBatch();
            using (batch.Submit())
            {
            }

            Assert.Throws<InvalidOperationException>(
                () => batch.UploadBuffer(null!, ReadOnlySpan<byte>.Empty)
                );
        }

        [Fact]
        public void UploadImage_AfterSubmit_Throws()
        {
            using var device = new StubDevice();
            var batch = (StubTransferBatch)device.CreateTransferBatch();
            using (batch.Submit())
            {
            }

            Assert.Throws<InvalidOperationException>(
                () => batch.UploadImage(null!, ReadOnlySpan<byte>.Empty)
                );
        }

        [Fact]
        public void UploadBuffer_AfterDispose_ThrowsObjectDisposedException()
        {
            using var device = new StubDevice();
            var batch = (StubTransferBatch)device.CreateTransferBatch();
            batch.Dispose();

            Assert.Throws<ObjectDisposedException>(
                () => batch.UploadBuffer(null!, ReadOnlySpan<byte>.Empty)
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // TRANSFER FENCE — CONTRACT
        // ════════════════════════════════════════════════════════════════════════════════
        [Fact]
        public void TransferFence_IsComplete_ReturnsTrueForSignalledFence()
        {
            var fence = new StubAlreadySignalledFence();
            Assert.True(fence.IsComplete);
        }

        [Fact]
        public void TransferFence_Wait_DoesNotThrow()
        {
            var fence = new StubAlreadySignalledFence();
            fence.Wait();
        }

        [Fact]
        public void TransferFence_Dispose_IsIdempotent()
        {
            var fence = new StubAlreadySignalledFence();
            fence.Dispose();
            fence.Dispose();
            Assert.True(fence.IsDisposed);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // QUEUE FENCE
        // ════════════════════════════════════════════════════════════════════════════════
        [Fact]
        public void CreateQueueFence_ReturnsNonNull()
        {
            using var device = new StubDevice();
            using var fence  = device.CreateQueueFence();
            Assert.NotNull(fence);
        }

        [Fact]
        public void CreateQueueFence_IsComplete_ForStubDevice()
        {
            using var device = new StubDevice();
            using var fence  = device.CreateQueueFence();
            Assert.True(fence.IsComplete);
        }
    }
}
