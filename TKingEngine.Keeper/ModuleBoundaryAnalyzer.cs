using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace TKingEngine.Keeper;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ModuleBoundaryAnalyzer : DiagnosticAnalyzer
{
    public const string CrossModuleReferenceId = "TKE001";
    public const string RootModuleReferenceId = "TKE002";
    public const string RootModuleCleanupId = "TKE003";
    public const string MissingModuleLifecycleId = "TKE004";

    private static readonly DiagnosticDescriptor CrossModuleReference = new(
        CrossModuleReferenceId,
        "Concrete module dependency is forbidden",
        "Module '{0}' references module-owned type '{1}' from module '{2}'; use a Composition/API contract",
        "Architecture.ModuleBoundaries",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor RootModuleReference = new(
        RootModuleReferenceId,
        "Root may only instantiate modules in the registration boundary",
        "Root code outside ModuleRegistration references module implementation '{0}'",
        "Architecture.RootBoundary",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor RootModuleCleanup = new(
        RootModuleCleanupId,
        "Root may not dispose module-owned resources",
        "Root calls module-owned cleanup '{0}'; the module must release its own resources",
        "Architecture.ResourceOwnership",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor MissingModuleLifecycle = new(
        MissingModuleLifecycleId,
        "Module class must implement the complete lifecycle contract",
        "Class '{0}' is in a module namespace but does not implement Composition.IModule",
        "Architecture.ModuleLifecycle",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly ImmutableHashSet<string> RootCleanupNames =
        ImmutableHashSet.Create(StringComparer.Ordinal,
            "Dispose",
            "Disposed",
            "DisposeRenderResources",
            "ReleaseResourceBindings");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
        => ImmutableArray.Create(
            CrossModuleReference,
            RootModuleReference,
            RootModuleCleanup,
            MissingModuleLifecycle);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(StartCompilation);
    }

    private static void StartCompilation(CompilationStartAnalysisContext context)
    {
        INamedTypeSymbol? moduleContract = context.Compilation.GetTypeByMetadataName(
            "TKingEngine.Composition.Modules.IModule");
        if (moduleContract is null)
            return;

        ImmutableArray<INamedTypeSymbol> moduleTypes = FindModuleTypes(context.Compilation, moduleContract);
        if (moduleTypes.IsDefaultOrEmpty)
            return;

        string assemblyName = context.Compilation.AssemblyName ?? string.Empty;

        if (assemblyName == "TKingEngine.Modules")
        {
            context.RegisterSyntaxNodeAction(
                node => AnalyzeModuleReference(node, moduleContract, moduleTypes),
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
                SyntaxKind.DefaultExpression,
                SyntaxKind.Attribute);

            context.RegisterSyntaxNodeAction(
                node => AnalyzeModuleClass(node, moduleContract),
                SyntaxKind.ClassDeclaration);
        }
        else if (assemblyName == "TKingEngine.Root")
        {
            context.RegisterSyntaxNodeAction(
                node => AnalyzeRootModuleReference(node, moduleContract),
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
                SyntaxKind.DefaultExpression,
                SyntaxKind.Attribute);

            context.RegisterSyntaxNodeAction(
                node => AnalyzeRootModuleMemberAccess(node, moduleContract, moduleTypes),
                SyntaxKind.SimpleMemberAccessExpression);

            context.RegisterSyntaxNodeAction(
                node => AnalyzeRootCleanup(node, moduleContract, moduleTypes),
                SyntaxKind.InvocationExpression);
        }
    }

    private static void AnalyzeModuleReference(
        SyntaxNodeAnalysisContext context,
        INamedTypeSymbol moduleContract,
        ImmutableArray<INamedTypeSymbol> moduleTypes)
    {
        INamedTypeSymbol? referencedType = ResolveReferencedType(context);
        if (referencedType is null)
            return;

        INamedTypeSymbol? targetModule = FindOwningModule(referencedType, moduleTypes, moduleContract);
        if (targetModule is null)
            return;

        INamedTypeSymbol? sourceModule = FindSourceModule(context, moduleContract, moduleTypes);
        if (sourceModule is not null && SymbolEqualityComparer.Default.Equals(sourceModule, targetModule))
            return;

        string sourceName = sourceModule?.Name ?? GetSourceNamespace(context);
        context.ReportDiagnostic(Diagnostic.Create(
            CrossModuleReference,
            context.Node.GetLocation(),
            sourceName,
            referencedType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
            targetModule.Name));
    }

    private static void AnalyzeModuleClass(SyntaxNodeAnalysisContext context, INamedTypeSymbol moduleContract)
    {
        var declaration = (ClassDeclarationSyntax)context.Node;
        if (!declaration.Identifier.ValueText.EndsWith("Module", StringComparison.Ordinal))
            return;

        if (context.SemanticModel.GetDeclaredSymbol(declaration) is not INamedTypeSymbol type)
            return;

        string ns = type.ContainingNamespace.ToDisplayString();
        if (!IsModuleNamespace(ns))
            return;

        if (Implements(type, moduleContract))
            return;

        context.ReportDiagnostic(Diagnostic.Create(
            MissingModuleLifecycle,
            declaration.Identifier.GetLocation(),
            type.Name));
    }

    private static void AnalyzeRootModuleReference(
        SyntaxNodeAnalysisContext context,
        INamedTypeSymbol moduleContract)
    {
        INamedTypeSymbol? referencedType = ResolveReferencedType(context);
        if (referencedType is null || !Implements(referencedType, moduleContract))
            return;

        if (IsWithinModuleRegistration(context))
            return;

        context.ReportDiagnostic(Diagnostic.Create(
            RootModuleReference,
            context.Node.GetLocation(),
            referencedType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)));
    }

    private static void AnalyzeRootModuleMemberAccess(
        SyntaxNodeAnalysisContext context,
        INamedTypeSymbol moduleContract,
        ImmutableArray<INamedTypeSymbol> moduleTypes)
    {
        if (IsWithinModuleRegistration(context))
            return;

        var access = (MemberAccessExpressionSyntax)context.Node;
        ITypeSymbol? receiverType = context.SemanticModel.GetTypeInfo(access.Expression).Type;
        if (receiverType is not INamedTypeSymbol namedType ||
            FindOwningModule(namedType, moduleTypes, moduleContract) is null)
            return;

        context.ReportDiagnostic(Diagnostic.Create(
            RootModuleReference,
            access.Name.GetLocation(),
            receiverType!.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)));
    }

    private static void AnalyzeRootCleanup(
        SyntaxNodeAnalysisContext context,
        INamedTypeSymbol moduleContract,
        ImmutableArray<INamedTypeSymbol> moduleTypes)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;
        if (context.SemanticModel.GetSymbolInfo(invocation).Symbol is not IMethodSymbol method)
            return;

        bool cleanupMethod = RootCleanupNames.Contains(method.Name)
            || method.Name.StartsWith("Dispose", StringComparison.Ordinal)
            || method.Name.StartsWith("Release", StringComparison.Ordinal);
        if (!cleanupMethod)
            return;

        ITypeSymbol? receiverType = null;
        if (invocation.Expression is MemberAccessExpressionSyntax memberAccess)
        {
            receiverType = context.SemanticModel.GetTypeInfo(memberAccess.Expression).Type;
            bool ownedReceiver = receiverType is INamedTypeSymbol receiverNamed
                && FindOwningModule(receiverNamed, moduleTypes, moduleContract) is not null;
            bool ownedMethod = FindOwningModule(method.ContainingType, moduleTypes, moduleContract) is not null;
            if (ownedReceiver || ownedMethod)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    RootModuleCleanup,
                    invocation.GetLocation(),
                    method.Name));
            }
        }
    }

    private static INamedTypeSymbol? ResolveReferencedType(SyntaxNodeAnalysisContext context)
    {
        SymbolInfo symbolInfo = context.SemanticModel.GetSymbolInfo(context.Node);
        ISymbol? symbol = symbolInfo.Symbol;
        if (symbol is IAliasSymbol alias)
            symbol = alias.Target;

        if (symbol is INamedTypeSymbol namedType)
            return namedType;

        TypeInfo typeInfo = context.SemanticModel.GetTypeInfo(context.Node);
        return typeInfo.Type as INamedTypeSymbol;
    }

    private static INamedTypeSymbol? FindSourceModule(
        SyntaxNodeAnalysisContext context,
        INamedTypeSymbol moduleContract,
        ImmutableArray<INamedTypeSymbol> moduleTypes)
    {
        for (ISymbol? symbol = context.SemanticModel.GetEnclosingSymbol(context.Node.SpanStart);
             symbol is not null;
             symbol = symbol.ContainingSymbol)
        {
            if (symbol is INamedTypeSymbol type && Implements(type, moduleContract))
                return type;
        }

        string sourceNamespace = GetSourceNamespace(context);
        return moduleTypes
            .Where(module => IsNamespacePrefix(module.ContainingNamespace.ToDisplayString(), sourceNamespace))
            .OrderByDescending(module => NamespaceDepth(module.ContainingNamespace))
            .FirstOrDefault();
    }

    private static INamedTypeSymbol? FindOwningModule(
        INamedTypeSymbol type,
        ImmutableArray<INamedTypeSymbol> moduleTypes,
        INamedTypeSymbol moduleContract)
    {
        if (Implements(type, moduleContract))
            return type;

        string typeNamespace = type.ContainingNamespace.ToDisplayString();
        return moduleTypes
            .Where(module => IsNamespacePrefix(module.ContainingNamespace.ToDisplayString(), typeNamespace))
            .OrderByDescending(module => NamespaceDepth(module.ContainingNamespace))
            .FirstOrDefault();
    }

    private static ImmutableArray<INamedTypeSymbol> FindModuleTypes(
        Compilation compilation,
        INamedTypeSymbol moduleContract)
    {
        var builder = ImmutableArray.CreateBuilder<INamedTypeSymbol>();
        AddModuleTypes(compilation.Assembly.GlobalNamespace, moduleContract, builder);

        foreach (IAssemblySymbol assembly in compilation.SourceModule.ReferencedAssemblySymbols)
        {
            if (assembly.Name == "TKingEngine.Modules")
                AddModuleTypes(assembly.GlobalNamespace, moduleContract, builder);
        }

        return builder.ToImmutable();
    }

    private static void AddModuleTypes(
        INamespaceSymbol ns,
        INamedTypeSymbol moduleContract,
        ImmutableArray<INamedTypeSymbol>.Builder builder)
    {
        foreach (INamedTypeSymbol type in ns.GetTypeMembers())
            if (Implements(type, moduleContract))
                builder.Add(type);

        foreach (INamespaceSymbol child in ns.GetNamespaceMembers())
            AddModuleTypes(child, moduleContract, builder);
    }

    private static bool Implements(INamedTypeSymbol type, INamedTypeSymbol moduleContract)
        => type.AllInterfaces.Any(iface => SymbolEqualityComparer.Default.Equals(iface, moduleContract));

    private static bool IsWithinModuleRegistration(SyntaxNodeAnalysisContext context)
    {
        for (SyntaxNode? node = context.Node; node is not null; node = node.Parent)
        {
            if (node is TypeDeclarationSyntax typeDeclaration &&
                typeDeclaration.Identifier.ValueText == "ModuleRegistration")
                return true;
        }

        return false;
    }

    private static bool IsFromModulesAssembly(ITypeSymbol? type)
        => type?.ContainingAssembly?.Name == "TKingEngine.Modules";

    private static string GetSourceNamespace(SyntaxNodeAnalysisContext context)
    {
        BaseNamespaceDeclarationSyntax? containingNamespace = context.Node.AncestorsAndSelf()
            .OfType<BaseNamespaceDeclarationSyntax>()
            .FirstOrDefault();
        containingNamespace ??= context.Node.SyntaxTree.GetRoot()
            .DescendantNodes()
            .OfType<BaseNamespaceDeclarationSyntax>()
            .FirstOrDefault();
        if (containingNamespace is not null)
            return containingNamespace.Name.ToString();

        ISymbol? symbol = context.SemanticModel.GetEnclosingSymbol(context.Node.SpanStart);
        return symbol?.ContainingNamespace?.ToDisplayString() ?? string.Empty;
    }

    private static bool IsModuleNamespace(string ns)
        => ns.StartsWith("TKingEngine.Modules.", StringComparison.Ordinal)
            || ns.StartsWith("TKingEngine.UI", StringComparison.Ordinal);

    private static bool IsNamespacePrefix(string prefix, string candidate)
        => candidate == prefix || candidate.StartsWith(prefix + ".", StringComparison.Ordinal);

    private static int NamespaceDepth(INamespaceSymbol ns)
    {
        int depth = 0;
        for (INamespaceSymbol? current = ns; current is not null && !current.IsGlobalNamespace; current = current.ContainingNamespace)
            depth++;
        return depth;
    }
}
