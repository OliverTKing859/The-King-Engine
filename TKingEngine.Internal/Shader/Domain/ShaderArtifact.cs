using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Internal.Shader.Domain;

/// <summary>
///     Immutable, compiler-produced shader output in a neutral domain representation.
/// </summary>
public interface IShaderArtifact
{
    ShaderArtifactId Id { get; }

    ShaderCompilationRequestId? Request { get; }

    ShaderStage Stage { get; }

    string EntryPoint { get; }

    ShaderArtifactFormat Format { get; }

    ReadOnlyMemory<byte> Data { get; }
}

public readonly record struct ShaderArtifactFormat
{
    public ShaderArtifactFormat(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value;
    }

    public string Value { get; }

    public bool IsValid => !string.IsNullOrWhiteSpace(Value);

    public override string ToString() => Value ?? string.Empty;
}

public class ShaderArtifact : IShaderArtifact
{
    public ShaderArtifact(
        ShaderArtifactId id,
        ShaderCompilationRequestId? request,
        ShaderStage stage,
        string entryPoint,
        ShaderArtifactFormat format,
        ReadOnlyMemory<byte> data)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entryPoint);
        if (!id.IsValid)
            throw new ArgumentException("The artifact identity is invalid.", nameof(id));
        if (!format.IsValid)
            throw new ArgumentException("The artifact format is invalid.", nameof(format));

        Id = id;
        Request = request;
        Stage = stage;
        EntryPoint = entryPoint;
        Format = format;
        Data = data.ToArray();
    }

    public ShaderArtifactId Id { get; }

    public ShaderCompilationRequestId? Request { get; }

    public ShaderStage Stage { get; }

    public string EntryPoint { get; }

    public ShaderArtifactFormat Format { get; }

    public ReadOnlyMemory<byte> Data { get; }
}
