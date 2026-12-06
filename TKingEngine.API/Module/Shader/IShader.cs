namespace TKingEngine.API.Module.Shader
{
    /// <summary>
    ///     Public shader abstraction for the game.
    /// </summary>
    public interface IShader
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // SHADER IDENTIFICATION
        // ════════════════════════════════════════════════════════════════════════════════
        string Path       { get; }

        string EntryPoint { get; }

        ShaderRegistrationResult<ShaderProgram> RegisterGraphicsProgram(
            GraphicsShaderProgramDefinition definition)
            => throw new NotSupportedException("This shader handle does not expose a shader registry.");

        ShaderRegistrationResult<ShaderProgram> RegisterComputeProgram(
            ComputeShaderProgramDefinition definition)
            => throw new NotSupportedException("This shader handle does not expose a shader registry.");

        bool TryGetProgram(ShaderProgramId id, out ShaderProgram program)
        {
            program = null!;
            return false;
        }

        ShaderRegistrationResult<ShaderProgramVariant> RegisterVariant(
            ShaderProgramVariantDefinition definition)
            => throw new NotSupportedException("This shader handle does not expose a shader registry.");

        bool TryGetVariant(ShaderProgramVariantId id, out ShaderProgramVariant variant)
        {
            variant = null!;
            return false;
        }

        ShaderDiagnostics GetDiagnostics(ShaderResourceId resource)
            => ShaderDiagnostics.Empty;
    }

    public readonly record struct ShaderProgramId
    {
        public ShaderProgramId(string value)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value);
            Value = value;
        }
        public string Value { get; }
        public bool IsValid => !string.IsNullOrWhiteSpace(Value);
        public static implicit operator ShaderProgramId(string value) => new(value);
        public override string ToString() => Value ?? string.Empty;
    }

    public readonly record struct ShaderProgramVariantId
    {
        public ShaderProgramVariantId(string value)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value);
            Value = value;
        }
        public string Value { get; }
        public bool IsValid => !string.IsNullOrWhiteSpace(Value);
        public static implicit operator ShaderProgramVariantId(string value) => new(value);
        public override string ToString() => Value ?? string.Empty;
    }

    public readonly record struct ShaderResourceId(string Value)
    {
        public bool IsValid => !string.IsNullOrWhiteSpace(Value);
        public static implicit operator ShaderResourceId(string value) => new(value);
        public override string ToString() => Value ?? string.Empty;
    }

    public enum ShaderStageKind
    {
        Vertex,
        Fragment,
        Geometry,
        TessellationControl,
        TessellationEvaluation,
        Compute
    }

    public enum ShaderProgramKind { Graphics, Compute }
    public enum ShaderResourceStatus { Registered, Active, Candidate, Failed, Unsupported }

    public sealed record ShaderStageSource
    {
        public ShaderStageSource(string path, string entryPoint = "main")
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(path);
            ArgumentException.ThrowIfNullOrWhiteSpace(entryPoint);
            Path = path;
            EntryPoint = entryPoint;
        }
        public string Path { get; }
        public string EntryPoint { get; }
    }

    public sealed record GraphicsShaderProgramDefinition(
        ShaderProgramId Id,
        ShaderStageSource Vertex,
        ShaderStageSource Fragment,
        IReadOnlyList<ShaderStageSource>? OptionalStages = null,
        string? Label = null,
        ShaderCompilationConfiguration? Configuration = null);

    public sealed record ComputeShaderProgramDefinition(
        ShaderProgramId Id,
        ShaderStageSource Compute,
        string? Label = null,
        ShaderCompilationConfiguration? Configuration = null);

    public sealed record ShaderCompilationConfiguration(
        ShaderOptimizationLevel Optimization = ShaderOptimizationLevel.None,
        bool GenerateDebugInfo = false,
        bool WarningsAsErrors = false,
        IReadOnlyDictionary<string, string>? Defines = null);

    public enum ShaderOptimizationLevel { None, Size, Performance }

    public sealed record ShaderVariantConfiguration(
        IReadOnlyDictionary<string, string>? Defines = null)
    {
        public IReadOnlyDictionary<string, string> Values { get; } =
            new System.Collections.ObjectModel.ReadOnlyDictionary<string, string>(
                new Dictionary<string, string>(Defines ?? new Dictionary<string, string>(), StringComparer.Ordinal));
    }

    public sealed record ShaderProgramVariantDefinition(
        ShaderProgramId ProgramId,
        ShaderProgramVariantId VariantId,
        ShaderVariantConfiguration Configuration,
        string? Label = null);

    public sealed record ShaderDiagnostic(
        ShaderDiagnosticSeverity Severity,
        string Code,
        string Message,
        ShaderStageKind? Stage = null,
        int? Line = null,
        int? Column = null);

    public enum ShaderDiagnosticSeverity { Info, Warning, Error }

    public sealed class ShaderDiagnostics
    {
        public static ShaderDiagnostics Empty { get; } = new(Array.Empty<ShaderDiagnostic>());
        public ShaderDiagnostics(IEnumerable<ShaderDiagnostic> values) => Values = values.ToArray();
        public IReadOnlyList<ShaderDiagnostic> Values { get; }
        public bool HasErrors => Values.Any(static value => value.Severity == ShaderDiagnosticSeverity.Error);
    }

    public sealed class ShaderRegistrationResult<T> where T : class
    {
        private ShaderRegistrationResult(bool succeeded, T? resource, IEnumerable<ShaderDiagnostic> diagnostics)
        {
            Succeeded = succeeded;
            Resource = resource;
            Diagnostics = new ShaderDiagnostics(diagnostics);
        }
        public bool Succeeded { get; }
        public T? Resource { get; }
        public ShaderDiagnostics Diagnostics { get; }
        public static ShaderRegistrationResult<T> Success(T resource) => new(true, resource, Array.Empty<ShaderDiagnostic>());
        public static ShaderRegistrationResult<T> Failure(IEnumerable<ShaderDiagnostic> diagnostics) => new(false, null, diagnostics);
    }

    public interface IShaderProgram
    {
        ShaderProgramId Id { get; }
        ShaderProgramKind Kind { get; }
        string? Label { get; }
        IReadOnlyDictionary<ShaderStageKind, ShaderStageSource> Stages { get; }
        ShaderResourceStatus Status { get; }
        ShaderDiagnostics Diagnostics { get; }
    }

    public interface IShaderProgramVariant
    {
        ShaderProgram Program { get; }
        ShaderProgramVariantId Id { get; }
        ShaderVariantConfiguration Configuration { get; }
        string? Label { get; }
        ShaderResourceStatus Status { get; }
        ShaderDiagnostics Diagnostics { get; }
        IReadOnlyDictionary<ShaderStageKind, string> ArtifactIds { get; }
    }

    public sealed class ShaderProgram : IShaderProgram
    {
        public ShaderProgram(ShaderProgramId id, ShaderProgramKind kind, string? label, IReadOnlyDictionary<ShaderStageKind, ShaderStageSource> stages)
        {
            Id = id; Kind = kind; Label = label; Stages = new System.Collections.ObjectModel.ReadOnlyDictionary<ShaderStageKind, ShaderStageSource>(new Dictionary<ShaderStageKind, ShaderStageSource>(stages));
        }
        public ShaderProgramId Id { get; }
        public ShaderProgramKind Kind { get; }
        public string? Label { get; }
        public IReadOnlyDictionary<ShaderStageKind, ShaderStageSource> Stages { get; }
        public ShaderResourceStatus Status { get; internal set; } = ShaderResourceStatus.Active;
        public ShaderDiagnostics Diagnostics { get; internal set; } = ShaderDiagnostics.Empty;
    }

    public sealed class ShaderProgramVariant : IShaderProgramVariant
    {
        public ShaderProgramVariant(ShaderProgram program, ShaderProgramVariantId id, ShaderVariantConfiguration configuration, string? label,
            IReadOnlyDictionary<ShaderStageKind, string>? artifactIds = null)
        { Program = program; Id = id; Configuration = configuration; Label = label; ArtifactIds = new System.Collections.ObjectModel.ReadOnlyDictionary<ShaderStageKind, string>(new Dictionary<ShaderStageKind, string>(artifactIds ?? new Dictionary<ShaderStageKind, string>())); }
        public ShaderProgram Program { get; }
        public ShaderProgramVariantId Id { get; }
        public ShaderVariantConfiguration Configuration { get; }
        public string? Label { get; }
        public ShaderResourceStatus Status { get; internal set; } = ShaderResourceStatus.Active;
        public ShaderDiagnostics Diagnostics { get; internal set; } = ShaderDiagnostics.Empty;
        public IReadOnlyDictionary<ShaderStageKind, string> ArtifactIds { get; }
    }
}
