using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace TKingEngine.Keeper;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ModuleBoundaryAnalyzer : DiagnosticAnalyzer
{
    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    private const string ModuleContractPolicyMetadataName =
        "TKingEngine.Internal.Composition.ModuleContractPolicyAttribute";
    private const string ModuleContextMetadataName = "TKingEngine.Core.Module.IModuleContext";

    public const string CrossModuleReferenceId   = "TKE001";
    public const string RootModuleReferenceId    = "TKE002";
    public const string RootModuleCleanupId      = "TKE003";
    public const string MissingModuleLifecycleId = "TKE004";
    public const string MissingModuleContractsId = "TKE024";

    private static readonly DiagnosticDescriptor CrossModuleReference = new(
        CrossModuleReferenceId,
        "Peer-module access must use the declared module context",
        "Module '{0}' references module-owned type '{1}' from module '{2}' without an allowed ModuleContext dependency or provider-owned contract",
        "Architecture.ModuleBoundaries",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor RootModuleReference = new(
        RootModuleReferenceId,
        "Root cannot reference module implementations",
        "Root references module implementation '{0}'; module registration belongs to Composition",
        "Architecture.RootBoundary",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor RootModuleCleanup = new(
        RootModuleCleanupId,
        "Root may not dispose module-owned resources",
        "Root calls module-owned cleanup '{0}'; the module must release its own resources",
        "Architecture.ResourceOwnership",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor MissingModuleLifecycle = new(
        MissingModuleLifecycleId,
        "Module class must implement the complete lifecycle contract",
        "Class '{0}' is in a module namespace but does not implement Core.IModule",
        "Architecture.ModuleLifecycle",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor MissingModuleContracts = new(
        MissingModuleContractsId,
        "Every module must have a Contracts directory",
        "Module '{0}' must contain a Contracts directory with at least one C# source file, even when it has no current service dependencies",
        "Architecture.ModuleContracts",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
        );

    private static readonly ImmutableHashSet<string> RootCleanupNames =
        ImmutableHashSet.Create(StringComparer.Ordinal,
            "Dispose",
            "Disposed",
            "DisposeRenderResources",
            "ReleaseResourceBindings"
        );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
        => ImmutableArray.Create(
            CrossModuleReference,
            RootModuleReference,
            RootModuleCleanup,
            MissingModuleLifecycle,
            MissingModuleContracts
            );

    // ════════════════════════════════════════════════════════════════════════════════
    // INITIALIZE
    // ════════════════════════════════════════════════════════════════════════════════
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(StartCompilation);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // START COKMPILATION
    // ════════════════════════════════════════════════════════════════════════════════
    private static void StartCompilation(CompilationStartAnalysisContext context)
    {
        INamedTypeSymbol? moduleContract = context.Compilation.GetTypeByMetadataName(
            "TKingEngine.Core.Module.IModule"
            );
        if (moduleContract is null)
            return;

        ImmutableArray<INamedTypeSymbol> moduleTypes = FindModuleTypes(context.Compilation, moduleContract);
        if (moduleTypes.IsDefaultOrEmpty)
            return;

        string assemblyName = context.Compilation.AssemblyName ?? string.Empty;

        if (assemblyName == "TKingEngine.Modules")
        {
            context.RegisterSyntaxNodeAction(
                node => AnalyzeModuleReference(
                    node,
                    moduleContract,
                    moduleTypes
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
                SyntaxKind.DefaultExpression,
                SyntaxKind.Attribute
                );

            context.RegisterSyntaxNodeAction(
                node => AnalyzeModuleClass(node, moduleContract),
                SyntaxKind.ClassDeclaration
                );

            context.RegisterCompilationEndAction(
                endContext => AnalyzeModuleContracts(endContext, moduleTypes)
                );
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
                SyntaxKind.Attribute
                );

            context.RegisterSyntaxNodeAction(
                node => AnalyzeRootModuleMemberAccess(
                    node,
                    moduleContract,
                    moduleTypes
                    ),
                SyntaxKind.SimpleMemberAccessExpression
                );

            context.RegisterSyntaxNodeAction(
                node => AnalyzeRootCleanup(
                    node,
                    moduleContract,
                    moduleTypes
                    ),
                SyntaxKind.InvocationExpression
                );
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // ANALYZE MODULE REFERENCE
    // ════════════════════════════════════════════════════════════════════════════════
    private static void AnalyzeModuleReference(
        SyntaxNodeAnalysisContext        context,
        INamedTypeSymbol                 moduleContract,
        ImmutableArray<INamedTypeSymbol> moduleTypes
        )
    {
        INamedTypeSymbol? referencedType = ResolveReferencedType(context);
        if (referencedType is null)
            return;

        INamedTypeSymbol? sourceModule = FindSourceModule(
            context,
            moduleContract,
            moduleTypes
            );
        if (sourceModule is not null && TryGetModuleContractPolicy(
            referencedType,
            out string provider,
            out ImmutableArray<string> consumers
            )
        )
        {
            string contractSourceName = GetModuleName(sourceModule);
            if (string.Equals(
                provider,
                contractSourceName,
                StringComparison.Ordinal
                )
                || consumers.Contains(contractSourceName, StringComparer.Ordinal))
                return;

            context.ReportDiagnostic(Diagnostic.Create(
                CrossModuleReference,
                context.Node.GetLocation(),
                contractSourceName,
                referencedType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                provider
                )
            );

            return;
        }

        INamedTypeSymbol? targetModule = FindOwningModule(
            referencedType,
            moduleTypes,
            moduleContract
            );

        if (targetModule is null
            || sourceModule is not null
            && SymbolEqualityComparer.Default.Equals(sourceModule, targetModule))
            return;

        if (sourceModule is not null
            && IsDeclaredModuleContextLookup(
                context,
                sourceModule,
                targetModule
                )
            )
            return;

        string sourceName = sourceModule?.Name ?? GetSourceNamespace(context);
        context.ReportDiagnostic(Diagnostic.Create(
            CrossModuleReference,
            context.Node.GetLocation(),
            sourceName,
            referencedType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
            targetModule.Name
            )
        );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // IS DECLARED MODULE CONTEXT LOOKUP
    // ════════════════════════════════════════════════════════════════════════════════
    private static bool IsDeclaredModuleContextLookup(
        SyntaxNodeAnalysisContext context,
        INamedTypeSymbol          sourceModule,
        INamedTypeSymbol          targetModule
        )
    {
        MethodDeclarationSyntax? methodDeclaration = context.Node.AncestorsAndSelf()
            .OfType<MethodDeclarationSyntax>()
            .FirstOrDefault();

        if (methodDeclaration is null
            || context.SemanticModel.GetDeclaredSymbol(methodDeclaration) is not IMethodSymbol method
            || !method.Parameters.Any(parameter =>
                parameter.Type.ToDisplayString() == ModuleContextMetadataName
            ))
            return false;

        foreach (GenericNameSyntax genericName in methodDeclaration.DescendantNodes().OfType<GenericNameSyntax>())
        {
            if (genericName.Identifier.ValueText is not ("Get" or "TryGet" or "Has")
                || genericName.TypeArgumentList.Arguments.Count != 1
                || context.SemanticModel.GetTypeInfo(genericName.TypeArgumentList.Arguments[0]).Type
                    is not INamedTypeSymbol requestedType
                || !SymbolEqualityComparer.Default.Equals(requestedType, targetModule)
                || genericName.Parent is not MemberAccessExpressionSyntax memberAccess
                || context.SemanticModel.GetTypeInfo(memberAccess.Expression).Type?.ToDisplayString()
                    != ModuleContextMetadataName)
                continue;

            return DeclaresDependency(sourceModule, GetModuleDependencyName(targetModule));
        }

        return false;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // DECLARES DEPENDENCY
    // ════════════════════════════════════════════════════════════════════════════════
    private static bool DeclaresDependency(INamedTypeSymbol module, string dependencyName)
    {
        foreach (SyntaxReference reference in module.DeclaringSyntaxReferences)
        {
            if (reference.GetSyntax() is not TypeDeclarationSyntax declaration)
                continue;

            foreach (PropertyDeclarationSyntax property in declaration.Members.OfType<PropertyDeclarationSyntax>()
                         .Where(static property => property.Identifier.ValueText == "Dependencies"))
            {
                ExpressionSyntax? initializer = property.Initializer?.Value
                    ?? property.ExpressionBody?.Expression;
                if (initializer?.DescendantTokens().Any(token =>
                        token.IsKind(SyntaxKind.StringLiteralToken)
                        && string.Equals(
                            token.ValueText,
                            dependencyName,
                            StringComparison.Ordinal
                            )
                ) == true)
                    return true;
            }
        }

        return false;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TRY GET MODULE CONTEXT POLICY
    // ════════════════════════════════════════════════════════════════════════════════
    private static bool TryGetModuleContractPolicy(
        INamedTypeSymbol           referencedType,
        out string                 provider,
        out ImmutableArray<string> consumers
        )
    {
        provider  = string.Empty;
        consumers = ImmutableArray<string>.Empty;

        if (referencedType.TypeKind != TypeKind.Interface)
            return false;

        AttributeData? policy = referencedType.GetAttributes().FirstOrDefault(attribute =>
            attribute.AttributeClass?.ToDisplayString() == ModuleContractPolicyMetadataName
        );
        if (policy is null || policy.ConstructorArguments.Length < 2)
            return false;

        provider = policy.ConstructorArguments[0].Value as string ?? string.Empty;
        consumers = policy.ConstructorArguments[1].Values
            .Where(static argument => argument.Value is string)
            .Select(static argument => (string)argument.Value!)
            .ToImmutableArray();

        return true;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // GET MODULE NAME
    // ════════════════════════════════════════════════════════════════════════════════
    private static string GetModuleName(INamedTypeSymbol module)
        => module.Name switch
        {
            "UIModule" => "UserInterface",
            "ConfigModule" => "Configuration",
            _ when module.Name.EndsWith("Module", StringComparison.Ordinal)
                => module.Name[..^"Module".Length],
            _ => module.Name
        };

    // ════════════════════════════════════════════════════════════════════════════════
    // GET MODULE DEPENDENCY NAME
    // ════════════════════════════════════════════════════════════════════════════════
    private static string GetModuleDependencyName(INamedTypeSymbol module)
        => module.Name == "UIModule" ? "UI" : GetModuleName(module);

    // ════════════════════════════════════════════════════════════════════════════════
    // ANALYZE MODULE CLASS
    // ════════════════════════════════════════════════════════════════════════════════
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
            type.Name
            )
        );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // ANALYZE MODULE CONTRACTS
    // ════════════════════════════════════════════════════════════════════════════════
    private static void AnalyzeModuleContracts(
        CompilationAnalysisContext       context,
        ImmutableArray<INamedTypeSymbol> moduleTypes
        )
    {
        var visited = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);

        foreach (INamedTypeSymbol module in moduleTypes)
        {
            if (!visited.Add(module)
                || !TryGetModuleDirectory(module, out string? moduleDirectory)
                || HasContractsSource(context.Compilation, moduleDirectory))
                continue;

            Location? location = module.Locations.FirstOrDefault(static candidate => candidate.IsInSource);
            if (location is null)
                continue;

            context.ReportDiagnostic(Diagnostic.Create(
                MissingModuleContracts,
                location,
                GetModuleName(module)
                )
            );
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TRY GET MODULE DIRECTORY
    // ════════════════════════════════════════════════════════════════════════════════
    private static bool TryGetModuleDirectory(INamedTypeSymbol module, out string? moduleDirectory)
    {
        string moduleName = GetModuleName(module);

        foreach (Location location in module.Locations)
        {
            string? filePath = location.SourceTree?.FilePath;
            if (string.IsNullOrWhiteSpace(filePath))
                continue;

            string? directoryPath = Path.GetDirectoryName(filePath);

            while (!string.IsNullOrWhiteSpace(directoryPath))
            {
                string normalizedDirectory = Path.TrimEndingDirectorySeparator(directoryPath);
                string? parentPath = Path.GetDirectoryName(normalizedDirectory);
                string parentName = parentPath is null
                    ? string.Empty
                    : Path.GetFileName(Path.TrimEndingDirectorySeparator(parentPath));

                if (string.Equals(
                    Path.GetFileName(normalizedDirectory),
                    moduleName,
                    StringComparison.OrdinalIgnoreCase
                    )
                    && string.Equals(
                        parentName,
                        "TKingEngine.Modules",
                        StringComparison.OrdinalIgnoreCase
                        )
                    )
                {
                    moduleDirectory = normalizedDirectory;

                    return true;
                }

                directoryPath = parentPath;
            }
        }

        moduleDirectory = null;

        return false;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HAS CONTRACTS SOURCE
    // ════════════════════════════════════════════════════════════════════════════════
    private static bool HasContractsSource(Compilation compilation, string moduleDirectory)
    {
        string contractsDirectory = Path.GetFullPath(Path.Combine(moduleDirectory, "Contracts"))
            + Path.DirectorySeparatorChar;

        foreach (SyntaxTree tree in compilation.SyntaxTrees)
        {
            if (string.IsNullOrWhiteSpace(tree.FilePath))
                continue;

            string sourcePath;
            try
            {
                sourcePath = Path.GetFullPath(tree.FilePath);
            }

            catch (Exception exception) when (exception is ArgumentException
                or NotSupportedException
                or PathTooLongException
                )
            {
                continue;
            }

            if (sourcePath.StartsWith(contractsDirectory, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // ANALYZE ROOT MODULE REFERENCE
    // ════════════════════════════════════════════════════════════════════════════════
    private static void AnalyzeRootModuleReference(
        SyntaxNodeAnalysisContext context,
        INamedTypeSymbol          moduleContract
        )
    {
        INamedTypeSymbol? referencedType = ResolveReferencedType(context);
        if (referencedType is null || !Implements(referencedType, moduleContract))
            return;

        context.ReportDiagnostic(Diagnostic.Create(
            RootModuleReference,
            context.Node.GetLocation(),
            referencedType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)
            )
        );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // ANALYZE ROOT MODULE MEMBER ACCESS
    // ════════════════════════════════════════════════════════════════════════════════
    private static void AnalyzeRootModuleMemberAccess(
        SyntaxNodeAnalysisContext        context,
        INamedTypeSymbol                 moduleContract,
        ImmutableArray<INamedTypeSymbol> moduleTypes
        )
    {
        var access = (MemberAccessExpressionSyntax)context.Node;

        ITypeSymbol? receiverType = context.SemanticModel.GetTypeInfo(access.Expression).Type;
        if (receiverType is not INamedTypeSymbol namedType ||
            FindOwningModule(
                namedType,
                moduleTypes,
                moduleContract
                ) is null
            )
            return;

        context.ReportDiagnostic(Diagnostic.Create(
            RootModuleReference,
            access.Name.GetLocation(),
            receiverType!.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)
            )
        );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // ANALYZE ROOT CLEANUP
    // ════════════════════════════════════════════════════════════════════════════════
    private static void AnalyzeRootCleanup(
        SyntaxNodeAnalysisContext        context,
        INamedTypeSymbol                 moduleContract,
        ImmutableArray<INamedTypeSymbol> moduleTypes
        )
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
                && FindOwningModule(
                    receiverNamed,
                    moduleTypes,
                    moduleContract
                    ) is not null;

            bool ownedMethod = FindOwningModule(
                method.ContainingType,
                moduleTypes,
                moduleContract
                ) is not null;

            if (ownedReceiver || ownedMethod)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    RootModuleCleanup,
                    invocation.GetLocation(),
                    method.Name
                    )
                );
            }
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // RESOLVE REFERENCED TYPE
    // ════════════════════════════════════════════════════════════════════════════════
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

    // ════════════════════════════════════════════════════════════════════════════════
    // FIND SOURCE MODULE
    // ════════════════════════════════════════════════════════════════════════════════
    private static INamedTypeSymbol? FindSourceModule(
        SyntaxNodeAnalysisContext        context,
        INamedTypeSymbol                 moduleContract,
        ImmutableArray<INamedTypeSymbol> moduleTypes
        )
    {
        for (ISymbol? symbol = context.SemanticModel.GetEnclosingSymbol(context.Node.SpanStart);
             symbol is not null;
             symbol = symbol.ContainingSymbol
             )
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

    // ════════════════════════════════════════════════════════════════════════════════
    // FIND OWNING MODULE
    // ════════════════════════════════════════════════════════════════════════════════
    private static INamedTypeSymbol? FindOwningModule(
        INamedTypeSymbol                 type,
        ImmutableArray<INamedTypeSymbol> moduleTypes,
        INamedTypeSymbol                 moduleContract
        )
    {
        if (Implements(type, moduleContract))
            return type;

        string typeNamespace = type.ContainingNamespace.ToDisplayString();

        return moduleTypes
            .Where(module => IsNamespacePrefix(module.ContainingNamespace.ToDisplayString(), typeNamespace))
            .OrderByDescending(module => NamespaceDepth(module.ContainingNamespace))
            .FirstOrDefault();
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // FIND MODULE TYPES
    // ════════════════════════════════════════════════════════════════════════════════
    private static ImmutableArray<INamedTypeSymbol> FindModuleTypes(
        Compilation      compilation,
        INamedTypeSymbol moduleContract
        )
    {
        var builder = ImmutableArray.CreateBuilder<INamedTypeSymbol>();

        AddModuleTypes(
            compilation.Assembly.GlobalNamespace,
            moduleContract,
            builder
            );

        foreach (IAssemblySymbol assembly in compilation.SourceModule.ReferencedAssemblySymbols)
        {
            if (assembly.Name == "TKingEngine.Modules")
                AddModuleTypes(
                    assembly.GlobalNamespace,
                    moduleContract,
                    builder
                    );
        }

        return builder.ToImmutable();
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // ADD MODULE TYPES
    // ════════════════════════════════════════════════════════════════════════════════
    private static void AddModuleTypes(
        INamespaceSymbol                         ns,
        INamedTypeSymbol                         moduleContract,
        ImmutableArray<INamedTypeSymbol>.Builder builder
        )
    {
        foreach (INamedTypeSymbol type in ns.GetTypeMembers())
            if (Implements(type, moduleContract))
                builder.Add(type);

        foreach (INamespaceSymbol child in ns.GetNamespaceMembers())
            AddModuleTypes(
                child,
                moduleContract,
                builder
                );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // IMPLEMENTS
    // ════════════════════════════════════════════════════════════════════════════════
    private static bool Implements(INamedTypeSymbol type, INamedTypeSymbol moduleContract)
        => type.AllInterfaces.Any(iface => SymbolEqualityComparer.Default.Equals(iface, moduleContract));

    // ════════════════════════════════════════════════════════════════════════════════
    // IS FROM MODULES ASSEMBLY
    // ════════════════════════════════════════════════════════════════════════════════
    private static bool IsFromModulesAssembly(ITypeSymbol? type)
        => type?.ContainingAssembly?.Name == "TKingEngine.Modules";

    // ════════════════════════════════════════════════════════════════════════════════
    // GET SOURCE NAMESPACE
    // ════════════════════════════════════════════════════════════════════════════════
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

    // ════════════════════════════════════════════════════════════════════════════════
    // IS MODULE NAMESPACE
    // ════════════════════════════════════════════════════════════════════════════════
    private static bool IsModuleNamespace(string ns)
        => ns.StartsWith("TKingEngine.Modules.", StringComparison.Ordinal);

    // ════════════════════════════════════════════════════════════════════════════════
    // IS NAMESPACE PREFIX
    // ════════════════════════════════════════════════════════════════════════════════
    private static bool IsNamespacePrefix(string prefix, string candidate)
        => candidate == prefix || candidate.StartsWith(prefix + ".", StringComparison.Ordinal);

    // ════════════════════════════════════════════════════════════════════════════════
    // NAMESPACE DEPTH
    // ════════════════════════════════════════════════════════════════════════════════
    private static int NamespaceDepth(INamespaceSymbol ns)
    {
        int depth = 0;

        for (INamespaceSymbol? current = ns; current is not null && !current.IsGlobalNamespace; current = current.ContainingNamespace)
            depth++;

        return depth;
    }
}
