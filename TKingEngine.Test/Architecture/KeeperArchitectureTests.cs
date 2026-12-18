using System.Reflection;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using TKingEngine.API.Core.Game;
using TKingEngine.Core.Module;
using TKingEngine.Modules.Configuration;
using Xunit;

namespace TKingEngine.Test.Architecture;

public sealed class KeeperArchitectureTests
{
    [Fact]
    public void EveryModuleOwnsAManagerAndHasAPublicApiFacade()
    {
        Assembly modules = typeof(ConfigModule).Assembly;
        Assembly api = typeof(IGame).Assembly;
        Type[] moduleTypes = modules.GetTypes()
            .Where(type => type.IsClass && !type.IsAbstract
                && type.GetInterfaces().Any(iface => iface == typeof(IModule)))
            .ToArray();

        Assert.NotEmpty(moduleTypes);

        Type[] facadeTypes = modules.GetTypes()
            .Where(type => type.IsClass && !type.IsAbstract && IsFacadeNamespace(type.Namespace)
                && type.GetInterfaces().Any(iface => iface.Assembly == api && iface.IsPublic))
            .ToArray();

        foreach (Type module in moduleTypes)
        {
            PropertyInfo? manager = module.GetProperty("Manager",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.True(manager is not null,
                $"Module {module.FullName} must own its manager property.");
            Assert.True(manager!.PropertyType.Assembly == modules
                || manager.PropertyType.Assembly.GetName().Name == "TKingEngine.Composition",
                $"Manager for {module.FullName} must use a module-owned type or its internal manager contract.");

            string moduleNamespace = GetFacadeSearchNamespace(module);
            Assert.Contains(facadeTypes, facade =>
                facade.Namespace is not null
                && facade.Namespace.StartsWith(moduleNamespace + ".", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void ServiceProviderAndConsumerMetadataNamesRegisteredModules()
    {
        Assembly modules = typeof(ConfigModule).Assembly;
        string[] moduleNames = modules.GetTypes()
            .Where(type => type.IsClass && !type.IsAbstract
                && type.GetInterfaces().Any(iface => iface == typeof(IModule)))
            .Select(type => type.Name switch
            {
                "UIModule" => "UserInterface",
                "ConfigModule" => "Configuration",
                _ when type.Name.EndsWith("Module", StringComparison.Ordinal)
                    => type.Name[..^"Module".Length],
                _ => type.Name
            })
            .ToArray();
        var knownProviders = new HashSet<string>(moduleNames, StringComparer.Ordinal)
        {
            "Engine",
            "Composition"
        };
        string policyName = "TKingEngine.Internal.Composition.ModuleServiceContractAttribute";
        Assembly[] serviceAssemblies =
        [
            typeof(IModule).Assembly,
            typeof(ConfigModule).Assembly,
            Assembly.Load(new AssemblyName("TKingEngine.Internal")),
            Assembly.Load(new AssemblyName("TKingEngine.Infrastructure"))
        ];

        foreach (Type contract in serviceAssemblies.SelectMany(assembly => assembly.GetTypes())
                     .Where(type => type.IsInterface))
        foreach (CustomAttributeData policy in contract.GetCustomAttributesData()
                     .Where(attribute => attribute.AttributeType.FullName == policyName))
        {
            string provider = Assert.IsType<string>(policy.ConstructorArguments[0].Value);
            Assert.Contains(provider, knownProviders);
            var consumerValues = policy.ConstructorArguments[1].Value as IReadOnlyCollection<CustomAttributeTypedArgument>;
            string[] consumers = consumerValues?
                .Select(value => Assert.IsType<string>(value.Value))
                .ToArray() ?? [];
            Assert.All(consumers, consumer =>
                Assert.True(consumer == "Composition" || moduleNames.Contains(consumer, StringComparer.Ordinal),
                    $"Consumer '{consumer}' must name a module or Composition."));
            Assert.Equal(consumers.Length, consumers.Distinct(StringComparer.Ordinal).Count());
        }
    }

    [Fact]
    public void GameFacingFacadesDoNotExposeDisposalOfModuleLifetime()
    {
        Assembly modules = typeof(ConfigModule).Assembly;
        Assembly api = typeof(IGame).Assembly;
        Type[] violations = modules.GetTypes()
            .Where(type => type.IsClass && IsFacadeNamespace(type.Namespace)
                && type.GetInterfaces().Any(iface => iface.Assembly == api && iface.IsPublic)
                && type.GetInterfaces().Any(iface => iface == typeof(IDisposable)
                    || iface.FullName == "System.IAsyncDisposable")
                && !type.GetCustomAttributesData().Any(attribute =>
                    attribute.AttributeType.FullName == "TKingEngine.Internal.Composition.EngineOwnedResourceAttribute"))
            .ToArray();

        Assert.Empty(violations);
    }

    [Fact]
    public void ApiContractsAreImplementedOnlyByFacadeTypes()
    {
        Assembly modules = typeof(ConfigModule).Assembly;
        Assembly api = typeof(IGame).Assembly;

        Type[] violations = modules.GetTypes()
            .Where(type => type.IsClass && !IsFacadeNamespace(type.Namespace)
                && type.GetInterfaces().Any(iface => iface.Assembly == api && iface.IsPublic))
            .ToArray();

        Assert.Empty(violations);
    }

    [Fact]
    public void ApiAndInfrastructureCannotDependOnCoreEvenTransitively()
    {
        string root = FindRepositoryRoot();
        Assert.DoesNotContain("TKingEngine.Core", GetProjectDependencyClosure(root, "TKingEngine.API"));
        Assert.DoesNotContain("TKingEngine.Core", GetProjectDependencyClosure(root, "TKingEngine.Infrastructure"));
    }

    [Fact]
    public void GraphicsCannotDependOnInfrastructureEvenTransitively()
    {
        string root = FindRepositoryRoot();
        Assert.DoesNotContain("TKingEngine.Infrastructure", GetProjectDependencyClosure(root, "TKingEngine.Graphics"));
    }

    [Fact]
    public void RuntimeTechnologyPackagesAreOwnedByInfrastructure()
    {
        string root = FindRepositoryRoot();
        string[] allowedNonInfrastructurePackages =
        [
            "Microsoft.CodeAnalysis",
            "Microsoft.CodeAnalysis.CSharp",
            "Microsoft.NET.Test.Sdk",
            "xunit",
            "xunit.runner.visualstudio"
        ];

        foreach (string projectFile in Directory.EnumerateFiles(root, "*.csproj", SearchOption.AllDirectories)
                     .Where(path => !path.Contains("\\bin\\", StringComparison.OrdinalIgnoreCase)
                         && !path.Contains("\\obj\\", StringComparison.OrdinalIgnoreCase)))
        {
            string projectName = Path.GetFileNameWithoutExtension(projectFile);
            if (projectName is "TKingEngine.Infrastructure" or "TKingEngine.Test")
                continue;

            string[] packageReferences = XDocument.Load(projectFile)
                .Descendants("PackageReference")
                .Select(element => (string?)element.Attribute("Include"))
                .Where(static include => !string.IsNullOrWhiteSpace(include))
                .Cast<string>()
                .ToArray();

            Assert.All(packageReferences, package =>
                Assert.Contains(package, allowedNonInfrastructurePackages, StringComparer.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void PublicApiPackageCarriesKeeperAsABuildTimeAnalyzer()
    {
        string root = FindRepositoryRoot();
        XDocument project = XDocument.Load(Path.Combine(root, "TKingEngine.API", "TKingEngine.API.csproj"));
        XElement reference = Assert.Single(project.Descendants("ProjectReference"),
            element => Path.GetFileNameWithoutExtension((string?)element.Attribute("Include")) == "TKingEngine.Keeper");
        Assert.Equal("Analyzer", (string?)reference.Attribute("OutputItemType"));
        Assert.Equal("false", (string?)reference.Attribute("ReferenceOutputAssembly"));

        XElement analyzerPackageFile = Assert.Single(project.Descendants("None"),
            element => ((string?)element.Attribute("PackagePath"))?.StartsWith("analyzers/dotnet/cs/", StringComparison.Ordinal) == true);
        Assert.Equal("true", (string?)analyzerPackageFile.Attribute("Pack"));
    }

    [Fact]
    public void InternalsVisibleToEntriesMatchTheReviewedAssemblyAllowlist()
    {
        var allowed = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal)
        {
            ["TKingEngine.API"] = Set("TKingEngine.Modules", "TKingEngine.Root", "TKingEngine.Test"),
            ["TKingEngine.Internal"] = Set("TKingEngine.Graphics", "TKingEngine.Infrastructure", "TKingEngine.Core",
                "TKingEngine.Composition", "TKingEngine.Modules", "TKingEngine.Root", "TKingEngine.Test"),
            ["TKingEngine.Composition"] = Set("TKingEngine.Root", "TKingEngine.Test"),
            ["TKingEngine.Graphics"] = Set("TKingEngine.Modules", "TKingEngine.Composition", "TKingEngine.Infrastructure",
                "TKingEngine.Root", "TKingEngine.Test"),
            ["TKingEngine.Infrastructure"] = Set("TKingEngine.Root", "TKingEngine.Modules", "TKingEngine.Test", "TKingEngine.Composition"),
            ["TKingEngine.Core"] = Set("TKingEngine.Modules", "TKingEngine.Composition", "TKingEngine.Test"),
            ["TKingEngine.Modules"] = Set("TKingEngine.Composition", "TKingEngine.Root", "TKingEngine.Test"),
            ["TKingEngine.Root"] = Set("TKingEngine.Test")
        };

        foreach ((string assemblyName, HashSet<string> expected) in allowed)
        {
            Assembly assembly = Assembly.Load(new AssemblyName(assemblyName));
            string[] actual = assembly.GetCustomAttributes<InternalsVisibleToAttribute>()
                .Select(attribute => new AssemblyName(attribute.AssemblyName).Name!)
                .ToArray();

            Assert.Equal(expected.Order(StringComparer.Ordinal), actual.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal));
            Assert.Equal(actual.Length, actual.Distinct(StringComparer.Ordinal).Count());
        }

        string root = FindRepositoryRoot();
        foreach (string projectFile in Directory.EnumerateFiles(root, "TKingEngine.*.csproj", SearchOption.AllDirectories)
                     .Where(path => !path.Contains("\\bin\\", StringComparison.OrdinalIgnoreCase)
                         && !path.Contains("\\obj\\", StringComparison.OrdinalIgnoreCase)))
        {
            string assemblyName = Path.GetFileNameWithoutExtension(projectFile);
            string assemblyPath = Path.Combine(Path.GetDirectoryName(projectFile)!, "bin", "Debug", "net10.0", assemblyName + ".dll");
            if (!File.Exists(assemblyPath))
                continue;

            Assembly assembly = Assembly.LoadFrom(assemblyPath);
            string[] actual = assembly.GetCustomAttributes<InternalsVisibleToAttribute>()
                .Select(attribute => new AssemblyName(attribute.AssemblyName).Name!)
                .ToArray();
            HashSet<string> expected = allowed.TryGetValue(assemblyName, out HashSet<string>? entries)
                ? entries
                : Set();

            Assert.Equal(expected.Order(StringComparer.Ordinal), actual.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal));
            Assert.Equal(actual.Length, actual.Distinct(StringComparer.Ordinal).Count());
        }
    }

    [Fact]
    public void BackendIntegrationContractsStayInsideInfrastructure()
    {
        Assembly infrastructure = Assembly.Load(new AssemblyName("TKingEngine.Infrastructure"));
        Type[] backendServiceContracts = infrastructure.GetTypes()
            .Where(type => type.IsInterface && type.Name.EndsWith("BackendServices", StringComparison.Ordinal))
            .ToArray();

        Assert.NotEmpty(backendServiceContracts);
        Assert.All(backendServiceContracts, contract =>
        {
            Assert.StartsWith("TKingEngine.Infrastructure.", contract.Namespace, StringComparison.Ordinal);
            Assert.True(contract.GetMethods().Any(method =>
                method.Name.StartsWith("Create", StringComparison.Ordinal)),
                $"{contract.FullName} must expose an integration factory, not a concrete external library type.");
        });

        string root = FindRepositoryRoot();
        foreach (string projectFile in Directory.EnumerateFiles(root, "*.csproj", SearchOption.AllDirectories)
                     .Where(path => !path.Contains("\\bin\\", StringComparison.OrdinalIgnoreCase)
                         && !path.Contains("\\obj\\", StringComparison.OrdinalIgnoreCase)))
        {
            string projectName = Path.GetFileNameWithoutExtension(projectFile);
            string[] externalPackages = XDocument.Load(projectFile)
                .Descendants("PackageReference")
                .Select(element => (string?)element.Attribute("Include"))
                .Where(static include => !string.IsNullOrWhiteSpace(include))
                .Cast<string>()
                .Where(package => package.StartsWith("Silk.NET", StringComparison.OrdinalIgnoreCase)
                    || package is "ImGui.NET" or "StbImageSharp" or "Tomlyn")
                .ToArray();

            if (projectName != "TKingEngine.Infrastructure")
                Assert.Empty(externalPackages);
        }
    }

    [Fact]
    public void TechnicalIntegrationNamespacesAreImplementedOnlyByInfrastructure()
    {
        Assembly[] engineAssemblies =
        [
            typeof(IGame).Assembly,
            Assembly.Load(new AssemblyName("TKingEngine.Internal")),
            Assembly.Load(new AssemblyName("TKingEngine.Graphics")),
            Assembly.Load(new AssemblyName("TKingEngine.Composition")),
            Assembly.Load(new AssemblyName("TKingEngine.Core")),
            typeof(ConfigModule).Assembly,
            Assembly.Load(new AssemblyName("TKingEngine.Root")),
            Assembly.Load(new AssemblyName("TKingEngine.Infrastructure"))
        ];

        string[] violations = engineAssemblies
            .SelectMany(assembly => assembly.GetTypes()
                .Where(type => type.Namespace?.Contains(".Integration.", StringComparison.Ordinal) == true
                    && assembly.GetName().Name != "TKingEngine.Infrastructure")
                .Select(type => $"{assembly.GetName().Name}: {type.FullName}"))
            .ToArray();

        Assert.Empty(violations);
    }

    private static HashSet<string> Set(params string[] values)
        => new(values, StringComparer.Ordinal);

    private static bool IsFacadeNamespace(string? namespaceName)
        => namespaceName?.Split('.').Contains("Facade", StringComparer.Ordinal) == true;

    private static string GetFacadeSearchNamespace(Type module)
    {
        if (module.Name == "UIModule")
            return "TKingEngine.UI";
        return module.Namespace ?? string.Empty;
    }

    private static HashSet<string> GetProjectDependencyClosure(string root, string projectName)
    {
        string initial = Path.Combine(root, projectName, projectName + ".csproj");
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new HashSet<string>(StringComparer.Ordinal);
        Visit(initial);
        return result;

        void Visit(string projectFile)
        {
            if (!visited.Add(projectFile) || !File.Exists(projectFile))
                return;

            foreach (XElement reference in XDocument.Load(projectFile).Descendants("ProjectReference"))
            {
                string? include = (string?)reference.Attribute("Include");
                if (string.IsNullOrWhiteSpace(include))
                    continue;

                string dependencyFile = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(projectFile)!, include));
                string dependencyName = Path.GetFileNameWithoutExtension(dependencyFile);
                result.Add(dependencyName);
                Visit(dependencyFile);
            }
        }
    }

    private static string FindRepositoryRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "The-King-Engine.sln")))
                return directory.FullName;

        throw new DirectoryNotFoundException("Could not locate The-King-Engine.sln from the test output directory.");
    }
}
