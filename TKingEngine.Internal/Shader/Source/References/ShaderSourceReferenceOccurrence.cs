namespace TKingEngine.Internal.Shader.Source.References;

/// <summary>Position of a single shader source reference occurrence.</summary>
public sealed record ShaderSourceReferenceOccurrence(
    ShaderSourceReference Reference,
    int?                  Line,
    int?                  Column
    );