using System.Numerics;

using ImGuiNET;

using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Overlay;

using TKingEngine.Infrastructure.ImGui.Panels.LeftWing;
using TKingEngine.Infrastructure.ImGui.Panels.RightWing;

using DearImGui = ImGuiNET.ImGui;

namespace TKingEngine.Infrastructure.ImGui;

/// <summary>Translates the neutral overlay contract into Dear ImGui draw data.</summary>
internal sealed class ImGuiOverlayBackend : IOverlayBackend
{
    private readonly ImGuiConfig              _config = new();
    private readonly List<OverlayVertex>      _vertices = [];
    private readonly List<ushort>             _indices = [];
    private readonly List<OverlayDrawCommand> _commands = [];
    private          ImGuiContext?            _context;
    private          byte[]?                  _fontAtlasRgba;
    private          uint                     _fontAtlasWidth;
    private          uint                     _fontAtlasHeight;
    private          ulong                    _fontAtlasGeneration;
    private          bool                     _frameOpen;
    private          bool                     _disposed;

    public OverlayFrameSnapshot Render(EngineDiagnosticsSnapshot snapshot, OverlayOptions options)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_frameOpen)
            throw new InvalidOperationException(
                "An overlay frame is already open."
                );

        _context ??= new ImGuiContext();
        _config.Enabled = options.Enabled;
        _config.ShowLeftWing = options.ShowLeftWing;
        _config.ShowRightWing = options.ShowRightWing;
        _config.ShowPerformance = true;
        _config.ShowRenderDiagnostics = true;
        _config.ShowGameDiagnostics = true;
        _config.ShowPlatformDiagnostics = false;
        _config.ShowVulkanDiagnostics = true;
        _config.UiScale = options.Scale;
        DearImGui.GetIO().FontGlobalScale = Math.Max(0.5f, options.Scale);

        _context.BeginFrame(
            snapshot.Render.Width,
            snapshot.Render.Height,
            (float)snapshot.Game.DeltaTime
            );
        _frameOpen = true;
        try
        {
            if (options.ShowLeftWing)
                LeftWing.Draw(options.GamePanelRows, _config);
            if (options.ShowRightWing)
                RightWing.Draw(
                    snapshot,
                    _config,
                    snapshot.Render.Width
                    );
        }

        finally
        {
            EndFrame();
        }

        return ExtractFrameSnapshot(snapshot.Render.Width, snapshot.Render.Height);
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _context?.Dispose();
        _context = null;
        _disposed = true;
    }

    private void EndFrame()
    {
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

    private unsafe OverlayFrameSnapshot ExtractFrameSnapshot(uint width, uint height)
    {
        ImDrawDataPtr drawData = DearImGui.GetDrawData();
        _vertices.Clear();
        _indices.Clear();
        _commands.Clear();

        for (int listIndex = 0; listIndex < drawData.CmdListsCount; listIndex++)
        {
            ImDrawListPtr drawList = drawData.CmdLists[listIndex];
            int vertexBase = _vertices.Count;
            int indexBase = _indices.Count;

            for (int index = 0; index < drawList.VtxBuffer.Size; index++)
            {
                ImDrawVertPtr vertex = drawList.VtxBuffer[index];
                _vertices.Add(new OverlayVertex(
                    width > 0 ? (vertex.NativePtr->pos.X / width * 2f) - 1f : -1f,
                    height > 0 ? 1f - (vertex.NativePtr->pos.Y / height * 2f) : 1f,
                    vertex.NativePtr->uv.X,
                    vertex.NativePtr->uv.Y,
                    vertex.NativePtr->col
                    )
                );
            }

            for (int index = 0; index < drawList.IdxBuffer.Size; index++)
                _indices.Add(drawList.IdxBuffer[index]);

            for (int index = 0; index < drawList.CmdBuffer.Size; index++)
            {
                ImDrawCmdPtr command = drawList.CmdBuffer[index];
                Vector4 clip = command.ClipRect;
                _commands.Add(new OverlayDrawCommand(
                    checked((int)command.ElemCount),
                    checked(indexBase + (int)command.IdxOffset),
                    checked(vertexBase + (int)command.VtxOffset),
                    command.TextureId == IntPtr.Zero
                        ? OverlayTextureHandle.FontAtlas
                        : new OverlayTextureHandle(checked((ulong)command.TextureId.ToInt64())),
                    new OverlayClipRect(
                        clip.X,
                        clip.Y,
                        clip.Z,
                        clip.W
                        )
                    )
                );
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
            _fontAtlasGeneration
            );
    }
}
