using System.Collections.ObjectModel;
using System.Security.Cryptography;
using System.Text;

namespace TKingEngine.Internal.Shader.Domain;

/// <summary>Compiler-neutral shader define. A null value means the define has no explicit value.</summary>
public readonly record struct ShaderDefine
{
    public ShaderDefine(string name, string? value = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (name.Any(char.IsControl))
            throw new ArgumentException(
                "A define name must not contain control characters.",
                nameof(name)
                );

        Name  = name;
        Value = value;
    }

    public string Name { get; }
    public string? Value { get; }
    public bool HasValue => Value is not null;
    public bool IsValid => !string.IsNullOrWhiteSpace(Name) && !Name.Any(char.IsControl);
}

/// <summary>
///     Immutable, deterministic set of compiler defines for a shader variant.
/// </summary>
/// <remarks>
///     Engine-internal value object: defines are ordered, validated for duplicates and
///     captured as a stable fingerprint. This is distinct from the public API variant
///     configuration record, which only carries the game-supplied define dictionary.
/// </remarks>
public sealed class ShaderVariantDefineSet
{
    public static ShaderVariantDefineSet Empty { get; } = new(Array.Empty<ShaderDefine>());

    public IReadOnlyList<ShaderDefine> Defines { get; }
    public string Fingerprint { get; }

    public ShaderVariantDefineSet(IEnumerable<ShaderDefine> defines)
    {
        ArgumentNullException.ThrowIfNull(defines);
        ShaderDefine[] values = defines.ToArray();
        var duplicate = values
            .GroupBy(static define => define.Name, StringComparer.Ordinal)
            .FirstOrDefault(group => group.Count() > 1);
        if (duplicate is not null)
            throw new ArgumentException(
                $"The define '{duplicate.Key}' occurs more than once.",
                nameof(defines)
                );

        if (values.Any(static define => !define.IsValid))
            throw new ArgumentException(
                "The variant contains an invalid define.",
                nameof(defines)
                );

        Defines     = new ReadOnlyCollection<ShaderDefine>(
            values.OrderBy(static define => define.Name, StringComparer.Ordinal).ToArray()
            );
        Fingerprint = CalculateFingerprint(Defines);
    }

    public ShaderCompilationOptions MergeInto(ShaderCompilationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var merged = new List<ShaderDefine>(Defines);
        foreach ((string name, string value) in options.Defines)
        {
            var existing = Defines.FirstOrDefault(define =>
                string.Equals(
                    define.Name,
                    name,
                    StringComparison.Ordinal
                    )
            );
            if (existing.IsValid)
            {
                if (!existing.HasValue || !string.Equals(
                    existing.Value,
                    value,
                    StringComparison.Ordinal
                    ))
                    throw new ArgumentException(
                        $"Define '{name}' conflicts with the variant configuration.",
                        nameof(options)
                        );

                continue;
            }

            merged.Add(new ShaderDefine(name, value));
        }

        var dictionary = merged.ToDictionary(
            static define => define.Name,
            static define => define.Value ?? string.Empty,
            StringComparer.Ordinal
            );

        return new ShaderCompilationOptions(
            options.Optimization,
            options.GenerateDebugInfo,
            options.WarningsAsErrors,
            dictionary
            );
    }

    private static string CalculateFingerprint(IReadOnlyList<ShaderDefine> defines)
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(
            stream,
            Encoding.UTF8,
            leaveOpen: true
            ))
        {
            writer.Write(defines.Count);
            foreach (ShaderDefine define in defines)
            {
                writer.Write(define.Name);
                writer.Write(define.HasValue);
                if (define.HasValue)
                    writer.Write(define.Value!);
            }
        }

        return $"sha256:{Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant()}";
    }
}
