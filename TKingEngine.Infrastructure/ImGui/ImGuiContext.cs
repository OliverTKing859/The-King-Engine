using ImGuiNET;

using DearImGui = ImGuiNET.ImGui;

namespace TKingEngine.Infrastructure.ImGui;

/// <summary>Owns the Dear ImGui context and confines UI calls to its owner thread.</summary>
internal sealed class ImGuiContext : IDisposable
{
    private readonly int    _ownerThreadId = Environment.CurrentManagedThreadId;
    private readonly IntPtr _contextHandle;
    private          bool   _disposed;

    public ImGuiContext()
    {
        _contextHandle = DearImGui.CreateContext();
        DearImGui.SetCurrentContext(_contextHandle);
        DearImGui.StyleColorsDark();
        BuildFontAtlas();
    }

    public void BeginFrame(
        float width,
        float height,
        float deltaSeconds
        )
    {
        RequireOwnerThread();
        ObjectDisposedException.ThrowIf(_disposed, this);
        DearImGui.SetCurrentContext(_contextHandle);
        ImGuiIOPtr io = DearImGui.GetIO();
        io.DisplaySize = new System.Numerics.Vector2(
            float.IsFinite(width) && width > 0 ? width : 1,
            float.IsFinite(height) && height > 0 ? height : 1
            );
        io.DeltaTime = float.IsFinite(deltaSeconds) && deltaSeconds > 0
            ? deltaSeconds
            : 1f / 60f;
        DearImGui.NewFrame();
    }

    public void EndFrame()
    {
        RequireOwnerThread();
        ObjectDisposedException.ThrowIf(_disposed, this);
        DearImGui.SetCurrentContext(_contextHandle);
        DearImGui.Render();
    }

    /// <summary>Copies the built RGBA font atlas for the API-neutral graphics upload path.</summary>
    public (byte[] Pixels, uint Width, uint Height) CopyFontAtlasRgba()
    {
        RequireOwnerThread();
        ObjectDisposedException.ThrowIf(_disposed, this);
        DearImGui.SetCurrentContext(_contextHandle);

        ImGuiIOPtr io = DearImGui.GetIO();
        io.Fonts.GetTexDataAsRGBA32(
            out IntPtr pixels,
            out int width,
            out int height,
            out int bytesPerPixel
            );

        if (pixels == IntPtr.Zero || width <= 0 || height <= 0 || bytesPerPixel != 4)
            throw new InvalidOperationException(
                "Dear ImGui returned an invalid RGBA font atlas."
                );

        byte[] data = new byte[checked(width * height * bytesPerPixel)];
        System.Runtime.InteropServices.Marshal.Copy(
            pixels,
            data,
            0,
            data.Length
            );

        return (data, checked((uint)width), checked((uint)height));
    }

    /// <summary>Rebuilds the CPU font atlas on the owning render thread.</summary>
    public void RebuildFontAtlas()
    {
        RequireOwnerThread();
        ObjectDisposedException.ThrowIf(_disposed, this);
        DearImGui.SetCurrentContext(_contextHandle);
        BuildFontAtlas();
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        RequireOwnerThread();
        DearImGui.SetCurrentContext(_contextHandle);
        DearImGui.DestroyContext(_contextHandle);
        _disposed = true;
    }

    /// <summary>
    /// Builds the CPU-side atlas before the first NewFrame call.
    /// The native ImGui context owns the returned pixel memory until the atlas is rebuilt.
    /// </summary>
    private static void BuildFontAtlas()
    {
        ImGuiIOPtr io = DearImGui.GetIO();
        io.Fonts.TexID = (IntPtr)1;
        IntPtr pixels;
        io.Fonts.GetTexDataAsRGBA32(
            out pixels,
            out int width,
            out int height,
            out _
            );

        if (width <= 0 || height <= 0)
            throw new InvalidOperationException(
                "Dear ImGui built an empty font atlas."
                );
    }

    private void RequireOwnerThread()
    {
        if (Environment.CurrentManagedThreadId != _ownerThreadId)
            throw new InvalidOperationException(
                "ImGui must be used from its owning render thread."
                );
    }
}
