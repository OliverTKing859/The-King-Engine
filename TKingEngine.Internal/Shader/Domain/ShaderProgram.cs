namespace TKingEngine.Internal.Shader.Domain;

public enum ShaderProgramKind
{
    Graphics,
    Compute
}

/// <summary>
///     Logical shader program identity and execution kind.
/// </summary>
/// <remarks>
///     Stage composition and validation are intentionally deferred to the program phase.
/// </remarks>
public interface IShaderProgram
{
    ShaderProgramId Id { get; }

    ShaderProgramKind Kind { get; }

    string? Label { get; }
}

public sealed class ShaderProgram : IShaderProgram
{
    public ShaderProgram(ShaderProgramId id, ShaderProgramKind kind, string? label = null)
    {
        if (!id.IsValid)
            throw new ArgumentException("The program identity is invalid.", nameof(id));

        Id = id;
        Kind = kind;
        Label = string.IsNullOrWhiteSpace(label) ? null : label;
    }

    public ShaderProgramId Id { get; }

    public ShaderProgramKind Kind { get; }

    public string? Label { get; }
}
