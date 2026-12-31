using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Source.Dependencies;
using TKingEngine.Internal.Shader.Source.Diagnostics;
using TKingEngine.Internal.Shader.Source.Processing;
using TKingEngine.Internal.Shader.Source.References;
using TKingEngine.Internal.Shader.Source.Resolution;
using TKingEngine.Internal.Shader.Source.Results;

namespace TKingEngine.Modules.Shader.Source;

internal sealed class ShaderSourceProcessingService : IShaderSourceProcessingService
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly IShaderSourceResolver          _resolver;
    private readonly IShaderSourceProcessorRegistry _processors;

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderSourceProcessingService(
        IShaderSourceResolver          resolver,
        IShaderSourceProcessorRegistry processors
        )
    {
        _resolver   = resolver   ?? throw new ArgumentNullException(nameof(resolver));
        _processors = processors ?? throw new ArgumentNullException(nameof(processors));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // SOURCE PROCESSING
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderSourceProcessingResult Process(ShaderSourceReference root)
    {
        ShaderSourceResolution resolution = _resolver.Resolve(root);
        if (!resolution.Succeeded || resolution.Asset is null || resolution.Unit is null)
            return CreateFailedResult(root, resolution.Diagnostics);

        var graph = new ShaderDependencyGraph();
        var diagnostics = new List<ShaderSourceDiagnostic>(resolution.Diagnostics);
        var stack = new List<ShaderSourceUnitId>();

        graph.AddNode(ToNode(
            resolution.Asset,
            resolution.Unit,
            ShaderDependencyResolutionStatus.Resolved
            )
        );
        string processedContent = ProcessUnit(
            resolution.Asset,
            resolution.Unit,
            graph,
            diagnostics,
            stack
            );

        var processedUnit = new ShaderSourceUnit(
            new ShaderSourceUnitId($"processed:{resolution.Unit.Id}"),
            resolution.Asset.Id,
            resolution.Unit.Language,
            processedContent,
            resolution.Unit.Format,
            resolution.Unit.LanguageVersion,
            resolution.Unit.DeclaredStage,
            ShaderSourceUnitKind.Processed
            );

        return new ShaderSourceProcessingResult(
            resolution.Asset,
            resolution.Unit,
            processedUnit,
            graph,
            diagnostics,
            new Dictionary<string, string>
            {
                ["ProcessorLanguage"] = resolution.Unit.Language,
                ["RootLogicalPath"] = resolution.Asset.LogicalPath
            }
            );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPER METHODS
    // ════════════════════════════════════════════════════════════════════════════════
    private string ProcessUnit(
        IShaderSourceAsset                  asset,
        IShaderSourceUnit                   unit,
        ShaderDependencyGraph               graph,
        ICollection<ShaderSourceDiagnostic> diagnostics,
        IList<ShaderSourceUnitId>           stack
        )
    {
        if (stack.Contains(unit.Id))
        {
            int cycleStart = stack.IndexOf(unit.Id);
            var cycle = stack.Skip(cycleStart).Append(unit.Id).ToArray();
            graph.AddCycle(cycle);
            diagnostics.Add(new ShaderSourceDiagnostic(
                ShaderSourceDiagnosticSeverity.Error,
                $"Cyclic shader source dependency detected at '{asset.LogicalPath}'.",
                unit.Id,
                Code: "CyclicDependency"
                )
            );

            return string.Empty;
        }

        stack.Add(unit.Id);
        try
        {
            IShaderSourceProcessor processor;
            try
            {
                processor = _processors.Resolve(unit.Language);
            }

            catch (Exception exception)
            {
                diagnostics.Add(new ShaderSourceDiagnostic(
                    ShaderSourceDiagnosticSeverity.Error,
                    exception.Message,
                    unit.Id,
                    Code: "ProcessorNotFound"
                    )
                );

                return string.Empty;
            }

            ShaderSourceProcessingFragment fragment = processor.Process(unit);
            if (fragment.References.Count == 0)
                return fragment.Content;

            var builder = new System.Text.StringBuilder(fragment.Content);
            for (int index = fragment.References.Count - 1; index >= 0; index--)
            {
                ShaderSourceReferenceOccurrence occurrence = fragment.References[index];
                ShaderSourceResolutionContext context = new(
                    asset.Id,
                    asset.LogicalPath,
                    asset.Provenance,
                    occurrence.Reference.Kind
                    );
                ShaderSourceResolution dependency = _resolver.Resolve(occurrence.Reference, context);

                if (!dependency.Succeeded || dependency.Asset is null || dependency.Unit is null)
                {
                    graph.AddEdge(new ShaderSourceDependencyEdge(
                        unit.Id,
                        null,
                        occurrence.Reference,
                        occurrence.Line,
                        occurrence.Column,
                        ShaderDependencyResolutionStatus.Missing
                        )
                    );
                    foreach (ShaderSourceDiagnostic diagnostic in dependency.Diagnostics)
                        diagnostics.Add(diagnostic);
                    builder.Remove(GetDirectiveStart(fragment.Content, occurrence), GetDirectiveLength(fragment.Content, occurrence));
                    continue;
                }

                graph.AddNode(ToNode(
                    dependency.Asset,
                    dependency.Unit,
                    ShaderDependencyResolutionStatus.Resolved
                    )
                );

                if (stack.Contains(dependency.Unit.Id))
                {
                    int cycleStart = stack.IndexOf(dependency.Unit.Id);
                    var cycle = stack.Skip(cycleStart).Append(dependency.Unit.Id).ToArray();
                    graph.AddCycle(cycle);
                    graph.AddEdge(new ShaderSourceDependencyEdge(
                        unit.Id,
                        dependency.Unit.Id,
                        occurrence.Reference,
                        occurrence.Line,
                        occurrence.Column,
                        ShaderDependencyResolutionStatus.CycleDetected
                        )
                    );
                    diagnostics.Add(new ShaderSourceDiagnostic(
                        ShaderSourceDiagnosticSeverity.Error,
                        $"Cyclic shader source dependency detected for '{dependency.Asset.LogicalPath}'.",
                        unit.Id,
                        occurrence.Line,
                        occurrence.Column,
                        "CyclicDependency"
                        )
                    );
                    builder.Remove(GetDirectiveStart(fragment.Content, occurrence), GetDirectiveLength(fragment.Content, occurrence));
                    continue;
                }

                graph.AddEdge(new ShaderSourceDependencyEdge(
                    unit.Id,
                    dependency.Unit.Id,
                    occurrence.Reference,
                    occurrence.Line,
                    occurrence.Column,
                    ShaderDependencyResolutionStatus.Resolved
                    )
                );

                string replacement = ProcessUnit(
                    dependency.Asset,
                    dependency.Unit,
                    graph,
                    diagnostics,
                    stack
                    );
                int start = GetDirectiveStart(fragment.Content, occurrence);
                int length = GetDirectiveLength(fragment.Content, occurrence);
                builder.Remove(start, length);
                builder.Insert(start, replacement + Environment.NewLine);
            }

            return builder.ToString();
        }

        finally
        {
            stack.RemoveAt(stack.Count - 1);
        }
    }

    private static ShaderSourceDependencyNode ToNode(
        IShaderSourceAsset               asset,
        IShaderSourceUnit                unit,
        ShaderDependencyResolutionStatus status
        )
        => new(unit.Id, asset.Id, asset.LogicalPath, unit.Language, asset.Provenance, status);

    private static ShaderSourceProcessingResult CreateFailedResult(
        ShaderSourceReference               root,
        IEnumerable<ShaderSourceDiagnostic> diagnostics
        )
    {
        var asset = new ShaderSourceAsset(
            new ShaderSourceAssetId($"missing:{root.Value}"),
            root.Value,
            "unknown",
            "unresolved"
            );
        var unit = new ShaderSourceUnit(
            new ShaderSourceUnitId($"missing:{root.Value}"),
            asset.Id,
            "unknown",
            string.Empty,
            kind: ShaderSourceUnitKind.Raw
            );
        var graph = new ShaderDependencyGraph();
        graph.AddNode(ToNode(
            asset,
            unit,
            ShaderDependencyResolutionStatus.Missing
            )
        );

        return new ShaderSourceProcessingResult(
            asset,
            unit,
            unit,
            graph,
            diagnostics.Append(new ShaderSourceDiagnostic(
                ShaderSourceDiagnosticSeverity.Error,
                $"Unable to resolve shader source '{root.Value}'.",
                unit.Id,
                Code: "RootSourceMissing"
                )
            )
            );
    }

    // ═══ The GLSL processor currently reports the complete directive location as its column.
    // ═══ Keeping these calculations local avoids coupling the neutral contracts to a parser.
    private static int GetDirectiveStart(
        string                          content,
        ShaderSourceReferenceOccurrence occurrence
        )
    {
        int line = occurrence.Line ?? 1;
        int start = 0;
        for (int current = 1; current < line; current++)
        {
            int newline = content.IndexOf('\n', start);
            if (newline < 0)
                return content.Length;

            start = newline + 1;
        }

        return start;
    }

    private static int GetDirectiveLength(
        string                          content,
        ShaderSourceReferenceOccurrence occurrence
        )
    {
        int start = GetDirectiveStart(content, occurrence);
        int end = content.IndexOf('\n', start);

        return (end < 0 ? content.Length : end) - start;
    }
}
