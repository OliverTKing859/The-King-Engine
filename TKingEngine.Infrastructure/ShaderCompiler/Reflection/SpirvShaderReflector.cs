using System.Buffers.Binary;
using System.Text;

using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Reflection.Diagnostics;
using TKingEngine.Internal.Shader.Reflection.EntryPoints;
using TKingEngine.Internal.Shader.Reflection.Reflectors;
using TKingEngine.Internal.Shader.Reflection.Resources;
using TKingEngine.Internal.Shader.Reflection.Results;
using TKingEngine.Internal.Shader.Reflection.Types;
using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Infrastructure.ShaderCompiler.Reflection;

/// <summary>Own SPIR-V reader and neutral reflection adapter.</summary>
internal sealed class SpirvShaderReflector : IShaderReflector
{
    private const uint Magic = 0x07230203;
    private const int  SchemaMajor = 1;
    private const int  SchemaMinor = 0;

    private static readonly IReadOnlySet<ShaderArtifactFormat> Formats =
        new HashSet<ShaderArtifactFormat> { new("SPIR-V") };

    public ShaderReflectorDescriptor Descriptor => new(
        new ShaderReflectorIdentity(
            "spirv-native",
            "TKE SPIR-V Analyzer",
            "1.0"
            ),
        Formats
        );

    public ShaderReflectionResult Reflect(
        IShaderArtifact   artifact,
        CancellationToken cancellationToken = default
        )
    {
        ArgumentNullException.ThrowIfNull(artifact);
        cancellationToken.ThrowIfCancellationRequested();
        var diagnostics = new List<ShaderReflectionDiagnostic>();
        if (!string.Equals(
            artifact.Format.Value,
            "SPIR-V",
            StringComparison.OrdinalIgnoreCase
            ))
        {
            diagnostics.Add(new(ShaderReflectionDiagnosticSeverity.Error, "UnsupportedFormat", "The SPIR-V reflector only accepts SPIR-V artifacts.", Artifact: artifact.Id));

            return Result(
                artifact,
                ShaderReflectionStatus.Unsupported,
                Array.Empty<ShaderEntryPointReflection>(),
                diagnostics
                );
        }

        try
        {
            SpirvModule module = SpirvModule.Read(artifact.Data.Span, diagnostics);
            if (diagnostics.Any(static d => d.Severity == ShaderReflectionDiagnosticSeverity.Error))
                return Result(
                    artifact,
                    ShaderReflectionStatus.Invalid,
                    Array.Empty<ShaderEntryPointReflection>(),
                    diagnostics
                    );

            IReadOnlyList<ShaderEntryPointReflection> entries = module.BuildReflection(
                cancellationToken,
                diagnostics,
                artifact.EntryPoint
                );
            ShaderReflectionStatus status = diagnostics.Any(static d => d.Severity == ShaderReflectionDiagnosticSeverity.Error)
                ? ShaderReflectionStatus.Failed
                : ShaderReflectionStatus.Succeeded;

            return Result(
                artifact,
                status,
                entries,
                diagnostics
                );
        }

        catch (OperationCanceledException)
        {
            throw;
        }

        catch (Exception exception)
        {
            diagnostics.Add(new(ShaderReflectionDiagnosticSeverity.Error, "AnalyzerFailure", exception.Message, Artifact: artifact.Id));

            return Result(
                artifact,
                ShaderReflectionStatus.Failed,
                Array.Empty<ShaderEntryPointReflection>(),
                diagnostics
                );
        }
    }

    private ShaderReflectionResult Result(
        IShaderArtifact                           artifact,
        ShaderReflectionStatus                    status,
        IReadOnlyList<ShaderEntryPointReflection> entries,
        IReadOnlyList<ShaderReflectionDiagnostic> diagnostics
        )
        => new(
            new ShaderReflectionResultId($"raw:{artifact.Id}"),
            artifact.Id,
            new ShaderReflectionSchemaVersion(SchemaMajor, SchemaMinor),
            Descriptor.Identity,
            status,
            entries,
            diagnostics
            );
}

internal sealed class SpirvModule
{
    private readonly Dictionary<uint, string>                         _names = new();
    private readonly Dictionary<uint, SpirvType>                      _types = new();
    private readonly Dictionary<uint, SpirvVariable>                  _variables = new();
    private readonly Dictionary<uint, uint>                           _constants = new();
    private readonly Dictionary<uint, uint>                           _constantTypes = new();
    private readonly Dictionary<uint, SpirvDecorations>               _decorations = new();
    private readonly Dictionary<(uint, uint), SpirvMemberDecorations> _memberDecorations = new();
    private readonly List<SpirvEntryPoint>                            _entryPoints = new();
    private readonly Dictionary<uint, SpirvWorkgroup>                 _workgroups = new();

    private SpirvModule()
    {
    }

    public static SpirvModule Read(
        ReadOnlySpan<byte>                      bytes,
        ICollection<ShaderReflectionDiagnostic> diagnostics
        )
    {
        if (bytes.Length < 20 || bytes.Length % 4 != 0)
        {
            diagnostics.Add(new(ShaderReflectionDiagnosticSeverity.Error, "InvalidModuleSize", "The SPIR-V module is not a complete word-aligned module."));

            return new SpirvModule();
        }

        uint[] words = new uint[bytes.Length / 4];
        for (int index = 0; index < words.Length; index++)
            words[index] = BinaryPrimitives.ReadUInt32LittleEndian(bytes.Slice(index * 4, 4));

        if (words[0] != 0x07230203)
        {
            diagnostics.Add(new(ShaderReflectionDiagnosticSeverity.Error, "InvalidMagic", "The SPIR-V magic number is invalid."));

            return new SpirvModule();
        }

        var module = new SpirvModule();
        int offset = 5;
        while (offset < words.Length)
        {
            uint instruction = words[offset];
            int wordCount = checked((int)(instruction >> 16));
            ushort opcode = (ushort)(instruction & 0xFFFF);
            if (wordCount < 1 || offset + wordCount > words.Length)
            {
                diagnostics.Add(new(ShaderReflectionDiagnosticSeverity.Error, "InvalidInstructionLength", "A SPIR-V instruction exceeds the module bounds."));
                break;
            }

            ReadInstruction(
                module,
                opcode,
                words.AsSpan(offset + 1, wordCount - 1),
                diagnostics
                );
            offset += wordCount;
        }

        if (module._entryPoints.Count == 0)
            diagnostics.Add(new(ShaderReflectionDiagnosticSeverity.Warning, "NoEntryPoint", "The SPIR-V module contains no entry point."));

        return module;
    }

    public IReadOnlyList<ShaderEntryPointReflection> BuildReflection(
        CancellationToken                       cancellationToken,
        ICollection<ShaderReflectionDiagnostic> diagnostics,
        string                                  fallbackEntryPoint = "main"
        )
    {
        var result = new List<ShaderEntryPointReflection>();
        foreach (SpirvEntryPoint entry in _entryPoints)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ShaderStage stage = ToStage(entry.ExecutionModel, diagnostics);
            string entryPoint = string.IsNullOrWhiteSpace(entry.Name) ? fallbackEntryPoint : entry.Name;
            var inputs = new List<ShaderInterfaceVariable>();
            var outputs = new List<ShaderInterfaceVariable>();
            var resources = new List<ShaderResourceBinding>();

            foreach (uint id in entry.InterfaceIds)
            {
                if (!_variables.TryGetValue(id, out SpirvVariable? variable))
                    continue;

                string name = _names.TryGetValue(id, out string? named) && !string.IsNullOrWhiteSpace(named)
                    ? named : $"id_{id}";
                ShaderTypeDescription type = Describe(
                    PointeeType(variable),
                    new HashSet<uint>(),
                    diagnostics
                    );
                SpirvDecorations decoration = GetDecoration(id);
                if (variable.StorageClass == 1 || variable.StorageClass == 3)
                {
                    var value = new ShaderInterfaceVariable(
                        name,
                        variable.StorageClass == 1 ? ShaderInterfaceDirection.Input : ShaderInterfaceDirection.Output,
                        type,
                        stage,
                         entryPoint,
                        decoration.Location,
                        decoration.Component,
                        decoration.BuiltIn,
                        decoration.Qualifiers,
                        type.ArrayLength
                        );
                    if (value.Direction == ShaderInterfaceDirection.Input)
                        inputs.Add(value); else
                        outputs.Add(value);
                }

                else if (IsResourceStorageClass(variable.StorageClass))
                {
                    resources.Add(BuildResource(
                        name,
                        variable,
                        type,
                        stage,
                        entryPoint,
                        diagnostics
                        )
                    );
                }
            }

            foreach (SpirvVariable variable in _variables.Values.Where(value => IsResourceStorageClass(value.StorageClass)))
            {
                if (entry.InterfaceIds.Contains(variable.Id))
                    continue;
                // Resources not listed in OpEntryPoint are legal in some producer configurations.
                // They remain analyzable, but are assigned to the current entry point explicitly.
                string name = _names.TryGetValue(variable.Id, out string? named) && !string.IsNullOrWhiteSpace(named)
                    ? named : $"id_{variable.Id}";
                if (!resources.Any(resource => resource.Name == name))
                    resources.Add(BuildResource(
                        name,
                        variable,
                        Describe(
                            PointeeType(variable),
                            new HashSet<uint>(),
                            diagnostics
                            ),
                        stage,
                        entryPoint,
                        diagnostics
                        )
                    );
            }

            var constants = _constants
                .Where(pair => GetDecoration(pair.Key).SpecId.HasValue)
                .Select(pair => BuildSpecialization(
                    pair.Key,
                    entryPoint,
                    diagnostics
                    )
                )
                .Where(static value => value is not null)
                .Cast<ShaderSpecializationConstant>()
                .ToArray();
            ShaderWorkgroupSize? workgroup = _workgroups.TryGetValue(entry.Id, out SpirvWorkgroup? workgroupValue)
                ? workgroupValue.ToDomain(_constants)
                : null;

            result.Add(new ShaderEntryPointReflection(
                entryPoint,
                stage,
                inputs,
                outputs,
                resources,
                constants,
                workgroup
                )
            );
        }

        return result;
    }

    private ShaderResourceBinding BuildResource(
        string                                  name,
        SpirvVariable                           variable,
        ShaderTypeDescription                   type,
        ShaderStage                             stage,
        string                                  entryPoint,
        ICollection<ShaderReflectionDiagnostic> diagnostics
        )
    {
        SpirvDecorations decoration = GetDecoration(variable.Id);
        ShaderResourceKind kind = variable.StorageClass switch
        {
            9 => ShaderResourceKind.PushConstant,
            12 => ShaderResourceKind.StorageBuffer,
            2 => ShaderResourceKind.UniformBuffer,
            0 => ResourceKindFromType(PointeeType(variable)),
            _ => ShaderResourceKind.Unknown
        };
        if (kind == ShaderResourceKind.Unknown)
            diagnostics.Add(new(ShaderReflectionDiagnosticSeverity.Warning, "UnsupportedResource", $"Resource '{name}' could not be classified.", stage, entryPoint));

        SpirvType typeInfo = ResolveType(PointeeType(variable));
        bool runtimeArray = typeInfo.Kind == SpirvTypeKind.RuntimeArray;
        int? arrayCount = typeInfo.Kind == SpirvTypeKind.Array && _constants.TryGetValue(typeInfo.LengthId, out uint length)
            ? checked((int)length)
            : null;
        var access = variable.StorageClass == 12 ? ShaderResourceAccess.Read | ShaderResourceAccess.Write : ShaderResourceAccess.Read;

        return new ShaderResourceBinding(
            name,
            kind,
            type,
            entryPoint,
            new[] { stage },
            decoration.DescriptorSet,
            decoration.Binding,
            arrayCount,
            runtimeArray,
            access,
            kind == ShaderResourceKind.Unknown ? ShaderInformationAvailability.Unsupported : ShaderInformationAvailability.Known,
            BuildLayout(PointeeType(variable), diagnostics)
            );
    }

    private ShaderResourceLayout? BuildLayout(uint typeId, ICollection<ShaderReflectionDiagnostic> diagnostics)
    {
        SpirvType type = ResolveType(typeId);
        if (type.Kind is not (SpirvTypeKind.Structure or SpirvTypeKind.Array or SpirvTypeKind.RuntimeArray))
            return null;

        return new ShaderResourceLayout(
            Size: null,
            Alignment: null,
            Offset: GetMemberDecoration(typeId, 0).Offset,
            ArrayStride: GetDecoration(typeId).ArrayStride,
            MatrixStride: null,
            RowMajor: null,
            Availability: ShaderInformationAvailability.Known
            );
    }

    private ShaderSpecializationConstant? BuildSpecialization(
        uint                                    id,
        string                                  entryPoint,
        ICollection<ShaderReflectionDiagnostic> diagnostics
        )
    {
        if (!_constantTypes.TryGetValue(id, out uint constantType))
            return null;

        SpirvDecorations decorations = GetDecoration(id);
        if (!decorations.SpecId.HasValue)
            return null;

        ShaderTypeDescription type = Describe(
            constantType,
            new HashSet<uint>(),
            diagnostics
            );
        object? value = _constants.TryGetValue(id, out uint raw) ? raw : null;

        return new ShaderSpecializationConstant(
            decorations.SpecId.Value,
            type,
            entryPoint,
            _names.GetValueOrDefault(id),
            value
            );
    }

    private uint PointeeType(SpirvVariable variable)
    {
        SpirvType type = ResolveType(variable.TypeId);

        return type.Kind == SpirvTypeKind.Pointer ? type.ElementType : variable.TypeId;
    }

    private ShaderTypeDescription Describe(
        uint                                    id,
        ISet<uint>                              stack,
        ICollection<ShaderReflectionDiagnostic> diagnostics
        )
    {
        if (!stack.Add(id))
            return new ShaderTypeDescription(ShaderTypeKind.Unknown, availability: ShaderInformationAvailability.Unavailable);

        try
        {
            SpirvType type = ResolveType(id);

            return type.Kind switch
            {
                SpirvTypeKind.Bool => new(ShaderTypeKind.Scalar, ShaderScalarType.Boolean),
                SpirvTypeKind.Int => new(ShaderTypeKind.Scalar, type.Signed ? ShaderScalarType.SignedInteger : ShaderScalarType.UnsignedInteger),
                SpirvTypeKind.Float => new(ShaderTypeKind.Scalar, ShaderScalarType.FloatingPoint),
                SpirvTypeKind.Vector => new(ShaderTypeKind.Vector, Describe(
                    type.ElementType,
                    stack,
                    diagnostics
                    ).Scalar, type.ElementCount
                ),
                SpirvTypeKind.Matrix => new(ShaderTypeKind.Matrix, Describe(
                    type.ElementType,
                    stack,
                    diagnostics
                    ).Scalar, type.ElementCount, type.RowCount
                ),
                SpirvTypeKind.Array => new(ShaderTypeKind.Array, availability: ShaderInformationAvailability.Known),
                SpirvTypeKind.RuntimeArray => new(ShaderTypeKind.RuntimeArray, availability: ShaderInformationAvailability.Known),
                SpirvTypeKind.Structure => new(ShaderTypeKind.Structure, members: type.Members.Select((member, index) => new ShaderTypeMember(
                    _names.GetValueOrDefault(member, $"member_{index}"), Describe(
                        member,
                        stack,
                        diagnostics
                        ), GetMemberDecoration(id, index).Offset
                    )
                )
                ),
                SpirvTypeKind.Image => new(ShaderTypeKind.Image),
                SpirvTypeKind.Sampler => new(ShaderTypeKind.Sampler),
                SpirvTypeKind.SampledImage => new(ShaderTypeKind.SampledImage),
                SpirvTypeKind.Opaque => new(ShaderTypeKind.Opaque),
                _ => new ShaderTypeDescription(ShaderTypeKind.Unknown, availability: ShaderInformationAvailability.Unsupported)
            };
        }

        finally
        {
            stack.Remove(id);
        }
    }

    private SpirvType ResolveType(uint id)
        => _types.TryGetValue(id, out SpirvType? value) ? value : new SpirvType(SpirvTypeKind.Unknown);

    private SpirvDecorations GetDecoration(uint id)
        => _decorations.TryGetValue(id, out SpirvDecorations? value) ? value : new SpirvDecorations();

    private SpirvMemberDecorations GetMemberDecoration(uint id, int member)
        => _memberDecorations.TryGetValue((id, (uint)member), out SpirvMemberDecorations? value) ? value : new SpirvMemberDecorations();

    private ShaderResourceKind ResourceKindFromType(uint typeId)
        => ResolveType(typeId).Kind switch
        {
            SpirvTypeKind.Sampler => ShaderResourceKind.Sampler,
            SpirvTypeKind.SampledImage => ShaderResourceKind.CombinedImageSampler,
            SpirvTypeKind.Image => ShaderResourceKind.SampledImage,
            _ => ShaderResourceKind.Opaque
        };

    private static bool IsResourceStorageClass(uint storageClass)
        => storageClass is 0 or 2 or 9 or 12;

    private static ShaderStage ToStage(uint model, ICollection<ShaderReflectionDiagnostic> diagnostics)
        => model switch
        {
            0 => ShaderStage.Vertex,
            1 => ShaderStage.TessellationControl,
            2 => ShaderStage.TessellationEvaluation,
            3 => ShaderStage.Geometry,
            4 => ShaderStage.Fragment,
            5 => ShaderStage.Compute,
            _ => UnknownStage(model, diagnostics)
        };

    private static ShaderStage UnknownStage(uint model, ICollection<ShaderReflectionDiagnostic> diagnostics)
    {
        diagnostics.Add(new(ShaderReflectionDiagnosticSeverity.Error, "UnsupportedExecutionModel", $"SPIR-V execution model '{model}' is not supported."));

        return ShaderStage.Compute;
    }

    private static void ReadInstruction(
        SpirvModule                             module,
        ushort                                  opcode,
        ReadOnlySpan<uint>                      operands,
        ICollection<ShaderReflectionDiagnostic> diagnostics
        )
    {
        switch (opcode)
        {
            case 5 when operands.Length >= 2:
                module._names[operands[0]] = DecodeString(operands[1..]);
                break;
            case 15 when operands.Length >= 3:
            {
                string name = DecodeString(operands[2..], out int consumed);
                module._entryPoints.Add(new(operands[0], operands[1], operands[2], name, operands[(2 + consumed)..].ToArray()));
                break;
            }
            case 16 when operands.Length >= 2:
                module._workgroups[operands[0]] = SpirvWorkgroup.From(operands[1], operands[2..].ToArray());
                break;
            case 21 when operands.Length >= 3:
                module._types[operands[0]] = SpirvType.Int(operands[2] != 0);
                break;
            case 20 when operands.Length >= 1: module._types[operands[0]] = new(SpirvTypeKind.Bool); break;
            case 22 when operands.Length >= 2: module._types[operands[0]] = new(SpirvTypeKind.Float); break;
            case 23 when operands.Length >= 3: module._types[operands[0]] = SpirvType.Vector(operands[1], operands[2]); break;
            case 24 when operands.Length >= 3: module._types[operands[0]] = SpirvType.Matrix(operands[1], operands[2]); break;
            case 25 when operands.Length >= 1: module._types[operands[0]] = new(SpirvTypeKind.Image); break;
            case 26 when operands.Length >= 1: module._types[operands[0]] = new(SpirvTypeKind.Sampler); break;
            case 27 when operands.Length >= 2: module._types[operands[0]] = new(SpirvTypeKind.SampledImage, operands[1]); break;
            case 28 when operands.Length >= 3: module._types[operands[0]] = SpirvType.Array(operands[1], operands[2]); break;
            case 29 when operands.Length >= 2: module._types[operands[0]] = new(SpirvTypeKind.RuntimeArray, operands[1]); break;
            case 30 when operands.Length >= 1: module._types[operands[0]] = SpirvType.Structure(operands[1..].ToArray()); break;
            case 31 when operands.Length >= 1: module._types[operands[0]] = new(SpirvTypeKind.Opaque); break;
            case 32 when operands.Length >= 3: module._types[operands[0]] = new(SpirvTypeKind.Pointer, operands[2]); break;
            case 43 when operands.Length >= 3:
                module._constantTypes[operands[1]] = operands[0];
                module._constants[operands[1]] = operands[2];
                break;
            case 48 when operands.Length >= 2:
                module._constantTypes[operands[1]] = operands[0];
                module._constants[operands[1]] = 1;
                break;
            case 49 when operands.Length >= 2:
                module._constantTypes[operands[1]] = operands[0];
                module._constants[operands[1]] = 0;
                break;
            case 50 when operands.Length >= 3:
                module._constantTypes[operands[1]] = operands[0];
                module._constants[operands[1]] = operands[2];
                break;
            case 59 when operands.Length >= 3: module._variables[operands[1]] = new(operands[1], operands[0], operands[2]); break;
            case 71 when operands.Length >= 2: module.ApplyDecoration(operands); break;
            case 72 when operands.Length >= 3: module.ApplyMemberDecoration(operands); break;
            default:
                // Unknown instructions are intentionally ignored unless their absence prevents a required result.
                break;
        }
    }

    private void ApplyDecoration(ReadOnlySpan<uint> operands)
    {
        SpirvDecorations decoration = GetDecoration(operands[0]);
        switch (operands[1])
        {
            case 1 when operands.Length >= 3: decoration.SpecId = checked((int)operands[2]); break;
            case 4: decoration.RowMajor = true; break;
            case 5: decoration.RowMajor = false; break;
            case 6 when operands.Length >= 3: decoration.ArrayStride = checked((int)operands[2]); break;
            case 7 when operands.Length >= 3: decoration.MatrixStride = checked((int)operands[2]); break;
            case 11 when operands.Length >= 3: decoration.BuiltIn = operands[2].ToString(); break;
            case 13: decoration.Qualifiers.Add("NoPerspective"); break;
            case 14: decoration.Qualifiers.Add("Flat"); break;
            case 15: decoration.Qualifiers.Add("Patch"); break;
            case 16: decoration.Qualifiers.Add("Centroid"); break;
            case 17: decoration.Qualifiers.Add("Sample"); break;
            case 30 when operands.Length >= 3: decoration.Location = checked((int)operands[2]); break;
            case 31 when operands.Length >= 3: decoration.Component = checked((int)operands[2]); break;
            case 33 when operands.Length >= 3: decoration.Binding = checked((int)operands[2]); break;
            case 34 when operands.Length >= 3: decoration.DescriptorSet = checked((int)operands[2]); break;
        }
        _decorations[operands[0]] = decoration;
    }

    private void ApplyMemberDecoration(ReadOnlySpan<uint> operands)
    {
        SpirvMemberDecorations decoration = GetMemberDecoration(operands[0], checked((int)operands[1]));
        switch (operands[2])
        {
            case 4: decoration.RowMajor = true; break;
            case 5: decoration.RowMajor = false; break;
            case 7 when operands.Length >= 4: decoration.MatrixStride = checked((int)operands[3]); break;
            case 35 when operands.Length >= 4: decoration.Offset = checked((int)operands[3]); break;
        }
        _memberDecorations[(operands[0], operands[1])] = decoration;
    }

    private static string DecodeString(ReadOnlySpan<uint> words) => DecodeString(words, out _);

    private static string DecodeString(ReadOnlySpan<uint> words, out int consumed)
    {
        Span<byte> buffer = stackalloc byte[words.Length * 4];
        int length = 0;
        consumed = 0;
        foreach (uint word in words)
        {
            consumed++;
            for (int index = 0; index < 4; index++)
            {
                byte value = (byte)(word >> (index * 8));
                if (value == 0)
                    return Encoding.UTF8.GetString(buffer[..length]);

                buffer[length++] = value;
            }
        }

        return Encoding.UTF8.GetString(buffer[..length]);
    }

    private sealed record SpirvVariable(uint Id, uint TypeId, uint StorageClass)
    {
    }

    private sealed record SpirvEntryPoint(uint ExecutionModel, uint Id, uint StringStart, string Name, IReadOnlyList<uint> InterfaceIds);
    private sealed record SpirvVariableEntry(uint Id, uint TypeId, uint StorageClass);

    private sealed record SpirvWorkgroup(uint Mode, IReadOnlyList<uint> Values)
    {
        public static SpirvWorkgroup From(uint mode, IReadOnlyList<uint> values) => new(mode, values);

        public ShaderWorkgroupSize ToDomain(IReadOnlyDictionary<uint, uint> constants)
        {
            bool ids = Mode == 38;
            int? Value(int index)
            {
                if (index >= Values.Count)
                    return null;

                return ids && constants.TryGetValue(Values[index], out uint value) ? checked((int)value) : ids ? null : checked((int)Values[index]);
            }

            return new ShaderWorkgroupSize(Value(0), Value(1), Value(2), ids ? ShaderInformationAvailability.Unknown : ShaderInformationAvailability.Known,
                ids ? Values.Select(value => constants.ContainsKey(value) ? (int?)null : null).Where(value => value.HasValue).Select(value => value!.Value).ToArray() : Array.Empty<int>()
            );
        }
    }
}
