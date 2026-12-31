using Xunit;

using TKingEngine.Neutral.Graphics.Buffer;
using TKingEngine.Neutral.Graphics.Commands;
using TKingEngine.Neutral.Graphics.Commands.Draw;
using TKingEngine.Neutral.Graphics.Commands.Encoder;
using TKingEngine.Neutral.Graphics.Commands.Submission;
using TKingEngine.Neutral.Graphics.Device;
using TKingEngine.Neutral.Graphics.Image;
using TKingEngine.Neutral.Graphics.Presentation;
using TKingEngine.Neutral.Graphics.Primitives;
using TKingEngine.Neutral.Graphics.Sampler;
using TKingEngine.Neutral.Graphics.Transfer;

namespace TKingEngine.Tests.Graphics.Commands
{
    public sealed class RecordingGraphicsCommandEncoderTests
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // TEST DOUBLES
        // ════════════════════════════════════════════════════════════════════════════════
        private sealed class StubDevice : GraphicsDevice
        {
            public override GraphicsAdapter      Adapter      => new() { Name = "Stub" };
            public override GraphicsCapabilities Capabilities => new();

            public override GraphicsBuffer CreateBuffer(GraphicsBufferDescriptor d)
                => throw new NotImplementedException();
            public override GraphicsBuffer CreateBuffer(GraphicsBufferDescriptor d, ReadOnlySpan<byte> data)
                => throw new NotImplementedException();
            public override GraphicsImage CreateImage(GraphicsImageDescriptor d)
                => throw new NotImplementedException();
            public override GraphicsImage CreateImage(GraphicsImageDescriptor d, ReadOnlySpan<byte> data)
                => throw new NotImplementedException();
            public override GraphicsImageView    CreateImageView(GraphicsImage image, GraphicsImageViewDescriptor d)  => throw new NotImplementedException();
            public override GraphicsSampler      CreateSampler(GraphicsSamplerDescriptor d)      => throw new NotImplementedException();
            public override GraphicsCommandEncoder CreateCommandEncoder()                        => throw new NotImplementedException();
            public override GraphicsTransferBatch  CreateTransferBatch()                        => throw new NotImplementedException();
            public override GraphicsTransferFence  CreateQueueFence()                           => throw new NotImplementedException();
            public override void WriteBuffer(GraphicsBuffer buffer, ReadOnlySpan<byte> data)   => throw new NotImplementedException();
            public override void WaitIdle()
            {
            }
            public override void Dispose()
            {
            }
        }

        private sealed class StubPresenter : GraphicsPresenter
        {
            public override GraphicsDevice   Device  => throw new NotImplementedException();
            public override GraphicsSurface  Surface => throw new NotImplementedException();
            public override GraphicsExtent2D Extent  => new(0, 0);
            public override void Resize(GraphicsExtent2D extent)
            {
            }
            public override void Present(GraphicsSubmission submission)
            {
            }
            public override void Dispose()
            {
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // NORMAL PATHS
        // ════════════════════════════════════════════════════════════════════════════════
        [Fact]
        public void Finish_WithoutRecording_Succeeds()
        {
            using var encoder = CreateEncoder();
            var submission = encoder.Finish(frameId: 1);
            Assert.NotNull(submission);
            Assert.Equal(1UL, submission.FrameId);
        }

        [Fact]
        public void Finish_AfterRenderSectionDisposed_Succeeds()
        {
            using var encoder = CreateEncoder();
            var render = encoder.BeginRender(CreatePresenter());
            render.Dispose();

            var submission = encoder.Finish(1);

            Assert.NotNull(submission);
        }

        [Fact]
        public void Finish_EmptyRecording_ReturnsSubmissionWithCorrectFrameId()
        {
            using var encoder = CreateEncoder();
            var submission = encoder.Finish(42UL);
            Assert.Equal(42UL, submission.FrameId);
            Assert.Empty(submission.Draws);
        }

        [Fact]
        public void BeginRender_ReturnsNonNullEncoder()
        {
            using var encoder = CreateEncoder();
            using var render = encoder.BeginRender(CreatePresenter());
            Assert.NotNull(render);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DOUBLE-FINISH GUARD
        // ════════════════════════════════════════════════════════════════════════════════
        [Fact]
        public void Finish_CalledTwice_Throws()
        {
            using var encoder = CreateEncoder();
            encoder.Finish(1);
            Assert.Throws<InvalidOperationException>(() => encoder.Finish(2));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ACTIVE RENDER ENCODER GUARD
        // ════════════════════════════════════════════════════════════════════════════════
        [Fact]
        public void Finish_WhileRenderEncoderActive_Throws()
        {
            using var encoder = CreateEncoder();
            using var render = encoder.BeginRender(CreatePresenter());
            Assert.Throws<InvalidOperationException>(() => encoder.Finish(1));
        }

        [Fact]
        public void BeginRender_WhileRenderEncoderActive_Throws()
        {
            using var encoder = CreateEncoder();
            using var render1 = encoder.BeginRender(CreatePresenter());
            Assert.Throws<InvalidOperationException>(() => encoder.BeginRender(CreatePresenter()));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SEQUENTIAL RENDER SECTIONS
        // ════════════════════════════════════════════════════════════════════════════════
        [Fact]
        public void BeginRender_AfterRenderEncoderDisposed_Succeeds()
        {
            using var encoder = CreateEncoder();

            var render1 = encoder.BeginRender(CreatePresenter());
            render1.Dispose();

            using var render2 = encoder.BeginRender(CreatePresenter());

            Assert.NotNull(render2);
        }

        [Fact]
        public void Finish_AfterMultipleSequentialRenderSections_Succeeds()
        {
            using var encoder = CreateEncoder();

            var r1 = encoder.BeginRender(CreatePresenter());
            r1.Dispose();

            var r2 = encoder.BeginRender(CreatePresenter());
            r2.Dispose();

            var submission = encoder.Finish(99);

            Assert.Equal(99UL, submission.FrameId);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FINISHED-STATE GUARD
        // ════════════════════════════════════════════════════════════════════════════════
        [Fact]
        public void BeginRender_AfterFinish_Throws()
        {
            using var encoder = CreateEncoder();
            encoder.Finish(1);
            Assert.Throws<InvalidOperationException>(() => encoder.BeginRender(CreatePresenter()));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSAL
        // ════════════════════════════════════════════════════════════════════════════════
        [Fact]
        public void Dispose_CalledMultipleTimes_IsIdempotent()
        {
            var encoder = CreateEncoder();
            encoder.Dispose();
            encoder.Dispose();
        }

        [Fact]
        public void BeginRender_AfterDispose_ThrowsObjectDisposedException()
        {
            var encoder = CreateEncoder();
            encoder.Dispose();
            Assert.Throws<ObjectDisposedException>(() => encoder.BeginRender(CreatePresenter()));
        }

        [Fact]
        public void Finish_AfterDispose_ThrowsObjectDisposedException()
        {
            var encoder = CreateEncoder();
            encoder.Dispose();
            Assert.Throws<ObjectDisposedException>(() => encoder.Finish(1));
        }

        [Fact]
        public void Dispose_WhileRenderEncoderActive_ThenRenderDispose_DoesNotThrow()
        {
            // ═══ The encoder is disposed while a render encoder is outstanding.
            // ═══ When the render encoder is eventually disposed, the callback must
            // ═══ be a safe no-op rather than corrupting encoder state.
            var encoder = CreateEncoder();
            var render  = encoder.BeginRender(CreatePresenter());
            encoder.Dispose();

            render.Dispose();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // NULL ARGUMENT GUARD
        // ════════════════════════════════════════════════════════════════════════════════
        [Fact]
        public void BeginRender_WithNullPresenter_ThrowsArgumentNullException()
        {
            using var encoder = CreateEncoder();
            Assert.Throws<ArgumentNullException>(() => encoder.BeginRender(null!));
        }

        [Fact]
        public void BeginRender_NullPresenter_DoesNotTransitionState()
        {
            // ═══ Verify that a failed BeginRender call due to null does not corrupt state.
            using var encoder = CreateEncoder();
            try
            {
                encoder.BeginRender(null!);
            } 

catch (ArgumentNullException)
{
}
            // ═══ Encoder must still be in Ready state and able to Finish.
            var submission = encoder.Finish(1);
            Assert.NotNull(submission);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RENDER ENCODER LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        [Fact]
        public void RenderEncoder_Draw_AfterDispose_ThrowsObjectDisposedException()
        {
            using var encoder = CreateEncoder();
            var render = encoder.BeginRender(CreatePresenter());
            render.Dispose();

            // ═══ Pass default to reach the disposal guard before argument validation.
            Assert.Throws<ObjectDisposedException>(() => render.Draw(default));
        }

        [Fact]
        public void RenderEncoder_DrawScissored_AfterDispose_ThrowsObjectDisposedException()
        {
            using var encoder = CreateEncoder();
            var render = encoder.BeginRender(CreatePresenter());
            render.Dispose();

            Assert.Throws<ObjectDisposedException>(() => render.DrawScissored(default(GraphicsScissoredDrawCommand)));
        }

        [Fact]
        public void RenderEncoder_Dispose_CalledMultipleTimes_IsIdempotent()
        {
            using var encoder = CreateEncoder();
            var render = encoder.BeginRender(CreatePresenter());
            render.Dispose();
            render.Dispose();
        }

        [Fact]
        public void RenderEncoder_DisposedTwice_DoesNotCallbackTwice()
        {
            // ═══ A second Dispose on the render encoder must not push the parent encoder
            // ═══ from Ready back into an inconsistent state.
            using var encoder = CreateEncoder();
            var render = encoder.BeginRender(CreatePresenter());
            render.Dispose(); // encoder → Ready

            render.Dispose(); // must not re-enter OnRenderEncoderEnded

            // ═══ Encoder must still be in Ready state, not Recording.
            var submission = encoder.Finish(1);
            Assert.NotNull(submission);
        }

        [Fact]
        public void RenderEncoder_CommandEncoder_ReferencesParent()
        {
            using var encoder = CreateEncoder();
            using var render  = encoder.BeginRender(CreatePresenter());

            Assert.Same(encoder, render.CommandEncoder);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PARENT INVALIDATION
        // ════════════════════════════════════════════════════════════════════════════════
        [Fact]
        public void RenderEncoder_Draw_AfterParentDispose_ThrowsObjectDisposedException()
        {
            var encoder = CreateEncoder();
            var render  = encoder.BeginRender(CreatePresenter());
            encoder.Dispose();

            // ═══ The parent must have invalidated the child; Draw must not silently succeed.
            Assert.Throws<ObjectDisposedException>(() => render.Draw(default));
        }

        [Fact]
        public void RenderEncoder_DrawScissored_AfterParentDispose_ThrowsObjectDisposedException()
        {
            var encoder = CreateEncoder();
            var render  = encoder.BeginRender(CreatePresenter());
            encoder.Dispose();

            Assert.Throws<ObjectDisposedException>(() => render.DrawScissored(default(GraphicsScissoredDrawCommand)));
        }

        [Fact]
        public void RenderEncoder_Dispose_AfterParentDispose_DoesNotCorruptParentState()
        {
            // ═══ Disposing the child after the parent must not invoke OnRenderEncoderEnded
            // ═══ and must not move the parent out of Disposed state.
            var encoder = CreateEncoder();
            var render  = encoder.BeginRender(CreatePresenter());
            encoder.Dispose();

            render.Dispose();

            // ═══ Parent must remain Disposed: Finish throws ObjectDisposedException, not
            // ═══ InvalidOperationException.
            Assert.Throws<ObjectDisposedException>(() => encoder.Finish(1));
        }

        private static RecordingGraphicsCommandEncoder CreateEncoder()
            => new(new StubDevice());

        private static StubPresenter CreatePresenter()
            => new();
    }
}
