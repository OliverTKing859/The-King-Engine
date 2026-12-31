using Xunit;

using TKingEngine.Internal.Core.Overlay;

using TKingEngine.Modules.Renderer.Overlay;

using TKingEngine.Neutral.Graphics.Binding.Buffer;
using TKingEngine.Neutral.Graphics.Buffer;
using TKingEngine.Neutral.Graphics.Commands.Encoder;
using TKingEngine.Neutral.Graphics.Device;
using TKingEngine.Neutral.Graphics.Image;
using TKingEngine.Neutral.Graphics.Sampler;
using TKingEngine.Neutral.Graphics.Transfer;

namespace TKingEngine.Tests.Modules.Renderer
{
    /// <summary>
    ///     Verifies the buffer-reuse pool behavior of <see cref="OverlayGpuResources"/>.
    /// </summary>
    public sealed class OverlayGpuResourcesPoolTests
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // TEST DOUBLES
        // ════════════════════════════════════════════════════════════════════════════════

        private sealed class TrackingBuffer : GraphicsBuffer
        {
            private bool _isDisposed;
            public bool IsDisposed => _isDisposed;
            public int WriteCallCount { get; private set; }
            public int LastWriteLength { get; private set; }

            public override GraphicsBufferDescriptor Descriptor { get; }

            public TrackingBuffer(GraphicsBufferDescriptor descriptor)
            {
                Descriptor = descriptor;
            }

            public void RecordWrite(int length)
            {
                WriteCallCount++;
                LastWriteLength = length;
            }

            public override void Dispose()
            {
                _isDisposed = true;
            }
        }

        private sealed class TrackingDevice : GraphicsDevice
        {
            public List<TrackingBuffer> CreatedBuffers { get; } = new();
            public List<(TrackingBuffer Buffer, int Length)> Writes { get; } = new();

            public override GraphicsAdapter      Adapter      => new() { Name = "Tracking" };
            public override GraphicsCapabilities Capabilities => new();

            public override GraphicsBuffer CreateBuffer(GraphicsBufferDescriptor descriptor)
            {
                var buf = new TrackingBuffer(descriptor);
                CreatedBuffers.Add(buf);

                return buf;
            }

            public override GraphicsBuffer CreateBuffer(GraphicsBufferDescriptor d, ReadOnlySpan<byte> data)
                => CreateBuffer(d);

            public override void WriteBuffer(GraphicsBuffer buffer, ReadOnlySpan<byte> data)
            {
                if (buffer is TrackingBuffer tb)
                {
                    tb.RecordWrite(data.Length);
                    Writes.Add((tb, data.Length));
                }
            }

            public override GraphicsImage CreateImage(GraphicsImageDescriptor d)
                => throw new NotImplementedException();
            public override GraphicsImage CreateImage(GraphicsImageDescriptor d, ReadOnlySpan<byte> data)
                => throw new NotImplementedException();
            public override GraphicsImageView   CreateImageView(GraphicsImage image, GraphicsImageViewDescriptor d)
                => throw new NotImplementedException();
            public override GraphicsSampler     CreateSampler(GraphicsSamplerDescriptor d)
                => throw new NotImplementedException();
            public override GraphicsCommandEncoder CreateCommandEncoder()
                => throw new NotImplementedException();
            public override GraphicsTransferBatch  CreateTransferBatch()
                => throw new NotImplementedException();
            public override GraphicsTransferFence  CreateQueueFence()
                => throw new NotImplementedException();
            public override void WaitIdle()
            {
            }
            public override void Dispose()
            {
            }
        }

        private sealed class FakeLogger : TKingEngine.API.Infrastructure.Logger.ILogger
        {
            public TKingEngine.API.Infrastructure.Logger.Level.LogLevel MinimumLevel { get; set; } =
                TKingEngine.API.Infrastructure.Logger.Level.LogLevel.Info;
            public bool IsEnableDebug { get; set; } = false;
            public void Trace(
                TKingEngine.API.Infrastructure.Logger.Category.LogCategory c,
                string                                                     ctx,
                string                                                     msg
                )
            {
            }
            public void Debug(
                TKingEngine.API.Infrastructure.Logger.Category.LogCategory c,
                string                                                     ctx,
                string                                                     msg
                )
            {
            }
            public void Info(
                TKingEngine.API.Infrastructure.Logger.Category.LogCategory c,
                string                                                     ctx,
                string                                                     msg
                )
            {
            }
            public void Warn(
                TKingEngine.API.Infrastructure.Logger.Category.LogCategory c,
                string                                                     ctx,
                string                                                     msg
                )
            {
            }
            public void Error(
                TKingEngine.API.Infrastructure.Logger.Category.LogCategory c,
                string                                                     ctx,
                string                                                     msg
                )
            {
            }
            public void Error(
                TKingEngine.API.Infrastructure.Logger.Category.LogCategory c,
                string                                                     ctx,
                string                                                     msg,
                Exception                                                  ex
                )
            {
            }
            public void Fatal(
                TKingEngine.API.Infrastructure.Logger.Category.LogCategory c,
                string                                                     ctx,
                string                                                     msg
                )
            {
            }
            public void Fatal(
                TKingEngine.API.Infrastructure.Logger.Category.LogCategory c,
                string                                                     ctx,
                string                                                     msg,
                Exception                                                  ex
                )
            {
            }
            public void EnableCategory(string cat)
            {
            }
            public void DisableCategory(string cat)
            {
            }
            public void Enable(string cat, TKingEngine.API.Infrastructure.Logger.Level.LogLevel lvl)
            {
            }
            public void Disable(string cat, TKingEngine.API.Infrastructure.Logger.Level.LogLevel lvl)
            {
            }
            public bool IsEnabled(TKingEngine.API.Infrastructure.Logger.Category.LogCategory category, TKingEngine.API.Infrastructure.Logger.Level.LogLevel level)
                => MinimumLevel <= level && !(level == TKingEngine.API.Infrastructure.Logger.Level.LogLevel.Debug && !IsEnableDebug);

            public bool IsTraceEnabled(TKingEngine.API.Infrastructure.Logger.Category.LogCategory category) => IsEnabled(category, TKingEngine.API.Infrastructure.Logger.Level.LogLevel.Trace);

            public bool IsDebugEnabled(TKingEngine.API.Infrastructure.Logger.Category.LogCategory category) => IsEnabled(category, TKingEngine.API.Infrastructure.Logger.Level.LogLevel.Debug);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // TESTS
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void CreateFrameGeometry_AllocatesBuffersOnFirstCall()
        {
            using var resources = new OverlayGpuResources(new FakeLogger());
            var device   = new TrackingDevice();
            var snapshot = MakeSnapshot();

            resources.CreateFrameGeometry(
                device,
                snapshot,
                frameId: 1
                );

            Assert.Equal(2, device.CreatedBuffers.Count);
        }

        [Fact]
        public void RetireAndReuseFrame_DoesNotAllocateNewBuffers()
        {
            using var resources = new OverlayGpuResources(new FakeLogger());
            var device = new TrackingDevice();
            var snapshot = MakeSnapshot();

            resources.CreateFrameGeometry(
                device,
                snapshot,
                frameId: 1
                );
            int buffersAfterFirst = device.CreatedBuffers.Count;

            resources.RetireFrame(1);

            resources.CreateFrameGeometry(
                device,
                snapshot,
                frameId: 2
                );
            int buffersAfterSecond = device.CreatedBuffers.Count;

            // ═══ No new buffer creation because retired pair was pooled and reused.
            Assert.Equal(buffersAfterFirst, buffersAfterSecond);
        }

        [Fact]
        public void RetireAndReuseFrame_WritesDataToBuffer()
        {
            using var resources = new OverlayGpuResources(new FakeLogger());
            var device = new TrackingDevice();
            var snapshot = MakeSnapshot(vertexCount: 4, indexCount: 6);

            resources.CreateFrameGeometry(
                device,
                snapshot,
                frameId: 1
                );
            resources.RetireFrame(1);
            resources.CreateFrameGeometry(
                device,
                snapshot,
                frameId: 2
                );

            // ═══ Two frames both write vertex and index data (2 writes each = 4 total).
            Assert.Equal(4, device.Writes.Count);
        }

        [Fact]
        public void GrowthOnRetire_AllocatesNewLargerBuffers_WhenCapacityExceeded()
        {
            using var resources = new OverlayGpuResources(new FakeLogger());
            var device = new TrackingDevice();

            var smallSnapshot = MakeSnapshot(vertexCount: 2, indexCount: 3);
            resources.CreateFrameGeometry(
                device,
                smallSnapshot,
                frameId: 1
                );
            int buffersAfterSmall = device.CreatedBuffers.Count;

            resources.RetireFrame(1);

            // ═══ Create a snapshot that is enormously larger to force capacity growth.
            var largeSnapshot = MakeSnapshot(vertexCount: 100_000, indexCount: 200_000);
            resources.CreateFrameGeometry(
                device,
                largeSnapshot,
                frameId: 2
                );

            // ═══ Growth should allocate at least one new buffer (vertex, index, or both).
            Assert.True(device.CreatedBuffers.Count > buffersAfterSmall);
        }

        [Fact]
        public void Dispose_DisposesActiveFrameBuffers()
        {
            var device = new TrackingDevice();
            var resources = new OverlayGpuResources(new FakeLogger());
            var snapshot = MakeSnapshot();

            resources.CreateFrameGeometry(
                device,
                snapshot,
                frameId: 1
                );

            resources.Dispose();

            // ═══ All created tracking buffers should be disposed.
            Assert.All(device.CreatedBuffers, b => Assert.True(b.IsDisposed));
        }

        [Fact]
        public void Dispose_DisposesPooledBuffers()
        {
            var device = new TrackingDevice();
            var resources = new OverlayGpuResources(new FakeLogger());
            var snapshot = MakeSnapshot();

            resources.CreateFrameGeometry(
                device,
                snapshot,
                frameId: 1
                );
            resources.RetireFrame(1); // pair goes into pool

            resources.Dispose();

            // ═══ Pooled buffers must also be disposed.
            Assert.All(device.CreatedBuffers, b => Assert.True(b.IsDisposed));
        }

        [Fact]
        public void CreateFrameGeometry_ReturnsNonNullBinding()
        {
            using var resources = new OverlayGpuResources(new FakeLogger());
            var device = new TrackingDevice();
            var snapshot = MakeSnapshot();

            GraphicsBufferBinding binding = resources.CreateFrameGeometry(
                device,
                snapshot,
                frameId: 1
                );

            Assert.NotNull(binding);
            Assert.NotNull(binding.VertexBuffer);
            Assert.NotNull(binding.IndexBuffer);
        }

        [Fact]
        public void MultipleFramesInFlight_MaintainSeparateBufferPairs()
        {
            using var resources = new OverlayGpuResources(new FakeLogger());
            var device = new TrackingDevice();
            var snapshot = MakeSnapshot();

            // ═══ Two frames in flight simultaneously — each must have its own buffers.
            var binding1 = resources.CreateFrameGeometry(
                device,
                snapshot,
                frameId: 1
                );
            var binding2 = resources.CreateFrameGeometry(
                device,
                snapshot,
                frameId: 2
                );

            Assert.NotSame(binding1.VertexBuffer, binding2.VertexBuffer);
            Assert.NotSame(binding1.IndexBuffer, binding2.IndexBuffer);
        }

        [Fact]
        public void RetireUnknownFrame_IsIgnored()
        {
            using var resources = new OverlayGpuResources(new FakeLogger());
            // ═══ Retiring a frame that was never created should not throw.
            resources.RetireFrame(999);
        }

        [Fact]
        public void CreateFrameGeometry_EmptySnapshot_ProducesValidBinding()
        {
            using var resources = new OverlayGpuResources(new FakeLogger());
            var device   = new TrackingDevice();
            var snapshot = MakeSnapshot(vertexCount: 0, indexCount: 0);

            var binding = resources.CreateFrameGeometry(
                device,
                snapshot,
                frameId: 1
                );

            // ═══ Buffers are created with at least the initial capacity.
            Assert.NotNull(binding.VertexBuffer);
            Assert.NotNull(binding.IndexBuffer);
        }

        private static OverlayFrameSnapshot MakeSnapshot(int vertexCount = 4, int indexCount = 6)
        {
            var vertices = new OverlayVertex[vertexCount];
            var indices  = new ushort[indexCount];
            var commands = new[]
            {
                new OverlayDrawCommand(indexCount, 0, 0, OverlayTextureHandle.FontAtlas,
                    new OverlayClipRect(
                        0,
                        0,
                        100,
                        100
                        )
                )
            };

            return new OverlayFrameSnapshot(
                100, 100, vertices, indices, commands,
                Array.Empty<byte>(), 0, 0, 1
                );
        }
    }
}
