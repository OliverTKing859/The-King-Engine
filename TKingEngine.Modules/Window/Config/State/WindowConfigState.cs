using TKingEngine.API.Module.Window;

namespace TKingEngine.Modules.Window.Config.State;

/// <summary>Window-owned desired configuration used before and between runtime applies.</summary>
internal sealed class WindowConfigState
{
    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public string Title { get; private set; } = "Game";
    public int Width { get; private set; } = 1280;
    public int Height { get; private set; } = 720;
    public bool Resizable { get; private set; } = true;
    public WindowMode Mode { get; private set; } = WindowMode.Windowed;

    // ════════════════════════════════════════════════════════════════════════════════
    // CONFIGURATION UPDATE
    // ════════════════════════════════════════════════════════════════════════════════
    public void Set(
        string     title,
        int        width,
        int        height,
        bool       resizable,
        WindowMode mode
        )
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException(
                "Window title cannot be empty.",
                nameof(title)
                );

        if (width <= 0)
            throw new ArgumentOutOfRangeException(nameof(width));

        if (height <= 0)
            throw new ArgumentOutOfRangeException(nameof(height));

        Title = title;
        Width = width;
        Height = height;
        Resizable = resizable;
        Mode = mode;
    }
}
