using System.Collections.ObjectModel;

using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Internal.Shader.Reflection;

public readonly record struct ShaderReflectionResultId
{
    public ShaderReflectionResultId(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value;
    }

    public string Value { get; }
    public bool IsValid => !string.IsNullOrWhiteSpace(Value);
    public override string ToString() => Value ?? string.Empty;
}

public readonly record struct ShaderReflectionSchemaVersion(int Major, int Minor)
{
    public bool IsValid => Major >= 0 && Minor >= 0;
    public override string ToString() => $"{Major}.{Minor}";
}

public enum ShaderReflectionStatus
{
    Succeeded,
    Failed,
    Unsupported,
    Invalid,
    Incomplete,
    Cancelled
}

public enum ShaderInformationAvailability
{
    Known,
    Unknown,
    Unsupported,
    Unavailable
}

public enum ShaderReflectionDiagnosticSeverity
{
    Info,
    Warning,
    Error
}

public sealed record ShaderReflectionDiagnostic(
    ShaderReflectionDiagnosticSeverity Severity,
    string                             Code,
    string                             Message,
    ShaderStage?                       Stage = null,
    string?                            EntryPoint = null,
    ShaderArtifactId?                  Artifact = null
);

public enum ShaderInterfaceDirection
{
    Input,
    Output
}

public enum ShaderScalarType
{
    Unknown,
    Boolean,
    SignedInteger,
    UnsignedInteger,
    FloatingPoint
}

public enum ShaderTypeKind
{
    Unknown,
    Scalar,
    Vector,
    Matrix,
    Array,
    RuntimeArray,
    Structure,
    Image,
    Sampler,
    SampledImage,
    Opaque
}

public sealed class ShaderTypeDescription
{

    public ShaderTypeKind Kind { get; }
    public ShaderScalarType Scalar { get; }
    public int VectorWidth { get; }
    public int MatrixColumns { get; }
    public int MatrixRows { get; }
    public int? ArrayLength { get; }
    public ShaderInformationAvailability Availability { get; }
    public IReadOnlyList<ShaderTypeMember> Members { get; }
    public ShaderTypeDescription(
        ShaderTypeKind                 kind,
        ShaderScalarType               scalar = ShaderScalarType.Unknown,
        int                            vectorWidth = 0,
        int                            matrixColumns = 0,
        int                            matrixRows = 0,
        int?                           arrayLength = null,
        ShaderInformationAvailability  availability = ShaderInformationAvailability.Known,
        IEnumerable<ShaderTypeMember>? members = null
    )
    {
        Kind          = kind;
        Scalar        = scalar;
        VectorWidth   = vectorWidth;
        MatrixColumns = matrixColumns;
        MatrixRows    = matrixRows;
        ArrayLength   = arrayLength;
        Availability  = availability;
        Members       = new ReadOnlyCollection<ShaderTypeMember>(
            (members ?? Enumerable.Empty<ShaderTypeMember>()).ToArray()
        );
    }
}

public sealed record ShaderTypeMember(
    string                        Name,
    ShaderTypeDescription         Type,
    int?                          Offset = null,
    int?                          Size = null,
    int?                          Alignment = null,
    int?                          ArrayStride = null,
    int?                          MatrixStride = null,
    bool?                         RowMajor = null,
    ShaderInformationAvailability Availability = ShaderInformationAvailability.Known
);

public sealed class ShaderInterfaceVariable
{

    public string Name { get; }
    public ShaderInterfaceDirection Direction { get; }
    public ShaderTypeDescription Type { get; }
    public ShaderStage Stage { get; }
    public string EntryPoint { get; }
    public int? Location { get; }
    public int? Component { get; }
    public string? BuiltIn { get; }
    public IReadOnlyList<string> Qualifiers { get; }
    public int? ArrayLength { get; }
    public ShaderInterfaceVariable(
        string                   name,
        ShaderInterfaceDirection direction,
        ShaderTypeDescription    type,
        ShaderStage              stage,
        string                   entryPoint,
        int?                     location = null,
        int?                     component = null,
        string?                  builtIn = null,
        IEnumerable<string>?     qualifiers = null,
        int?                     arrayLength = null
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(entryPoint);
        Name        = name;
        Direction   = direction;
        Type        = type ?? throw new ArgumentNullException(nameof(type));
        Stage       = stage;
        EntryPoint  = entryPoint;
        Location    = location;
        Component   = component;
        BuiltIn     = builtIn;
        Qualifiers  = new ReadOnlyCollection<string>((qualifiers ?? Enumerable.Empty<string>()).ToArray());
        ArrayLength = arrayLength;
    }
}

public enum ShaderResourceKind
{
    Unknown,
    UniformBuffer,
    StorageBuffer,
    SampledImage,
    StorageImage,
    Sampler,
    CombinedImageSampler,
    TexelBuffer,
    InputAttachment,
    PushConstant,
    AccelerationStructure,
    Opaque
}

[Flags]
public enum ShaderResourceAccess
{
    None = 0,
    Read = 1,
    Write = 2,
    Atomic = 4
}

public sealed class ShaderResourceBinding
{

    public string Name { get; }
    public ShaderResourceKind Kind { get; }
    public ShaderTypeDescription Type { get; }
    public string EntryPoint { get; }
    public IReadOnlySet<ShaderStage> Stages { get; }
    public int? LogicalSet { get; }
    public int? Binding { get; }
    public int? ArrayCount { get; }
    public bool RuntimeArray { get; }
    public ShaderResourceAccess Access { get; }
    public ShaderInformationAvailability Availability { get; }
    public ShaderResourceLayout? Layout { get; }
    public ShaderResourceBinding(
        string                        name,
        ShaderResourceKind            kind,
        ShaderTypeDescription         type,
        string                        entryPoint,
        IEnumerable<ShaderStage>      stages,
        int?                          logicalSet = null,
        int?                          binding = null,
        int?                          arrayCount = null,
        bool                          runtimeArray = false,
        ShaderResourceAccess          access = ShaderResourceAccess.Read,
        ShaderInformationAvailability availability = ShaderInformationAvailability.Known,
        ShaderResourceLayout?         layout = null
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(entryPoint);
        Name         = name;
        Kind         = kind;
        Type         = type ?? throw new ArgumentNullException(nameof(type));
        EntryPoint   = entryPoint;
        Stages       = new ReadOnlySet<ShaderStage>(stages ?? throw new ArgumentNullException(nameof(stages)));
        LogicalSet   = logicalSet;
        Binding      = binding;
        ArrayCount   = arrayCount;
        RuntimeArray = runtimeArray;
        Access       = access;
        Availability = availability;
        Layout       = layout;
    }
}

public sealed record ShaderResourceLayout(
    int?                          Size = null,
    int?                          Alignment = null,
    int?                          Offset = null,
    int?                          ArrayStride = null,
    int?                          MatrixStride = null,
    bool?                         RowMajor = null,
    ShaderInformationAvailability Availability = ShaderInformationAvailability.Known
);

public sealed class ShaderSpecializationConstant
{

    public int ConstantId { get; }
    public string? Name { get; }
    public ShaderTypeDescription Type { get; }
    public object? DefaultValue { get; }
    public string EntryPoint { get; }
    public ShaderInformationAvailability Availability { get; }
    public ShaderSpecializationConstant(
        int                           constantId,
        ShaderTypeDescription         type,
        string                        entryPoint,
        string?                       name = null,
        object?                       defaultValue = null,
        ShaderInformationAvailability availability = ShaderInformationAvailability.Known
    )
    {
        if (constantId < 0)
            throw new ArgumentOutOfRangeException(nameof(constantId));

        ArgumentException.ThrowIfNullOrWhiteSpace(entryPoint);
        ConstantId   = constantId;
        Type         = type ?? throw new ArgumentNullException(nameof(type));
        EntryPoint   = entryPoint;
        Name         = string.IsNullOrWhiteSpace(name) ? null : name;
        DefaultValue = defaultValue;
        Availability = availability;
    }
}

public sealed record ShaderWorkgroupSize(
    int?                          X,
    int?                          Y,
    int?                          Z,
    ShaderInformationAvailability Availability,
    IReadOnlyList<int>?           SpecializationConstantIds = null
);

public sealed class ShaderEntryPointReflection
{

    public string Name { get; }
    public ShaderStage Stage { get; }
    public IReadOnlyList<ShaderInterfaceVariable> Inputs { get; }
    public IReadOnlyList<ShaderInterfaceVariable> Outputs { get; }
    public IReadOnlyList<ShaderResourceBinding> Resources { get; }
    public IReadOnlyList<ShaderSpecializationConstant> SpecializationConstants { get; }
    public ShaderWorkgroupSize? WorkgroupSize { get; }
    public ShaderEntryPointReflection(
        string                                     name,
        ShaderStage                                stage,
        IEnumerable<ShaderInterfaceVariable>?      inputs = null,
        IEnumerable<ShaderInterfaceVariable>?      outputs = null,
        IEnumerable<ShaderResourceBinding>?        resources = null,
        IEnumerable<ShaderSpecializationConstant>? specializationConstants = null,
        ShaderWorkgroupSize?                       workgroupSize = null
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name                    = name;
        Stage                   = stage;
        Inputs                  = new ReadOnlyCollection<ShaderInterfaceVariable>((inputs ?? Enumerable.Empty<ShaderInterfaceVariable>()).ToArray());
        Outputs                 = new ReadOnlyCollection<ShaderInterfaceVariable>((outputs ?? Enumerable.Empty<ShaderInterfaceVariable>()).ToArray());
        Resources               = new ReadOnlyCollection<ShaderResourceBinding>((resources ?? Enumerable.Empty<ShaderResourceBinding>()).ToArray());
        SpecializationConstants = new ReadOnlyCollection<ShaderSpecializationConstant>((specializationConstants ?? Enumerable.Empty<ShaderSpecializationConstant>()).ToArray());
        WorkgroupSize           = workgroupSize;
    }
}

public sealed record ShaderReflectorIdentity(string Id, string Technology, string Version)
{
    public bool IsValid => !string.IsNullOrWhiteSpace(Id)
        && !string.IsNullOrWhiteSpace(Technology)
        && !string.IsNullOrWhiteSpace(Version);
}

public sealed record ShaderReflectorDescriptor(
    ShaderReflectorIdentity            Identity,
    IReadOnlySet<ShaderArtifactFormat> Formats,
    bool                               IsAvailable = true
);

public sealed class ShaderReflectionResult
{

    public ShaderReflectionResultId Id { get; }
    public ShaderArtifactId Artifact { get; }
    public ShaderReflectionSchemaVersion Schema { get; }
    public ShaderReflectorIdentity Reflector { get; }
    public ShaderReflectionStatus Status { get; }
    public IReadOnlyList<ShaderEntryPointReflection> EntryPoints { get; }
    public IReadOnlyList<ShaderReflectionDiagnostic> Diagnostics { get; }
    public ShaderReflectionResult(
        ShaderReflectionResultId                 id,
        ShaderArtifactId                         artifact,
        ShaderReflectionSchemaVersion            schema,
        ShaderReflectorIdentity                  reflector,
        ShaderReflectionStatus                   status,
        IEnumerable<ShaderEntryPointReflection>  entryPoints,
        IEnumerable<ShaderReflectionDiagnostic>? diagnostics = null
    )
    {
        if (!id.IsValid || !artifact.IsValid || !schema.IsValid || !reflector.IsValid)
            throw new ArgumentException(
                "Reflection identity metadata is invalid."
            );

        Id          = id;
        Artifact    = artifact;
        Schema      = schema;
        Reflector   = reflector;
        Status      = status;
        EntryPoints = new ReadOnlyCollection<ShaderEntryPointReflection>((entryPoints ?? throw new ArgumentNullException(nameof(entryPoints))).ToArray());
        Diagnostics = new ReadOnlyCollection<ShaderReflectionDiagnostic>((diagnostics ?? Enumerable.Empty<ShaderReflectionDiagnostic>()).ToArray());
    }
}

public interface IShaderReflector
{
    ShaderReflectorDescriptor Descriptor { get; }

    ShaderReflectionResult Reflect(
        IShaderArtifact   artifact,
        CancellationToken cancellationToken = default
    );
}

public interface IShaderReflectionRegistry
{
    void Publish(ShaderReflectionResult result);
    bool TryGet(ShaderReflectionResultId id, out ShaderReflectionResult result);
    bool TryGetForArtifact(ShaderArtifactId artifact, out ShaderReflectionResult result);
    void Clear();
}

public sealed class ReadOnlySet<T> : ReadOnlyCollection<T>, IReadOnlySet<T>
    where T : notnull
{
    private readonly HashSet<T> _set;

    public ReadOnlySet(IEnumerable<T> values)
        : base((values ?? throw new ArgumentNullException(nameof(values))).Distinct().ToList())
        => _set = new HashSet<T>(Items);

    public new bool Contains(T item) => _set.Contains(item);
    public bool IsProperSubsetOf(IEnumerable<T> other) => _set.IsProperSubsetOf(other);
    public bool IsProperSupersetOf(IEnumerable<T> other) => _set.IsProperSupersetOf(other);
    public bool IsSubsetOf(IEnumerable<T> other) => _set.IsSubsetOf(other);
    public bool IsSupersetOf(IEnumerable<T> other) => _set.IsSupersetOf(other);
    public bool Overlaps(IEnumerable<T> other) => _set.Overlaps(other);
    public bool SetEquals(IEnumerable<T> other) => _set.SetEquals(other);
}
