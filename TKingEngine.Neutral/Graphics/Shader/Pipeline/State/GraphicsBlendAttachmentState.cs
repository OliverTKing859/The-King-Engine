namespace TKingEngine.Neutral.Graphics.Shader.Pipeline.State;

/// <summary>Backend-neutral blend configuration of a single color attachment.</summary>
public sealed record GraphicsBlendAttachmentState(
    bool                   Enabled          = false,
    GraphicsBlendFactor    SourceColor      = GraphicsBlendFactor.One,
    GraphicsBlendFactor    DestinationColor = GraphicsBlendFactor.Zero,
    GraphicsBlendOperation ColorOperation   = GraphicsBlendOperation.Add,
    GraphicsBlendFactor    SourceAlpha      = GraphicsBlendFactor.One,
    GraphicsBlendFactor    DestinationAlpha = GraphicsBlendFactor.Zero,
    GraphicsBlendOperation AlphaOperation   = GraphicsBlendOperation.Add,
    GraphicsColorWriteMask WriteMask        = GraphicsColorWriteMask.All
    );
