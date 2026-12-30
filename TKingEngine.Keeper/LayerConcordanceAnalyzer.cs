using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace TKingEngine.Keeper;

/// <summary>
///     🛡️ <b>Layer concordance analyzer</b> protecting the assembly layer graph of the engine.
/// </summary>
/// <remarks>
///     <para>
///         🔀 <b>TKE019</b> enforces the dependency direction between engine assemblies.
///         Each engine assembly owns an explicit set of forbidden engine assemblies.
///         The rule compares the <i>containing assembly</i> of every referenced type, never
///         namespace strings, so it cannot be bypassed by namespace naming.
///     </para>
///     <para>
///         🏷️ <b>TKE020</b> enforces that every type declared in an engine assembly lives in a
///         namespace owned by that assembly. Deviations are only tolerated through the explicit
///         <see cref="ApprovedNamespaceBridges"/> ratchet, where each entry is a reviewed bridge
///         or a known drift scheduled for architectural cleanup.
///     </para>
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class LayerConcordanceAnalyzer : DiagnosticAnalyzer
{
    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public const string LayerDependencyId      = "TKE019";
    public const string NamespaceConcordanceId = "TKE020";

    private static readonly DiagnosticDescriptor LayerDependency = new(
        LayerDependencyId,
        "Engine layer may not depend on a forbidden engine assembly",
        "Engine assembly '{0}' may not reference engine assembly '{1}' ({2})",
        "Architecture.LayerBoundaries",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor NamespaceConcordance = new(
        NamespaceConcordanceId,
        "Type namespace must be owned by its assembly",
        "Type '{0}' is compiled into '{1}' but declares namespace '{2}'; move the type or declare an approved bridge",
        "Architecture.LayerBoundaries",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
        );

    private static readonly ImmutableArray<string> EngineAssemblyNames = ImmutableArray.Create(
        "TKingEngine.API",
        "TKingEngine.Assets",
        "TKingEngine.Composition",
        "TKingEngine.Core",
        "TKingEngine.Neutral",
        "TKingEngine.Infrastructure",
        "TKingEngine.Internal",
        "TKingEngine.Keeper",
        "TKingEngine.Mathematics",
        "TKingEngine.Modules",
        "TKingEngine.Root"
        );

    /// <summary>
    ///     🔀 <i>Forbidden referenced engine assemblies per compiled engine assembly.</i>
    ///     Mirrors the layer graph of the Schichtensystem: higher layers consume lower layers, never inversely.
    /// </summary>
    private static readonly ImmutableDictionary<string, ImmutableArray<string>> ForbiddenReferences =
        ImmutableDictionary.CreateRange(StringComparer.Ordinal, new Dictionary<string, ImmutableArray<string>>
        {
            ["TKingEngine.Mathematics"]   = ImmutableArray.CreateRange(EngineAssemblyNames),
            ["TKingEngine.API"]           = Forbid("TKingEngine.Internal",
                "TKingEngine.Composition",
                "TKingEngine.Core",
                "TKingEngine.Neutral",
                "TKingEngine.Infrastructure",
                "TKingEngine.Modules",
                "TKingEngine.Assets"
            ),

            ["TKingEngine.Internal"]      = Forbid(
                "TKingEngine.Composition",
                "TKingEngine.Core",
                "TKingEngine.Neutral",
                "TKingEngine.Infrastructure",
                "TKingEngine.Modules",
                "TKingEngine.Root",
                "TKingEngine.Assets"
                ),

            ["TKingEngine.Neutral"]      = Forbid(
                "TKingEngine.Composition",
                "TKingEngine.Core",
                "TKingEngine.Infrastructure",
                "TKingEngine.Modules",
                "TKingEngine.Root",
                "TKingEngine.Assets"
                ),

            // Composition ist die obere Modul-Integrationsgrenze: sie fügt Modules und Core
            // zusammen. Graphics (Neutral) wird ausschließlich über Modules integriert;
            // Infrastructure wird nur für die Backend-Service-Registrierung referenziert
            // (A3 modulowner-seitige Registrierung ist der Zielzustand).
            ["TKingEngine.Composition"]   = Forbid(
                "TKingEngine.Root",
                "TKingEngine.Assets",
                "TKingEngine.Neutral"
                ),

            ["TKingEngine.Infrastructure"]= Forbid(
                "TKingEngine.Composition",
                "TKingEngine.Core",
                "TKingEngine.Modules",
                "TKingEngine.Root",
                "TKingEngine.Assets"
                ),

            ["TKingEngine.Core"]          = Forbid(
                "TKingEngine.Neutral",
                "TKingEngine.Infrastructure",
                "TKingEngine.Modules",
                "TKingEngine.Root",
                "TKingEngine.Assets"
                ),

            ["TKingEngine.Modules"]       = Forbid(
                "TKingEngine.Root",
                "TKingEngine.Assets"
                ),

            ["TKingEngine.Root"]          = Forbid(
                "TKingEngine.Core",
                "TKingEngine.Neutral",
                "TKingEngine.Modules",
                "TKingEngine.Infrastructure"
                )
        }
        );

    /// <summary>
    ///     🏷️ <i>Reviewed namespace bridges and known drift ratchet.</i>
    ///     Key is the compiled assembly; the value lists namespace prefixes that deviate from the
    ///     owning assembly but are deliberately approved. Every entry must carry a justification.
    ///     New deviations must not be added without an explicit architectural decision.
    /// </summary>
    private static readonly ImmutableDictionary<string, ImmutableArray<string>> ApprovedNamespaceBridges =
        ImmutableDictionary.CreateRange(StringComparer.Ordinal, new Dictionary<string, ImmutableArray<string>>
        {
        }
        );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
        => ImmutableArray.Create(LayerDependency, NamespaceConcordance);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(StartCompilation);
    }

    private static void StartCompilation(CompilationStartAnalysisContext context)
    {
        string assemblyName = context.Compilation.AssemblyName ?? string.Empty;

        // 🧮 TKE019: assembly-identity based dependency direction guard.
        //
        // Only type references are checked here. Transitive assembly references cannot be
        // evaluated at this level — MSBuild passes every transitive project reference to the
        // compiler, so a compilation-end check would produce false positives (for example,
        // Core references Graphics transitively through Composition without using a type).
        // The direction of direct project references is enforced by the build-level
        // architecture test DirectProjectReferencesFollowTheEngineLayerGraph instead.
        if (ForbiddenReferences.TryGetValue(assemblyName, out ImmutableArray<string> forbidden)
            && !forbidden.IsDefaultOrEmpty)

        {
            context.RegisterSyntaxNodeAction(
                node => AnalyzeLayerReference(
                    node,
                    assemblyName,
                    forbidden
                    ),
                SyntaxKind.IdentifierName,
                SyntaxKind.GenericName,
                SyntaxKind.QualifiedName,
                SyntaxKind.AliasQualifiedName,
                SyntaxKind.ObjectCreationExpression,
                SyntaxKind.ImplicitObjectCreationExpression,
                SyntaxKind.CastExpression,
                SyntaxKind.AsExpression,
                SyntaxKind.IsExpression,
                SyntaxKind.TypeOfExpression,
                SyntaxKind.Attribute
                );
        }

        // 🏷️ TKE020: namespace ownership guard for declared types.
        context.RegisterSyntaxNodeAction(
            node => AnalyzeDeclaredNamespace(node, assemblyName),
            SyntaxKind.ClassDeclaration,
            SyntaxKind.StructDeclaration,
            SyntaxKind.RecordDeclaration,
            SyntaxKind.RecordStructDeclaration,
            SyntaxKind.InterfaceDeclaration,
            SyntaxKind.EnumDeclaration,
            SyntaxKind.DelegateDeclaration
            );
    }

    private static void AnalyzeLayerReference(
        SyntaxNodeAnalysisContext context,
        string                    assemblyName,
        ImmutableArray<string>    forbidden
        )
    {
        ISymbol? symbol = context.SemanticModel.GetSymbolInfo(context.Node).Symbol;
        if (symbol is IAliasSymbol alias)
            symbol = alias.Target;

        ITypeSymbol? referenced = symbol as ITypeSymbol
            ?? context.SemanticModel.GetTypeInfo(context.Node).Type;

        if (referenced is not { TypeKind: not TypeKind.Error }
            || referenced.ContainingAssembly is not { } containingAssembly)
            return;

        if (containingAssembly.Name == assemblyName || !forbidden.Contains(containingAssembly.Name))
            return;

        context.ReportDiagnostic(Diagnostic.Create(
            LayerDependency,
            context.Node.GetLocation(),
            assemblyName,
            containingAssembly.Name,
            $"type '{referenced.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)}'"
            )
        );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // ANALYZE DECLARED NAMESPACE
    // ════════════════════════════════════════════════════════════════════════════════
    private static void AnalyzeDeclaredNamespace(SyntaxNodeAnalysisContext context, string assemblyName)
    {
        // 🏷️ Every engine assembly is namespace-concordance checked, not only the ones with
        //    a TKE019 dependency entry. This closes the gate for Keeper, Assets and any future
        //    engine assembly against foreign-namespace drift.
        if (!assemblyName.StartsWith("TKingEngine.", StringComparison.Ordinal))
            return;

        if (context.SemanticModel.GetDeclaredSymbol(context.Node) is not INamedTypeSymbol type)
            return;

        string namespaceName = type.ContainingNamespace.ToDisplayString();
        string owningPrefix = assemblyName;

        if (namespaceName == owningPrefix || namespaceName.StartsWith(owningPrefix + ".", StringComparison.Ordinal))
            return;

        if (ApprovedNamespaceBridges.TryGetValue(assemblyName, out ImmutableArray<string> bridges)
            && bridges.Any(bridge =>
                namespaceName == bridge || namespaceName.StartsWith(bridge + ".", StringComparison.Ordinal)
            ))
            return;

        context.ReportDiagnostic(Diagnostic.Create(
            NamespaceConcordance,
            ((TypeDeclarationSyntax)context.Node).Identifier.GetLocation(),
            type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
            assemblyName,
            namespaceName
            )
        );
    }

    private static ImmutableArray<string> Forbid(params string[] names)
        => ImmutableArray.CreateRange(names);
}
