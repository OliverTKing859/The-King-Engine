using ImGuiNET;
using System.Numerics;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;
using TKingEngine.Infrastructure.ImGui;
using TKingEngine.Infrastructure.ImGui.Diagnostics;
using TKingEngine.Infrastructure.ImGui.Panels.LeftWing;
using TKingEngine.Infrastructure.ImGui.Panels.RightWing;
using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.ImGui;
using TKingEngine.Internal.Core.Lifecycle.Cycles;

using DearImGui = ImGuiNET.ImGui;

namespace TKingEngine.Root.Engine.Modules;

/// <summary>Composition module that owns the infrastructure debug overlay.</summary>
internal sealed class ImGuiModule : IModule, IEngineDiagnosticsSink, IImGuiFrameSource
{
    private readonly ILogger logger;
    private ImGuiContext? context;
    private bool disposed;
    private ImGuiFrameSnapshot? currentFrame;
    private byte[]? fontAtlasRgba;
    private uint fontAtlasWidth;
    private uint fontAtlasHeight;
    private ulong fontAtlasGeneration;

    public ImGuiModule(ILogger logger)
    {
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        OverlayConfig = new ImGuiConfig();
        Diagnostics = new ImGuiDiagnosticsStore();
    }

    public string Name => "ImGui";
    internal ImGuiConfig OverlayConfig { get; }
    internal ImGuiDiagnosticsStore Diagnostics { get; }
    public ImGuiFrameSnapshot? CurrentFrame => Volatile.Read(ref currentFrame);

    internal void RebuildFontAtlas()
    {
        if (context is null)
            return;

        context.RebuildFontAtlas();
        fontAtlasRgba = null;
        Interlocked.Increment(ref fontAtlasGeneration);
    }

    public void Build() { }
    public void Config() { }

    public void Wire(IModuleContext context, IServiceContext services)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(services);
    }

    public void Validate() { }
    public void Activate() { }

    public void Runtime(IRuntimeRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        registry.RegisterRender(new RenderAdapter(this));
    }

    public void Shutdown()
    {
        // The ImGui context is render-thread owned and disposed at the render boundary.
    }

    public void Dispose()
    {
        // Module disposal can run on the Platform thread; do not dispose ImGui here.
        disposed = true;
    }

    internal void DisposeRenderResources()
    {
        context?.Dispose();
        context = null;
    }

    void IEngineDiagnosticsSink.PublishRender(long frameId, double frameAgeMs, double executeTotalMs,
        int queueDepth, int inFlightFrames, uint width, uint height)
        => Diagnostics.PublishRender(new RenderDiagnostics(
            frameId, frameAgeMs, double.NaN, double.NaN, double.NaN, double.NaN,
            double.NaN, double.NaN, executeTotalMs, queueDepth, inFlightFrames, width, height,
            double.NaN, double.NaN, double.NaN));

    void IEngineDiagnosticsSink.PublishRenderSchedule(long opportunitySequence, double tickIntervalMs,
        double waitDurationMs, double executeDurationMs)
    {
        RenderDiagnostics previous = Diagnostics.Snapshot.Render;
        Diagnostics.PublishRender(previous with
        {
            TickIntervalMs = tickIntervalMs,
            WaitDurationMs = waitDurationMs,
            ExecutionDurationMs = executeDurationMs
        });
    }

    void IEngineDiagnosticsSink.PublishGame(long updateSequence, double deltaTime, double updateDurationMs,
        long inputSequence, double inputAgeMs, long resizeSequence, double tickIntervalMs, double waitDurationMs)
        => Diagnostics.PublishGame(new GameDiagnostics(
            updateSequence, deltaTime, updateDurationMs, inputSequence, inputAgeMs, resizeSequence,
            tickIntervalMs, waitDurationMs));

    void IEngineDiagnosticsSink.PublishPlatform(long updateCallbackSequence, double updateIntervalMs,
        double updateDurationMs, long renderCallbackSequence, double renderIntervalMs,
        double renderDurationMs, long resizeSequence, uint width, uint height)
        => Diagnostics.PublishPlatform(new PlatformDiagnostics(
            updateCallbackSequence, updateIntervalMs, updateDurationMs,
            renderCallbackSequence, renderIntervalMs, renderDurationMs,
            resizeSequence, width, height));

    private void RenderOnRenderThread()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        ImGuiDiagnosticsSnapshot snapshot = Diagnostics.Snapshot;
        context ??= new ImGuiContext();
        DearImGui.GetIO().FontGlobalScale = Math.Max(0.5f, OverlayConfig.UiScale);
        context.BeginFrame(snapshot.Render.Width, snapshot.Render.Height, (float)snapshot.Game.DeltaTime);

        if (OverlayConfig.Enabled)
        {
            if (OverlayConfig.ShowLeftWing)
                LeftWing.Draw(snapshot, OverlayConfig);
            if (OverlayConfig.ShowRightWing)
                RightWing.Draw(snapshot, OverlayConfig, snapshot.Render.Width);
        }

        context.EndFrame();
        PublishDrawData(snapshot.Render.Width, snapshot.Render.Height);
    }

    private unsafe void PublishDrawData(uint width, uint height)
    {
        ImDrawDataPtr drawData = DearImGui.GetDrawData();
        List<ImGuiVertex> vertices = [];
        List<ushort> indices = [];
        List<ImGuiDrawCommand> commands = [];

        for (int listIndex = 0; listIndex < drawData.CmdListsCount; listIndex++)
        {
            ImDrawListPtr drawList = drawData.CmdLists[listIndex];
            int vertexBase = vertices.Count;
            int indexBase = indices.Count;

            for (int i = 0; i < drawList.VtxBuffer.Size; i++)
            {
                ImDrawVertPtr vertex = drawList.VtxBuffer[i];
                vertices.Add(new ImGuiVertex(
                    width > 0 ? (vertex.NativePtr->pos.X / width * 2f) - 1f : -1f,
                    height > 0 ? 1f - (vertex.NativePtr->pos.Y / height * 2f) : 1f,
                    vertex.NativePtr->uv.X,
                    vertex.NativePtr->uv.Y,
                    vertex.NativePtr->col));
            }

            for (int i = 0; i < drawList.IdxBuffer.Size; i++)
                indices.Add(drawList.IdxBuffer[i]);

            for (int i = 0; i < drawList.CmdBuffer.Size; i++)
            {
                ImDrawCmdPtr command = drawList.CmdBuffer[i];
                Vector4 clip = command.ClipRect;
                commands.Add(new ImGuiDrawCommand(
                    checked((int)command.ElemCount),
                    checked(indexBase + (int)command.IdxOffset),
                    checked(vertexBase + (int)command.VtxOffset),
                    command.TextureId == IntPtr.Zero
                        ? ImGuiTextureHandle.FontAtlas
                        : new ImGuiTextureHandle(checked((ulong)command.TextureId.ToInt64())),
                    new ImGuiClipRect(clip.X, clip.Y, clip.Z, clip.W)));
            }
        }

        if (fontAtlasRgba is null)
        {
            (fontAtlasRgba, fontAtlasWidth, fontAtlasHeight) = context!.CopyFontAtlasRgba();
            fontAtlasGeneration++;
        }

        Volatile.Write(ref currentFrame, new ImGuiFrameSnapshot(
            width,
            height,
            vertices.ToArray(),
            indices.ToArray(),
            commands.ToArray(),
            fontAtlasRgba,
            fontAtlasWidth,
            fontAtlasHeight,
            fontAtlasGeneration));

    }

    private sealed class RenderAdapter : IRenderable
    {
        private readonly ImGuiModule module;

        public RenderAdapter(ImGuiModule module)
            => this.module = module;

        public void Render()
            => module.RenderOnRenderThread();
    }
}
