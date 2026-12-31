using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace TKingEngine.Keeper;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ArchitectureBoundaryAnalyzer : DiagnosticAnalyzer
{
    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public const string FacadeOwnershipId        = "TKE005";
    public const string PublicApiLeakId          = "TKE006";
    public const string ServiceContractId        = "TKE007";
    public const string WorkerSchedulingId       = "TKE010";
    public const string FacadeBoundaryId         = "TKE013";
    public const string GameBoundaryId           = "TKE014";
    public const string BackendLeakId            = "TKE015";
    public const string ForeignResourceCleanupId = "TKE018";

    private const string ModuleContractMetadataName = "TKingEngine.Core.Module.IModule";
    private const string ServiceContextMetadataName = "TKingEngine.Core.Services.IServiceContext";
    private const string ModuleContextMetadataName  = "TKingEngine.Core.Module.IModuleContext";
    private const string ContractPolicyMetadataName = "TKingEngine.Internal.Composition.ModuleContractPolicyAttribute";
    private const string OwnedResourceMetadataName  = "TKingEngine.Internal.Composition.EngineOwnedResourceAttribute";

    private static readonly DiagnosticDescriptor FacadeOwnership = new(
        FacadeOwnershipId,
        "Game-facing facade cannot dispose its module manager",
        "API facade '{0}' implements '{1}'; module lifetime must remain owned by its module",
        "Architecture.ResourceOwnership",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor PublicApiLeak = new(
        PublicApiLeakId,
        "Public API cannot expose implementation or backend types",
        "Public API member '{0}' exposes non-API type '{1}'",
        "Architecture.PublicApi",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor ServiceContractViolation = new(
        ServiceContractId,
        "Contract access uses the wrong context or policy",
        "Module '{0}' cannot resolve contract '{1}' through this context: {2}",
        "Architecture.ContractContexts",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor WorkerScheduling = new(
        WorkerSchedulingId,
        "Module background work must use the engine worker contract",
        "Module code must submit background work through IEngineWorkerPool instead of '{0}'",
        "Architecture.Threading",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor FacadeBoundary = new(
        FacadeBoundaryId,
        "Module API contracts must be implemented by a facade",
        "Type '{0}' implements public API contract '{1}' outside a Facade namespace",
        "Architecture.ModuleFacadeBoundary",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor GameBoundary = new(
        GameBoundaryId,
        "Games may consume only TKingEngine.API and the Root entry point",
        "Game code references forbidden engine type or assembly '{0}' from '{1}'",
        "Architecture.GameBoundary",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor BackendLeak = new(
        BackendLeakId,
        "Technology-specific types cannot leave Infrastructure",
        "Technology-specific type '{0}' is referenced outside TKingEngine.Infrastructure",
        "Architecture.BackendIsolation",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor ForeignResourceCleanup = new(
        ForeignResourceCleanupId,
        "A module cannot dispose a resource owned by another module",
        "Module '{0}' calls '{1}' on a resource owned by '{2}'; only the owning module may release it",
        "Architecture.ResourceOwnership",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
        );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
        => ImmutableArray.Create(
            FacadeOwnership,
            PublicApiLeak,
            ServiceContractViolation,
            WorkerScheduling,
            FacadeBoundary,
            GameBoundary,
            BackendLeak,
            ForeignResourceCleanup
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
    // START COMPILATION
    // ════════════════════════════════════════════════════════════════════════════════
    private static void StartCompilation(CompilationStartAnalysisContext context)
    {
        string assemblyName = context.Compilation.AssemblyName ?? string.Empty;

        INamedTypeSymbol? moduleContract = context.Compilation.GetTypeByMetadataName(ModuleContractMetadataName);

        if (assemblyName == "TKingEngine.API")
        {
            context.RegisterSymbolAction(AnalyzePublicApiSymbol,
                SymbolKind.NamedType, SymbolKind.Method, SymbolKind.Property,
                SymbolKind.Field, SymbolKind.Event
            );
        }

        if (assemblyName == "TKingEngine.Modules" && moduleContract is not null)
        {
            ImmutableArray<INamedTypeSymbol> moduleTypes
                = FindModuleTypes(context.Compilation, moduleContract);

            context.RegisterSyntaxNodeAction(
                AnalyzeModuleType,
                SyntaxKind.ClassDeclaration,
                SyntaxKind.RecordDeclaration,
                SyntaxKind.StructDeclaration
                );

            context.RegisterSyntaxNodeAction(
                node => AnalyzeServiceAccess(
                    node,
                    moduleContract,
                    moduleTypes
                    ),
                SyntaxKind.InvocationExpression
                );

            context.RegisterSyntaxNodeAction(
                node => AnalyzeForeignDisposal(
                    node,
                    moduleContract,
                    moduleTypes
                    ),
                SyntaxKind.InvocationExpression
                );

            context.RegisterSyntaxNodeAction(AnalyzeWorkerScheduling,
                SyntaxKind.InvocationExpression,
                SyntaxKind.ObjectCreationExpression,
                SyntaxKind.ImplicitObjectCreationExpression
            );
        }

        else if ((assemblyName == "TKingEngine.Root" || assemblyName == "TKingEngine.Composition")
            && moduleContract is not null
            )
        {
            ImmutableArray<INamedTypeSymbol> moduleTypes = FindModuleTypes(context.Compilation, moduleContract);
            context.RegisterSyntaxNodeAction(
                node => AnalyzeServiceRegistration(
                    node,
                    moduleContract,
                    moduleTypes
                    ),
                SyntaxKind.InvocationExpression
                );
        }

        if (assemblyName
            is "TKingEngine.API"
            or "TKingEngine.Composition"
            or "TKingEngine.Core"
            or "TKingEngine.Neutral"
            or "TKingEngine.Modules"
            or "TKingEngine.Root"
        )
        {
            context.RegisterSyntaxNodeAction(node => AnalyzeBackendType(node),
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

        else if (!assemblyName.StartsWith("TKingEngine.", StringComparison.Ordinal))
        {
            context.RegisterSyntaxNodeAction(AnalyzeGameReference,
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

            context.RegisterSyntaxNodeAction(
                node => AnalyzeBackendType(node, gameConsumer: true),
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

            context.RegisterCompilationEndAction(AnalyzeGameReferences);
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // ANALYZE MODULE TYPE
    // ════════════════════════════════════════════════════════════════════════════════
    private static void AnalyzeModuleType(SyntaxNodeAnalysisContext context)
    {
        if (context.SemanticModel.GetDeclaredSymbol(context.Node) is not INamedTypeSymbol type)
            return;

        string namespaceName = type.ContainingNamespace.ToDisplayString();
        if (!IsModuleNamespace(namespaceName))
            return;

        bool implementsGameContract = type.AllInterfaces.Any(static iface =>
            iface.ContainingAssembly.Name
            == "TKingEngine.API"
            && iface.TypeKind
            == TypeKind.Interface
        );

        if (implementsGameContract && !IsFacadeNamespace(namespaceName))
        {
            INamedTypeSymbol apiContract = type.AllInterfaces.First(static iface =>
                iface.ContainingAssembly.Name == "TKingEngine.API" && iface.TypeKind == TypeKind.Interface
            );
            context.ReportDiagnostic(Diagnostic.Create(
                FacadeBoundary,
                type.Locations.FirstOrDefault(),
                type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                apiContract.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)
                )
            );
        }

        INamedTypeSymbol? gameInterface = type.AllInterfaces.FirstOrDefault(static iface
            => iface.ContainingAssembly.Name
            == "TKingEngine.API"
        );
        if (gameInterface is null)
            return;

        if (!IsFacadeNamespace(namespaceName))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                FacadeBoundary,
                type.Locations.FirstOrDefault(),
                type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                gameInterface.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)
                )
            );

            return;
        }

        bool disposable = type.AllInterfaces.Any(static iface
            => iface.SpecialType
            == SpecialType.System_IDisposable
            || iface.ToDisplayString()
            == "System.IAsyncDisposable"
        );
        if (disposable && !HasAttribute(type, OwnedResourceMetadataName))
            context.ReportDiagnostic(Diagnostic.Create(
                FacadeOwnership,
                type.Locations.FirstOrDefault(),
                type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                gameInterface.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)
                )
            );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // ANALYZE PUBLIC API SYMBOL
    // ════════════════════════════════════════════════════════════════════════════════
    private static void AnalyzePublicApiSymbol(SymbolAnalysisContext context)
    {
        ISymbol symbol = context.Symbol;
        if (!IsExternallyVisible(symbol))
            return;

        foreach (ITypeSymbol type in GetSignatureTypes(symbol).Concat(GetAttributeTypes(symbol)))
        {
            if (IsAllowedPublicApiType(type))
                continue;

            context.ReportDiagnostic(Diagnostic.Create(
                PublicApiLeak,
                symbol.Locations.FirstOrDefault(),
                symbol.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat),
                type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)
                )
            );
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // GET ATTRIBUTE TYPES
    // ════════════════════════════════════════════════════════════════════════════════
    private static IEnumerable<ITypeSymbol> GetAttributeTypes(ISymbol symbol)
    {
        foreach (AttributeData attribute in symbol.GetAttributes())
        {
            if (attribute.AttributeClass is not null)
                yield return attribute.AttributeClass;

            foreach (TypedConstant argument in attribute.ConstructorArguments)
                foreach (ITypeSymbol type in GetTypedConstantTypes(argument))
                    yield return type;

            foreach (KeyValuePair<string, TypedConstant> argument in attribute.NamedArguments)
                foreach (ITypeSymbol type in GetTypedConstantTypes(argument.Value))
                    yield return type;
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // GET TYPED CONSTANT TYPES
    // ════════════════════════════════════════════════════════════════════════════════
    private static IEnumerable<ITypeSymbol> GetTypedConstantTypes(TypedConstant value)
    {
        if (value.Kind == TypedConstantKind.Type && value.Value is ITypeSymbol type)
            yield return type;

        else if (value.Kind == TypedConstantKind.Array)
                foreach (TypedConstant element in value.Values)
                    foreach (ITypeSymbol elementType in GetTypedConstantTypes(element))
                        yield return elementType;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // GET SIGNATURE TYPES
    // ════════════════════════════════════════════════════════════════════════════════
    private static IEnumerable<ITypeSymbol> GetSignatureTypes(ISymbol symbol)
    {
        switch (symbol)
        {
            case INamedTypeSymbol named:
                if (named.BaseType is not null)
                    yield return named.BaseType;

                foreach (INamedTypeSymbol iface in named.Interfaces)
                    yield return iface;

                if (named.TypeKind == TypeKind.Delegate && named.DelegateInvokeMethod is { } invoke)
                {
                    yield return invoke.ReturnType;
                    foreach (IParameterSymbol parameter in invoke.Parameters)
                        yield return parameter.Type;
                }

                foreach (ITypeParameterSymbol parameter in named.TypeParameters)
                    foreach (ITypeSymbol constraint in parameter.ConstraintTypes)
                        yield return constraint;

                break;

            case IMethodSymbol method:
                yield return method.ReturnType;

                foreach (IParameterSymbol parameter in method.Parameters)
                    yield return parameter.Type;

                foreach (ITypeParameterSymbol parameter in method.TypeParameters)
                    foreach (ITypeSymbol constraint in parameter.ConstraintTypes)
                        yield return constraint;

                break;

            case IPropertySymbol property:
                yield return property.Type;

                foreach (IParameterSymbol parameter in property.Parameters)
                    yield return parameter.Type;

                break;

            case IFieldSymbol field:
                yield return field.Type;

                break;

            case IEventSymbol @event:
                yield return @event.Type;

                break;
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // IS ALLOW PUBLIC API TYPE
    // ════════════════════════════════════════════════════════════════════════════════
    private static bool IsAllowedPublicApiType(ITypeSymbol type)
    {
        if (type is ITypeParameterSymbol parameter)
            return parameter.ConstraintTypes.All(IsAllowedPublicApiType);

        if (type is IArrayTypeSymbol array)
            return IsAllowedPublicApiType(array.ElementType);

        if (type is IPointerTypeSymbol pointer)
            return IsAllowedPublicApiType(pointer.PointedAtType);

        if (type is not INamedTypeSymbol named)
            return true;

        if (named.TypeKind == TypeKind.Error || named.ContainingAssembly is null)
            return true;

        if (named.ContainingAssembly.Name is "TKingEngine.API" or "TKingEngine.Mathematics")
            return named.TypeArguments.All(IsAllowedPublicApiType);

        string ns = named.ContainingNamespace.ToDisplayString();
        string assembly = named.ContainingAssembly.Name;

        if (ns
            == "System"
            || ns.StartsWith("System.", StringComparison.Ordinal)
            || assembly is "System.Private.CoreLib" or "mscorlib" or "netstandard")

            return named.TypeArguments.All(IsAllowedPublicApiType);

        return false;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // IS EXTERNALLY VISIBLE
    // ════════════════════════════════════════════════════════════════════════════════
    private static bool IsExternallyVisible(ISymbol symbol)
    {
        if (symbol.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal))
            return false;

        for (ISymbol? containing = symbol.ContainingSymbol; containing is INamedTypeSymbol type; containing = containing.ContainingSymbol)
            if (type.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal))
                return false;

        return true;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // ANALYSE SERVICE ACCESS
    // ════════════════════════════════════════════════════════════════════════════════
    private static void AnalyzeServiceAccess(
        SyntaxNodeAnalysisContext        context,
        INamedTypeSymbol                 moduleContract,
        ImmutableArray<INamedTypeSymbol> moduleTypes
        )
    {
        if (context.SemanticModel.GetSymbolInfo(context.Node).Symbol is not IMethodSymbol method
            || !IsServiceOrModuleContractLookup(method)
            || method.TypeArguments.Length != 1)
            return;

        INamedTypeSymbol? currentModule = FindSourceModule(
            context,
            moduleContract,
            moduleTypes
            );
        if (currentModule is null)
            return;

        string moduleName = GetModuleName(currentModule);
        if (method.ContainingType.ToDisplayString() == ServiceContextMetadataName
            && IsModuleConfigureMethod(context, currentModule))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                ServiceContractViolation,
                context.Node.GetLocation(),
                moduleName,
                method.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                "IServiceContext is available only during Wire; Configure has no service context"
                )
            );

            return;
        }

        ImmutableArray<INamedTypeSymbol> contracts = FindPolicyContractTypes(method.TypeArguments[0]);
        if (contracts.IsDefaultOrEmpty)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                ServiceContractViolation,
                context.Node.GetLocation(),
                moduleName,
                method.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                "the contract has no provider/consumer policy"
                )
            );

            return;
        }

        foreach (INamedTypeSymbol contract in contracts)
        {
            AttributeData? policy = GetAttribute(contract, ContractPolicyMetadataName);
            if (policy is null || policy.ConstructorArguments.Length < 2)
                continue;

            string provider            = policy.ConstructorArguments[0].Value as string ?? "<unknown>";
            bool   moduleContextLookup = method.ContainingType.ToDisplayString() == ModuleContextMetadataName;

            if (moduleContextLookup && provider == "Engine")
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    ServiceContractViolation,
                    context.Node.GetLocation(),
                    moduleName,
                    contract.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                    "engine/backend contracts must be resolved through IServiceContext"
                    )
                );

                continue;
            }

            if (!moduleContextLookup && provider != "Engine")
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    ServiceContractViolation,
                    context.Node.GetLocation(),
                    moduleName,
                    contract.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                    "module-owned contracts must be resolved through IModuleContext"
                    )
                );

                continue;
            }

            ImmutableArray<string> consumers = policy.ConstructorArguments[1].Values
                .Where(static value  => value.Value is string)
                .Select(static value => (string)value.Value!)
                .ToImmutableArray();

            if (consumers.Contains(moduleName, StringComparer.Ordinal))
                continue;

            context.ReportDiagnostic(Diagnostic.Create(
                ServiceContractViolation,
                context.Node.GetLocation(),
                moduleName,
                contract.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                $"provider '{provider}' does not declare this module as a consumer"
                )
            );
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // IS SERVICE OR MODULE CONTRACT LOOKUP
    // ════════════════════════════════════════════════════════════════════════════════
    private static bool IsServiceOrModuleContractLookup(IMethodSymbol method)
    {
        string declaringType = method.ContainingType.ToDisplayString();

        return declaringType
            == ServiceContextMetadataName
            && method.Name is "Get" or "TryGet" or "Has"
            || declaringType
            == ModuleContextMetadataName
            && method.Name is "GetContract" or "TryGetContract" or "GetContracts";
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // IS MODULE CONFIGURE METHOD
    // ════════════════════════════════════════════════════════════════════════════════
    private static bool IsModuleConfigureMethod(
        SyntaxNodeAnalysisContext context,
        INamedTypeSymbol          module
        )
    {
        MethodDeclarationSyntax? declaration = context.Node.AncestorsAndSelf()
            .OfType<MethodDeclarationSyntax>()
            .FirstOrDefault(static candidate => candidate.Identifier.ValueText == "Configure");

        return declaration is not null
            && context.SemanticModel.GetDeclaredSymbol(declaration) is IMethodSymbol method
            && SymbolEqualityComparer.Default.Equals(method.ContainingType, module);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // ANALYZE SERVICE REGISTRATION
    // ════════════════════════════════════════════════════════════════════════════════
    private static void AnalyzeServiceRegistration(
        SyntaxNodeAnalysisContext        context,
        INamedTypeSymbol                 moduleContract,
        ImmutableArray<INamedTypeSymbol> moduleTypes
        )
    {
        if (context.SemanticModel.GetSymbolInfo(context.Node).Symbol is not IMethodSymbol method
            || method.Name != "Register"
            || method.TypeArguments.Length != 1
            || context.Node is not InvocationExpressionSyntax invocation
            || invocation.ArgumentList.Arguments.Count == 0)
            return;

        ITypeSymbol serviceType = method.TypeArguments[0];
        if (serviceType is INamedTypeSymbol aggregate && aggregate.IsGenericType
            && aggregate.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.IReadOnlyList<T>"
            && FindPolicyContractTypes(serviceType).Length > 0)
            return;

        ImmutableArray<INamedTypeSymbol> contracts = FindPolicyContractTypes(serviceType);
        if (contracts.IsDefaultOrEmpty)
            return;

        ITypeSymbol? instanceType = context.SemanticModel.GetTypeInfo(
            invocation.ArgumentList.Arguments[^1].Expression
            ).Type;

        if (instanceType is not INamedTypeSymbol instanceNamed)
            return;

        INamedTypeSymbol? providerModule = FindOwningModule(
            instanceNamed,
            moduleTypes,
            moduleContract
            );
        string            actualProvider = providerModule is null ? "Engine" : GetModuleName(providerModule);

        foreach (INamedTypeSymbol contract in contracts)
        {
            AttributeData? policy = GetAttribute(contract, ContractPolicyMetadataName);
            if (policy?.ConstructorArguments.FirstOrDefault().Value is not string expectedProvider)
                continue;

            if (!string.Equals(
                expectedProvider,
                "Engine",
                StringComparison.Ordinal
                ))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    ServiceContractViolation,
                    context.Node.GetLocation(),
                    "Service registration",
                    contract.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                    "module-owned contracts belong in ModuleRegistry/IModuleContext, not IServiceRegistry/IServiceContext"
                    )
                );

                continue;
            }

            if (string.Equals(
                expectedProvider,
                actualProvider,
                StringComparison.Ordinal
                )
            )

                continue;

            context.ReportDiagnostic(Diagnostic.Create(
                ServiceContractViolation,
                context.Node.GetLocation(),
                "Root registration",
                contract.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                $"declared provider is '{expectedProvider}', but the registered instance belongs to '{actualProvider}'"
                )
            );
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // ANALYZE FOREIGN DISPOSAL
    // ════════════════════════════════════════════════════════════════════════════════

    private static void AnalyzeForeignDisposal(
        SyntaxNodeAnalysisContext        context,
        INamedTypeSymbol                 moduleContract,
        ImmutableArray<INamedTypeSymbol> moduleTypes
        )
    {
        var invocation = (InvocationExpressionSyntax)context.Node;
        if (context.SemanticModel.GetSymbolInfo(invocation).Symbol is not IMethodSymbol method
            || (method.Name is not ("Dispose" or "DisposeAsync")
                && !method.Name.StartsWith("Release", StringComparison.Ordinal)
                )
            )

            return;

        INamedTypeSymbol? sourceModule = FindSourceModule(
            context,
            moduleContract,
            moduleTypes
            );
        if (sourceModule is null)
            return;

        string consumer = GetModuleName(sourceModule);

        foreach (InvocationExpressionSyntax serviceLookup in invocation.Expression
                     .DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>()
                 )
        {
            if (context.SemanticModel.GetSymbolInfo(serviceLookup).Symbol is not IMethodSymbol lookup
            || lookup.ContainingType.ToDisplayString() is not (ServiceContextMetadataName or ModuleContextMetadataName)
            || lookup.Name is not ("Get" or "GetContract" or "GetContracts")
                || lookup.TypeArguments.Length != 1)
                continue;

            if (lookup.ContainingType.ToDisplayString() == ModuleContextMetadataName
                && lookup.Name == "Get"
                && lookup.TypeArguments[0] is INamedTypeSymbol peerModule
                && peerModule.AllInterfaces.Any(iface =>
                    iface.ToDisplayString() == ModuleContractMetadataName
                )
                )
            {
                string moduleProvider = GetModuleName(peerModule);
                if (moduleProvider != consumer)
                    context.ReportDiagnostic(Diagnostic.Create(
                        ForeignResourceCleanup,
                        invocation.GetLocation(),
                        consumer,
                        method.Name,
                        moduleProvider
                        )
                    );
                continue;
            }

            foreach (INamedTypeSymbol serviceContract in FindPolicyContractTypes(lookup.TypeArguments[0]))
            {
                AttributeData? policy = GetAttribute(serviceContract, ContractPolicyMetadataName);
                if (policy?.ConstructorArguments.FirstOrDefault().Value is not string provider
                    || provider is "Composition" || provider == consumer)
                    continue;

                context.ReportDiagnostic(Diagnostic.Create(
                    ForeignResourceCleanup,
                    invocation.GetLocation(),
                    consumer,
                    method.Name,
                    provider
                    )
                );
            }
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // FIND POLICY CONTRACT TYPES
    // ════════════════════════════════════════════════════════════════════════════════
    private static ImmutableArray<INamedTypeSymbol> FindPolicyContractTypes(ITypeSymbol type)
    {
        var builder = ImmutableArray.CreateBuilder<INamedTypeSymbol>();

        VisitServiceType(type, builder);

        return builder.ToImmutable();
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // VISIT SERVICE TYPE
    // ════════════════════════════════════════════════════════════════════════════════
    private static void VisitServiceType(ITypeSymbol type, ImmutableArray<INamedTypeSymbol>.Builder builder)
    {
        if (type is not INamedTypeSymbol named)
            return;

        if (GetAttribute(named, ContractPolicyMetadataName) is not null)
        {
            builder.Add(named);

            return;
        }

        foreach (ITypeSymbol argument in named.TypeArguments)
            VisitServiceType(argument, builder);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // ANALYZE WORKER SCHEDULING
    // ════════════════════════════════════════════════════════════════════════════════
    private static void AnalyzeWorkerScheduling(SyntaxNodeAnalysisContext context)
    {
        IMethodSymbol? method    = null;
        string?        operation = null;

        if (context.Node is InvocationExpressionSyntax invocation
            && context.SemanticModel.GetSymbolInfo(invocation).Symbol is IMethodSymbol called
            )
        {
            method = called;

            if ((called.ContainingType.ToDisplayString() is "System.Threading.Tasks.Task"
                    or "System.Threading.Tasks.TaskFactory"
                    && called.Name is "Run" or "StartNew")
                || (called.ContainingType.ToDisplayString() == "System.Threading.ThreadPool"
                    && called.Name.StartsWith("Queue", StringComparison.Ordinal)))
                operation = called.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
        }

        else if (context.Node is ObjectCreationExpressionSyntax
            or ImplicitObjectCreationExpressionSyntax
                 && context.SemanticModel.GetTypeInfo(context.Node).Type?.ToDisplayString()
                 == "System.Threading.Thread")
        {
            operation = "new Thread(...)";
        }

        if (operation is null)
            return;

        context.ReportDiagnostic(Diagnostic.Create(
            WorkerScheduling,
            context.Node.GetLocation(),
            operation
            )
        );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // ANALYZE GAME REFERENCE
    // ════════════════════════════════════════════════════════════════════════════════
    private static void AnalyzeGameReference(SyntaxNodeAnalysisContext context)
    {
        INamedTypeSymbol? referenced = ResolveReferencedType(context);
        if (referenced is null)
            return;

        string assembly = referenced.ContainingAssembly.Name;
        if (!assembly.StartsWith("TKingEngine.", StringComparison.Ordinal)
            || assembly is "TKingEngine.API" or "TKingEngine.Mathematics")
            return;

        if (assembly == "TKingEngine.Root"
            && referenced.ToDisplayString() == "TKingEngine.Root.EngineIgniter")
            return;

        context.ReportDiagnostic(Diagnostic.Create(
            GameBoundary,
            context.Node.GetLocation(),
            referenced.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
            assembly
            )
        );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // ANALYZE GAME REFERENCES
    // ════════════════════════════════════════════════════════════════════════════════
    private static void AnalyzeGameReferences(CompilationAnalysisContext context)
    {
        foreach (AssemblyIdentity reference in context.Compilation.ReferencedAssemblyNames)
        {
            string name = reference.Name;
            if (!name.StartsWith("TKingEngine.", StringComparison.Ordinal)
                || name is "TKingEngine.API" or "TKingEngine.Mathematics" or "TKingEngine.Root")
                continue;

            context.ReportDiagnostic(Diagnostic.Create(
                GameBoundary,
                Location.None,
                name,
                "compile-time ProjectReference"
                )
            );
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // ANALYZE BACKEND TYPE
    // ════════════════════════════════════════════════════════════════════════════════
    private static void AnalyzeBackendType(SyntaxNodeAnalysisContext context, bool gameConsumer = false)
    {
        INamedTypeSymbol? referenced = ResolveReferencedType(context);
        if (referenced is null || referenced.TypeKind == TypeKind.Error
            || referenced.ContainingAssembly is not { } containingAssembly)
            return;

        string namespaceName      = referenced.ContainingNamespace.ToDisplayString();
        string referencedAssembly = containingAssembly.Name;

        bool frameworkAssembly    = referencedAssembly is "mscorlib" or "netstandard" or "System"
            || referencedAssembly.StartsWith("System.", StringComparison.Ordinal);

        bool engineAssembly       = referencedAssembly.StartsWith("TKingEngine.", StringComparison.Ordinal);

        bool forbiddenTechnology  = namespaceName.StartsWith("Silk.NET.", StringComparison.Ordinal)
            || namespaceName.StartsWith("Vulkan.", StringComparison.Ordinal)
            || namespaceName.StartsWith("System.Drawing.", StringComparison.Ordinal)
            || namespaceName.StartsWith("System.Windows.", StringComparison.Ordinal)
            || namespaceName.StartsWith("Windows.", StringComparison.Ordinal)
            || namespaceName.Contains(".Integration.", StringComparison.Ordinal)
            || (!gameConsumer && !frameworkAssembly && !engineAssembly);
        if (!forbiddenTechnology)
            return;

        context.ReportDiagnostic(Diagnostic.Create(
            BackendLeak,
            context.Node.GetLocation(),
            referenced.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)
            )
        );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // RESOLVE REFERENCED TYPE
    // ════════════════════════════════════════════════════════════════════════════════
    private static INamedTypeSymbol? ResolveReferencedType(SyntaxNodeAnalysisContext context)
    {
        ISymbol? symbol = context.SemanticModel.GetSymbolInfo(context.Node).Symbol;
        if (symbol is IAliasSymbol alias)
            symbol = alias.Target;

        if (symbol is INamedTypeSymbol { TypeKind: not TypeKind.Error } named)
            return named;

        return context.SemanticModel.GetTypeInfo(context.Node).Type is INamedTypeSymbol { TypeKind: not TypeKind.Error } type
            ? type
            : null;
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
            if (assembly.Name == "TKingEngine.Modules")
                AddModuleTypes(
                    assembly.GlobalNamespace,
                    moduleContract,
                    builder
                    );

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
             symbol = symbol.ContainingSymbol)
            if (symbol is INamedTypeSymbol type && Implements(type, moduleContract))
                return type;

        string sourceNamespace = context.SemanticModel.GetEnclosingSymbol(context.Node.SpanStart)?
            .ContainingNamespace.ToDisplayString() ?? string.Empty;

        return moduleTypes
            .Where(type => IsNamespacePrefix(type.ContainingNamespace.ToDisplayString(), sourceNamespace))
            .OrderByDescending(type => type.ContainingNamespace.ToDisplayString().Length)
            .FirstOrDefault();
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // GET MODULE NAME
    // ════════════════════════════════════════════════════════════════════════════════
    private static string GetModuleName(INamedTypeSymbol type)
        => type.Name switch
        {
            "UIModule" => "UserInterface",
            "ConfigModule" => "Configuration",
            _ when type.Name.EndsWith("Module", StringComparison.Ordinal)
              => type.Name[..^"Module".Length],
            _ => type.Name
        };

    // ════════════════════════════════════════════════════════════════════════════════
    // IS FACADE NAMESPACE
    // ════════════════════════════════════════════════════════════════════════════════
    private static bool IsFacadeNamespace(string namespaceName)
        => namespaceName.Split('.').Contains("Facade", StringComparer.Ordinal);

    // ════════════════════════════════════════════════════════════════════════════════
    // IS MODULE NAMESPACE
    // ════════════════════════════════════════════════════════════════════════════════
    private static bool IsModuleNamespace(string namespaceName)
        => namespaceName.StartsWith("TKingEngine.Modules.", StringComparison.Ordinal);

    // ════════════════════════════════════════════════════════════════════════════════
    // IS NAMESPACE PREFIX
    // ════════════════════════════════════════════════════════════════════════════════
    private static bool IsNamespacePrefix(string prefix, string candidate)
        => candidate == prefix || candidate.StartsWith(prefix + ".", StringComparison.Ordinal);

    // ════════════════════════════════════════════════════════════════════════════════
    // ?IMPLEMENTS
    // ════════════════════════════════════════════════════════════════════════════════
    private static bool Implements(INamedTypeSymbol type, INamedTypeSymbol contract)
        => type.AllInterfaces.Any(iface => SymbolEqualityComparer.Default.Equals(iface, contract));

    // ════════════════════════════════════════════════════════════════════════════════
    // ANALYZE FOREEIGN DISPOSAL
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
            .OrderByDescending(module => module.ContainingNamespace.ToDisplayString().Length)
            .FirstOrDefault();
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HAS ATTRIBUTE
    // ════════════════════════════════════════════════════════════════════════════════
    private static bool HasAttribute(ISymbol symbol, string metadataName)
        => GetAttribute(symbol, metadataName) is not null;

    // ════════════════════════════════════════════════════════════════════════════════
    // GET ATTRIBUTE
    // ════════════════════════════════════════════════════════════════════════════════
    private static AttributeData? GetAttribute(ISymbol symbol, string metadataName)
        => symbol.GetAttributes().FirstOrDefault(attribute =>
            attribute.AttributeClass?.ToDisplayString() == metadataName
        );
}
