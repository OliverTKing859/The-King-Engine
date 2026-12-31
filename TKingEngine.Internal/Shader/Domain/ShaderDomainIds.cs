namespace TKingEngine.Internal.Shader.Domain;

/// <summary>
///     Strongly typed identity values used by the shader domain.
/// </summary>
public readonly record struct ShaderSourceAssetId
{
    public ShaderSourceAssetId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException(
                "An asset identity must not be empty.",
                nameof(value)
                );

        Value = value;
    }

    public string Value { get; }
    public bool IsValid => !string.IsNullOrWhiteSpace(Value);
    public override string ToString() => Value ?? string.Empty;
}

public readonly record struct ShaderSourceUnitId
{
    public ShaderSourceUnitId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException(
                "A source-unit identity must not be empty.",
                nameof(value)
                );

        Value = value;
    }

    public string Value { get; }
    public bool IsValid => !string.IsNullOrWhiteSpace(Value);
    public override string ToString() => Value ?? string.Empty;
}

public readonly record struct ShaderCompilationRequestId
{
    public ShaderCompilationRequestId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException(
                "A compilation-request identity must not be empty.",
                nameof(value)
                );

        Value = value;
    }

    public string Value { get; }
    public bool IsValid => !string.IsNullOrWhiteSpace(Value);
    public override string ToString() => Value ?? string.Empty;
}

public readonly record struct ShaderArtifactId
{
    public ShaderArtifactId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException(
                "An artifact identity must not be empty.",
                nameof(value)
                );

        Value = value;
    }

    public string Value { get; }
    public bool IsValid => !string.IsNullOrWhiteSpace(Value);
    public override string ToString() => Value ?? string.Empty;
}

/// <summary>
///     Engine-internal domain identity of a composed shader program.
/// </summary>
/// <remarks>
///     Distinct from the public API program identifier: the engine converts public
///     identifiers into these domain identities at the module boundary.
/// </remarks>
public readonly record struct ShaderProgramDomainId
{
    public ShaderProgramDomainId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException(
                "A program identity must not be empty.",
                nameof(value)
                );

        Value = value;
    }

    public string Value { get; }
    public bool IsValid => !string.IsNullOrWhiteSpace(Value);
    public override string ToString() => Value ?? string.Empty;
}

public readonly record struct ShaderVariantId
{
    public ShaderVariantId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException(
                "A variant identity must not be empty.",
                nameof(value)
                );

        Value = value;
    }

    public string Value { get; }
    public bool IsValid => !string.IsNullOrWhiteSpace(Value);
    public override string ToString() => Value ?? string.Empty;
}

/// <summary>
///     Engine-internal domain identity of a composed shader program variant.
/// </summary>
/// <remarks>
///     Distinct from the public API variant identifier: the engine converts public
///     identifiers into these domain identities at the module boundary.
/// </remarks>
public readonly record struct ShaderProgramVariantDomainId
{
    public ShaderProgramVariantDomainId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException(
                "A program-variant identity must not be empty.",
                nameof(value)
                );

        Value = value;
    }

    public string Value { get; }
    public bool IsValid => !string.IsNullOrWhiteSpace(Value);
    public override string ToString() => Value ?? string.Empty;
}

public readonly record struct ShaderPipelineId
{
    public ShaderPipelineId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException(
                "A pipeline identity must not be empty.",
                nameof(value)
                );

        Value = value;
    }

    public string Value { get; }
    public bool IsValid => !string.IsNullOrWhiteSpace(Value);
    public override string ToString() => Value ?? string.Empty;
}
