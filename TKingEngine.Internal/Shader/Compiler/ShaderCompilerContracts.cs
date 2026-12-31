using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Internal.Shader.Compiler;

public readonly record struct ShaderCompilerId
{
    public ShaderCompilerId(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value;
    }

    public string Value { get; }

    public bool IsValid => !string.IsNullOrWhiteSpace(Value);

    public override string ToString() => Value ?? string.Empty;
}

public sealed record ShaderCompilerIdentity(
    ShaderCompilerId Id,
    string           DisplayName,
    string           Technology,
    string           WrapperVersion,
    string?          NativeVersion = null,
    string?          BuildInformation = null
    )
{
    public bool IsValid
        => Id.IsValid
           && !string.IsNullOrWhiteSpace(DisplayName)
           && !string.IsNullOrWhiteSpace(Technology)
           && !string.IsNullOrWhiteSpace(WrapperVersion);
}

public sealed record ShaderCompilerDescriptor(
    ShaderCompilerIdentity Identity,
    bool                   IsAvailable,
    string?                AvailabilityMessage = null
    );

public sealed record ShaderLanguageCapability(
    string                Language,
    string?               Version = null,
    IReadOnlySet<string>? Profiles = null
    )
{
    public bool Matches(string language, string? version)
        => string.Equals(
            Language,
            language,
            StringComparison.OrdinalIgnoreCase
            )
           && (Version is null || string.Equals(
               Version,
               version,
               StringComparison.OrdinalIgnoreCase
               ));
}

public sealed record ShaderEntryPointCapability(
    bool SupportsExplicitEntryPoint,
    bool SupportsArbitraryNames,
    bool RequiresExplicitEntryPoint
    );

public enum ShaderCompilerOptionKind
{
    Optimization,
    DebugInformation,
    WarningsAsErrors,
    Defines
}

public sealed record ShaderCompilerTargetCapability(
    string                                 Language,
    string?                                LanguageVersion,
    ShaderCompilationTarget                Target,
    IReadOnlySet<ShaderStage>              Stages,
    ShaderEntryPointCapability             EntryPoints,
    IReadOnlySet<ShaderCompilerOptionKind> Options
    )
{
    public bool Matches(IShaderCompilationRequest request)
    {
        IShaderSourceUnit? sourceUnit = request.SourceUnit;
        if (!string.Equals(
            Language,
            sourceUnit?.Language,
            StringComparison.OrdinalIgnoreCase
            ))
            return false;

        if (LanguageVersion is not null
            && !string.Equals(
                LanguageVersion,
                sourceUnit!.LanguageVersion,
                StringComparison.OrdinalIgnoreCase
                ))
            return false;

        if (!string.Equals(
            Target.Api,
            request.Target.Api,
            StringComparison.OrdinalIgnoreCase
            )
            || !string.Equals(
                Target.Format,
                request.Target.Format,
                StringComparison.OrdinalIgnoreCase
                )
            || !string.Equals(
                Target.Profile,
                request.Target.Profile,
                StringComparison.OrdinalIgnoreCase
                ))
            return false;

        return Stages.Contains(request.Stage);
    }
}

public sealed class ShaderCompilerCapabilities
{
    private readonly IReadOnlyList<ShaderLanguageCapability>       _languages;
    private readonly IReadOnlyList<ShaderCompilerTargetCapability> _targets;

    public IReadOnlyList<ShaderLanguageCapability> Languages => _languages;

    public IReadOnlyList<ShaderCompilerTargetCapability> Targets => _targets;

    public IReadOnlySet<ShaderStage> Stages
        => _targets
            .SelectMany(static target => target.Stages)
            .ToHashSet();

    public IReadOnlySet<ShaderArtifactFormat> OutputFormats
        => _targets
            .Select(static target => new ShaderArtifactFormat(target.Target.Format))
            .ToHashSet();

    public ShaderCompilerCapabilities(
        IEnumerable<ShaderLanguageCapability>       languages,
        IEnumerable<ShaderCompilerTargetCapability> targets
        )
    {
        ArgumentNullException.ThrowIfNull(languages);
        ArgumentNullException.ThrowIfNull(targets);

        _languages = languages.ToArray();
        _targets   = targets.ToArray();
    }

    public ShaderCapabilityAssessment Assess(IShaderCompilationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var issues = new List<ShaderCapabilityIssue>();

        if (request.SourceUnit is null)
        {
            issues.Add(new ShaderCapabilityIssue(
                ShaderCapabilityIssueKind.MissingSourceUnit,
                "SourceUnit",
                "The compilation request does not provide a source unit."
                )
            );

            return new ShaderCapabilityAssessment(issues);
        }

        if (!_languages.Any(language => language.Matches(
                request.SourceUnit.Language,
                request.SourceUnit.Format
                )
        ))
        {
            issues.Add(new ShaderCapabilityIssue(
                ShaderCapabilityIssueKind.UnsupportedLanguage,
                request.SourceUnit.Language,
                "The compiler does not support the requested source language or version."
                )
            );
        }

        ShaderCompilerTargetCapability[] matchingTargets = _targets
            .Where(target => string.Equals(
                target.Language,
                request.SourceUnit.Language,
                StringComparison.OrdinalIgnoreCase
                )
                && (target.LanguageVersion is null
                    || string.Equals(
                        target.LanguageVersion,
                        request.SourceUnit.LanguageVersion,
                        StringComparison.OrdinalIgnoreCase
                        )
                )
            )
            .ToArray();

        if (matchingTargets.Length == 0)
        {
            issues.Add(new ShaderCapabilityIssue(
                ShaderCapabilityIssueKind.UnsupportedLanguage,
                request.SourceUnit.Language,
                "The compiler has no target capability for the requested source language."
                )
            );

            return new ShaderCapabilityAssessment(issues);
        }

        ShaderCompilerTargetCapability[] targetMatches = matchingTargets
            .Where(target => string.Equals(
                target.Target.Api,
                request.Target.Api,
                StringComparison.OrdinalIgnoreCase
                )
                && string.Equals(
                    target.Target.Format,
                    request.Target.Format,
                    StringComparison.OrdinalIgnoreCase
                    )
                && string.Equals(
                    target.Target.Profile,
                    request.Target.Profile,
                    StringComparison.OrdinalIgnoreCase
                    )
            )
            .ToArray();

        if (targetMatches.Length == 0)
        {
            issues.Add(new ShaderCapabilityIssue(
                ShaderCapabilityIssueKind.UnsupportedTarget,
                $"{request.Target.Api}/{request.Target.Format}/{request.Target.Profile}",
                "The compiler does not support the requested compilation target."
                )
            );

            return new ShaderCapabilityAssessment(issues);
        }

        ShaderCompilerTargetCapability[] stageMatches = targetMatches
            .Where(target => target.Stages.Contains(request.Stage))
            .ToArray();

        if (stageMatches.Length == 0)
        {
            issues.Add(new ShaderCapabilityIssue(
                ShaderCapabilityIssueKind.UnsupportedStage,
                request.Stage.ToString(),
                "The compiler does not support the requested shader stage for this target."
                )
            );

            return new ShaderCapabilityAssessment(issues);
        }

        ShaderCompilerTargetCapability capability = stageMatches[0];
        if (capability.EntryPoints.RequiresExplicitEntryPoint && string.IsNullOrWhiteSpace(request.EntryPoint))
        {
            issues.Add(new ShaderCapabilityIssue(
                ShaderCapabilityIssueKind.EntryPointRequired,
                "EntryPoint",
                "The compiler requires an explicit entry point."
                )
            );
        }

        if (!capability.EntryPoints.SupportsArbitraryNames
            && !string.Equals(
                request.EntryPoint,
                "main",
                StringComparison.Ordinal
                )
            )
        {
            issues.Add(new ShaderCapabilityIssue(
                ShaderCapabilityIssueKind.UnsupportedEntryPoint,
                request.EntryPoint,
                "The compiler integration does not support this entry-point name."
                )
            );
        }

        if (request.Options.GenerateDebugInfo
            && !capability.Options.Contains(ShaderCompilerOptionKind.DebugInformation))
            AddUnsupportedOption(ShaderCompilerOptionKind.DebugInformation, issues);

        if (request.Options.WarningsAsErrors
            && !capability.Options.Contains(ShaderCompilerOptionKind.WarningsAsErrors))
            AddUnsupportedOption(ShaderCompilerOptionKind.WarningsAsErrors, issues);

        if (request.Options.Defines.Count > 0
            && !capability.Options.Contains(ShaderCompilerOptionKind.Defines))
            AddUnsupportedOption(ShaderCompilerOptionKind.Defines, issues);

        if (request.Options.Optimization != ShaderCompilationOptimizationLevel.None
            && !capability.Options.Contains(ShaderCompilerOptionKind.Optimization))
            AddUnsupportedOption(ShaderCompilerOptionKind.Optimization, issues);

        return new ShaderCapabilityAssessment(issues);
    }

    private static void AddUnsupportedOption(
        ShaderCompilerOptionKind           option,
        ICollection<ShaderCapabilityIssue> issues
        )
        => issues.Add(new ShaderCapabilityIssue(
            ShaderCapabilityIssueKind.UnsupportedOption,
            option.ToString(),
            "The compiler does not support the requested compilation option."
            )
        );
}

public enum ShaderCapabilityIssueKind
{
    MissingSourceUnit,
    UnsupportedLanguage,
    UnsupportedStage,
    UnsupportedTarget,
    UnsupportedEntryPoint,
    EntryPointRequired,
    UnsupportedOption
}

public sealed record ShaderCapabilityIssue(
    ShaderCapabilityIssueKind Kind,
    string                    Capability,
    string                    Message
    );

public sealed class ShaderCapabilityAssessment
{

    public IReadOnlyList<ShaderCapabilityIssue> Issues { get; }

    public bool IsSupported => Issues.Count == 0;
    public ShaderCapabilityAssessment(IEnumerable<ShaderCapabilityIssue> issues)
    {
        ArgumentNullException.ThrowIfNull(issues);
        Issues = issues.ToArray();
    }
}

/// <summary>
///     Severity of a shader compilation diagnostic.
/// </summary>
public enum ShaderCompilationDiagnosticSeverity
{
    Info,
    Warning,
    Error
}

public sealed record ShaderSourcePosition(int? Line, int? Column);

/// <summary>
///     Diagnostic produced by the shader compilation workflow.
/// </summary>
/// <remarks>
///     Engine-internal compilation diagnostics carry source position and origin
///     information; the public API exposes its own diagnostic contract separately.
/// </remarks>
public sealed record ShaderCompilationDiagnostic(
    ShaderCompilationDiagnosticSeverity Severity,
    string                              Message,
    string?                             SourceName = null,
    ShaderSourcePosition?               Position = null,
    string?                             Code = null,
    string?                             Context = null,
    ShaderDiagnosticOrigin              Origin = ShaderDiagnosticOrigin.Compiler
    );

public enum ShaderDiagnosticOrigin
{
    Validation,
    Capability,
    Compiler,
    Workflow,
    Cancellation
}

public enum ShaderCompilationStatus
{
    Succeeded,
    Failed,
    Invalid,
    Unsupported,
    Cancelled
}

public sealed class ShaderCompilationResult
{

    public ShaderCompilationStatus Status { get; }

    public bool Succeeded => Status == ShaderCompilationStatus.Succeeded;

    public ShaderCompilationRequestId? Request { get; }

    public ShaderCompilerIdentity? Compiler { get; }

    public IShaderArtifact? Artifact { get; }

    public IReadOnlyList<ShaderCompilationDiagnostic> Diagnostics { get; }
    private ShaderCompilationResult(
        ShaderCompilationStatus                    status,
        ShaderCompilationRequestId?                request,
        ShaderCompilerIdentity?                    compiler,
        IShaderArtifact?                           artifact,
        IReadOnlyList<ShaderCompilationDiagnostic> diagnostics
        )
    {
        if (status == ShaderCompilationStatus.Succeeded && artifact is null)
            throw new ArgumentException(
                "A successful compilation requires an artifact.",
                nameof(artifact)
                );

        if (status != ShaderCompilationStatus.Succeeded && artifact is not null)
            throw new ArgumentException(
                "A failed compilation cannot contain an artifact.",
                nameof(artifact)
                );

        if (status is ShaderCompilationStatus.Failed
            or ShaderCompilationStatus.Invalid
            or ShaderCompilationStatus.Unsupported)
        {
            if (!diagnostics.Any(static diagnostic => diagnostic.Severity == ShaderCompilationDiagnosticSeverity.Error))
                throw new ArgumentException(
                    "A failed compilation requires an error diagnostic.",
                    nameof(diagnostics)
                    );
        }

        Status      = status;
        Request     = request;
        Compiler    = compiler;
        Artifact    = artifact;
        Diagnostics = diagnostics;
    }

    public static ShaderCompilationResult Success(
        IShaderArtifact                           artifact,
        IEnumerable<ShaderCompilationDiagnostic>? diagnostics = null,
        ShaderCompilationRequestId?               request = null,
        ShaderCompilerIdentity?                   compiler = null
        )
    {
        ArgumentNullException.ThrowIfNull(artifact);

        return new ShaderCompilationResult(
            ShaderCompilationStatus.Succeeded,
            request,
            compiler,
            artifact,
            (diagnostics ?? Enumerable.Empty<ShaderCompilationDiagnostic>()).ToArray()
            );
    }

    public static ShaderCompilationResult Failure(
        IEnumerable<ShaderCompilationDiagnostic> diagnostics,
        ShaderCompilationRequestId?              request = null,
        ShaderCompilerIdentity?                  compiler = null
        )
    {
        ArgumentNullException.ThrowIfNull(diagnostics);

        return new ShaderCompilationResult(
            ShaderCompilationStatus.Failed,
            request,
            compiler,
            null,
            diagnostics.ToArray()
            );
    }

    public static ShaderCompilationResult Invalid(
        IEnumerable<ShaderCompilationDiagnostic> diagnostics,
        ShaderCompilationRequestId?              request = null
        )
        => CreateWithoutArtifact(
            ShaderCompilationStatus.Invalid,
            diagnostics,
            request,
            null
            );

    public static ShaderCompilationResult Unsupported(
        IEnumerable<ShaderCompilationDiagnostic> diagnostics,
        ShaderCompilationRequestId?              request = null
        )
        => CreateWithoutArtifact(
            ShaderCompilationStatus.Unsupported,
            diagnostics,
            request,
            null
            );

    public static ShaderCompilationResult Cancelled(
        IEnumerable<ShaderCompilationDiagnostic>? diagnostics = null,
        ShaderCompilationRequestId?               request = null,
        ShaderCompilerIdentity?                   compiler = null
        )
        => CreateWithoutArtifact(
            ShaderCompilationStatus.Cancelled,
            diagnostics ?? Enumerable.Empty<ShaderCompilationDiagnostic>(),
            request,
            compiler
            );

    public ShaderCompilationResult WithContext(
        ShaderCompilationRequestId request,
        ShaderCompilerIdentity?    compiler
        )
        => new(Status, request, compiler, Artifact, Diagnostics);

    private static ShaderCompilationResult CreateWithoutArtifact(
        ShaderCompilationStatus                  status,
        IEnumerable<ShaderCompilationDiagnostic> diagnostics,
        ShaderCompilationRequestId?              request,
        ShaderCompilerIdentity?                  compiler
        )
        => new(status, request, compiler, null, diagnostics.ToArray());
}

public interface IShaderCompiler
{
    ShaderCompilerDescriptor Descriptor { get; }

    ShaderCompilerCapabilities Capabilities { get; }

    ShaderCompilationResult Compile(
        IShaderCompilationRequest request,
        CancellationToken         cancellationToken = default
        );
}
