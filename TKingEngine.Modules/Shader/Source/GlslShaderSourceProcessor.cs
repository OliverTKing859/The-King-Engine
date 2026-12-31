using System.Text.RegularExpressions;

using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Source.Processing;
using TKingEngine.Internal.Shader.Source.References;

namespace TKingEngine.Modules.Shader.Source;

internal sealed class GlslShaderSourceProcessor : IShaderSourceProcessor
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private static readonly Regex ReferencePattern = new(
        @"^\s*#\s*(?<kind>include|import)\s*[<""](?<path>[^>""]+)[>""]",
        RegexOptions.Compiled | RegexOptions.Multiline | RegexOptions.CultureInvariant
        );

    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public string Language => "GLSL";

    // ════════════════════════════════════════════════════════════════════════════════
    // PROCESSING
    // ════════════════════════════════════════════════════════════════════════════════

    public ShaderSourceProcessingFragment Process(IShaderSourceUnit sourceUnit)
    {
        ArgumentNullException.ThrowIfNull(sourceUnit);

        var references = new List<ShaderSourceReferenceOccurrence>();
        MatchCollection matches = ReferencePattern.Matches(sourceUnit.Content);

        foreach (Match match in matches)
        {
            string kind = match.Groups["kind"].Value;
            string path = match.Groups["path"].Value.Trim();
            int line = 1;
            for (int index = 0; index < match.Index && index < sourceUnit.Content.Length; index++)
            {
                if (sourceUnit.Content[index] == '\n')
                    line++;
            }

            references.Add(new ShaderSourceReferenceOccurrence(
                new ShaderSourceReference(
                    path,
                    string.Equals(
                        kind,
                        "import",
                        StringComparison.OrdinalIgnoreCase
                        )
                        ? ShaderSourceReferenceKind.Import
                        : ShaderSourceReferenceKind.Include
                    ),
                line,
                match.Index
                )
            );
        }

        return new ShaderSourceProcessingFragment(sourceUnit.Content, references);
    }
}
