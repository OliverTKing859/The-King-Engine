namespace TKingEngine.Neutral.Graphics.Shader.Pipeline.State;

/// <summary>Backend-neutral blend source/destination factor for color or alpha blending.</summary>
public enum GraphicsBlendFactor
{
    Zero,
    One,
    SourceColor,
    OneMinusSourceColor,
    DestinationColor,
    OneMinusDestinationColor,
    SourceAlpha,
    OneMinusSourceAlpha,
    DestinationAlpha,
    OneMinusDestinationAlpha
}
