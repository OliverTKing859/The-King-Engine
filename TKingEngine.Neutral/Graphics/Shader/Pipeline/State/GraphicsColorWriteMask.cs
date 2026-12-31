namespace TKingEngine.Neutral.Graphics.Shader.Pipeline.State;

/// <summary>Backend-neutral per-channel color write mask of a render attachment.</summary>
[Flags]
public enum GraphicsColorWriteMask
{
    None  = 0,
    Red   = 1,
    Green = 2,
    Blue  = 4,
    Alpha = 8,
    All   = Red | Green | Blue | Alpha
}
