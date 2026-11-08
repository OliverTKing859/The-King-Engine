using System.Numerics;
using ImGuiNET;
using TKingEngine.Infrastructure.ImGui;
using TKingEngine.Infrastructure.ImGui.Panels.LeftWing;
using TKingEngine.Infrastructure.ImGui.Panels.RightWing;
using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Overlay;
using TKingEngine.UI.Config;
using DearImGui = ImGuiNET.ImGui;

namespace TKingEngine.UI.Service;

/// <summary>
///     Encapsulates all Dear ImGui–specific operations for the UI subsystem.
///     All methods that interact with the ImGui context must be called on the owning render thread.
/// </summary>
internal sealed class ImGuiService : IDisposable
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private ImGuiContext? _context;
    private byte[]?       _fontAtlasRgba;
    private uint          _fontAtlasWidth;
    private uint          _fontAtlasHeight;
    private ulong         _fontAtlasGeneration;
    private bool          _frameOpen;
    private bool          _disposed;
    private readonly TKingEngine.Infrastructure.ImGui.ImGuiConfig _imguiConfig = new();

    // Reusable accumulation lists — cleared and repopulated each frame.
    // This avoids allocating new List<T> instances per render call.
    private readonly List<OverlayVertex>      _vertices = new();
    private readonly List<ushort>             _indices  = new();
    private readonly List<OverlayDrawCommand> _commands = new();

    // ════════════════════════════════════════════════════════════════════════════════
    // FRAME LIFECYCLE
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>
    ///     Begins a new ImGui frame. Creates the ImGui context on first call (render thread).
    /// </summary>
    public void BeginFrame(uint width, uint height, float deltaSeconds, UIConfig config)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_frameOpen)
            throw new InvalidOperationException(
                "A UI frame is already open. EndFrame must be called before starting a new frame.");
        _context ??= new ImGuiContext();
        DearImGui.GetIO().FontGlobalScale = Math.Max(0.5f, config.Scale);
        _context.BeginFrame(width, height, deltaSeconds);
        _frameOpen = true;
    }

    /// <summary>Draws the engine diagnostic overlay panels.</summary>
    public void DrawPanels(EngineDiagnosticsSnapshot snapshot, UIConfig config)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        UpdateImGuiConfig(config);
        if (config.ShowLeftWing)
            LeftWing.Draw(snapshot, _imguiConfig);
        if (config.ShowRightWing)
            RightWing.Draw(snapshot, _imguiConfig, snapshot.Render.Width);
    }

    /// <summary>
    ///     Ends the current ImGui frame and renders it.
    ///     Safe to call when no frame is open — returns immediately without error.
    ///     <see cref="_frameOpen"/> is cleared in a <c>finally</c> block so it is
    ///     always reset, even when <see cref="ImGuiContext.EndFrame"/> throws.
    /// </summary>
    public void EndFrame()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_frameOpen)
            return;
        try
        {
            _context!.EndFrame();
        }
        finally
        {
            _frameOpen = false;
        }
    }

    /// <summary>
    ///     Extracts the current Dear ImGui draw data into an immutable
    ///     <see cref="OverlayFrameSnapshot"/> for consumption by the renderer.
    /// </summary>
    public unsafe OverlayFrameSnapshot ExtractFrameSnapshot(uint width, uint height)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        ImDrawDataPtr drawData = DearImGui.GetDrawData();

        _vertices.Clear();
        _indices.Clear();
        _commands.Clear();

        for (int listIndex = 0; listIndex < drawData.CmdListsCount; listIndex++)
        {
            ImDrawListPtr drawList   = drawData.CmdLists[listIndex];
            int           vertexBase = _vertices.Count;
            int           indexBase  = _indices.Count;

            for (int i = 0; i < drawList.VtxBuffer.Size; i++)
            {
                ImDrawVertPtr vertex = drawList.VtxBuffer[i];
                _vertices.Add(new OverlayVertex(
                    width  > 0 ? (vertex.NativePtr->pos.X / width  * 2f) - 1f : -1f,
                    height > 0 ? 1f - (vertex.NativePtr->pos.Y / height * 2f) : 1f,
                    vertex.NativePtr->uv.X,
                    vertex.NativePtr->uv.Y,
                    vertex.NativePtr->col));
            }

            for (int i = 0; i < drawList.IdxBuffer.Size; i++)
                _indices.Add(drawList.IdxBuffer[i]);

            for (int i = 0; i < drawList.CmdBuffer.Size; i++)
            {
                ImDrawCmdPtr command = drawList.CmdBuffer[i];
                Vector4      clip    = command.ClipRect;
                _commands.Add(new OverlayDrawCommand(
                    checked((int)command.ElemCount),
                    checked(indexBase  + (int)command.IdxOffset),
                    checked(vertexBase + (int)command.VtxOffset),
                    command.TextureId == IntPtr.Zero
                        ? OverlayTextureHandle.FontAtlas
                        : new OverlayTextureHandle(checked((ulong)command.TextureId.ToInt64())),
                    new OverlayClipRect(clip.X, clip.Y, clip.Z, clip.W)));
            }
        }

        if (_fontAtlasRgba is null)
        {
            (_fontAtlasRgba, _fontAtlasWidth, _fontAtlasHeight) = _context!.CopyFontAtlasRgba();
            _fontAtlasGeneration++;
        }

        return new OverlayFrameSnapshot(
            width,
            height,
            _vertices.ToArray(),
            _indices.ToArray(),
            _commands.ToArray(),
            _fontAtlasRgba,
            _fontAtlasWidth,
            _fontAtlasHeight,
            _fontAtlasGeneration);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // DISPOSAL
    // ════════════════════════════════════════════════════════════════════════════════
    public void Dispose()
    {
        if (_disposed)
            return;
        _context?.Dispose();
        _context  = null;
        _disposed = true;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPERS
    // ════════════════════════════════════════════════════════════════════════════════
    private void UpdateImGuiConfig(UIConfig config)
    {
        _imguiConfig.Enabled                 = config.Enabled;
        _imguiConfig.ShowLeftWing            = config.ShowLeftWing;
        _imguiConfig.ShowRightWing           = config.ShowRightWing;
        _imguiConfig.ShowPerformance         = true;
        _imguiConfig.ShowRenderDiagnostics   = true;
        _imguiConfig.ShowGameDiagnostics     = true;
        _imguiConfig.ShowPlatformDiagnostics = false;
        _imguiConfig.ShowVulkanDiagnostics   = true;
        _imguiConfig.UiScale                 = config.Scale;
    }
}
