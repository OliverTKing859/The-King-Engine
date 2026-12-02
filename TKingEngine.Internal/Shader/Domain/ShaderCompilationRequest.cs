using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Internal.Shader.Domain;

/// <summary>
///     Compiler-neutral description of a requested shader compilation.
/// </summary>
public readonly record struct ShaderCompilationTarget
{
    public ShaderCompilationTarget(string api, string format, string? profile = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(api);
        ArgumentException.ThrowIfNullOrWhiteSpace(format);

        Api = api;
        Format = format;
        Profile = string.IsNullOrWhiteSpace(profile) ? null : profile;
    }

    public string Api { get; }

    public string Format { get; }

    public string? Profile { get; }

    public bool IsValid
        => !string.IsNullOrWhiteSpace(Api) && !string.IsNullOrWhiteSpace(Format);
}

public interface IShaderCompilationRequest
{
    ShaderCompilationRequestId Id { get; }

    ShaderSourceUnitId Source { get; }

    ShaderStage Stage { get; }

    string EntryPoint { get; }

    ShaderCompilationTarget Target { get; }

    ShaderVariantId? Variant { get; }
}

public sealed class ShaderCompilationRequest : IShaderCompilationRequest
{
    public ShaderCompilationRequest(
        ShaderCompilationRequestId id,
        ShaderSourceUnitId source,
        ShaderStage stage,
        string entryPoint,
        ShaderCompilationTarget target,
        ShaderVariantId? variant = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entryPoint);
        if (!id.IsValid)
            throw new ArgumentException("The compilation-request identity is invalid.", nameof(id));
        if (!source.IsValid)
            throw new ArgumentException("The source-unit identity is invalid.", nameof(source));
        if (!target.IsValid)
            throw new ArgumentException("The compilation target is invalid.", nameof(target));

        Id = id;
        Source = source;
        Stage = stage;
        EntryPoint = entryPoint;
        Target = target;
        Variant = variant;
    }

    public ShaderCompilationRequestId Id { get; }

    public ShaderSourceUnitId Source { get; }

    public ShaderStage Stage { get; }

    public string EntryPoint { get; }

    public ShaderCompilationTarget Target { get; }

    public ShaderVariantId? Variant { get; }
}
