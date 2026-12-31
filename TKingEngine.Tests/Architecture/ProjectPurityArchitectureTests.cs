using System.Xml.Linq;

using Xunit;

namespace TKingEngine.Tests.Architecture;

/// <summary>
///     🧪 Purity architecture tests for the non-runtime engine projects.
/// </summary>
public sealed class ProjectPurityArchitectureTests
{

    private static readonly Dictionary<string, HashSet<string>> AllowedDirectReferences =
        new(StringComparer.Ordinal)
        {
            ["TKingEngine.Mathematics"]   = [],
            ["TKingEngine.Assets"]        = [],
            ["TKingEngine.API"]           = Set("TKingEngine.Mathematics"),
            ["TKingEngine.Internal"]      = Set("TKingEngine.API", "TKingEngine.Mathematics"),
            ["TKingEngine.Neutral"]      = Set("TKingEngine.Internal", "TKingEngine.Mathematics"),
            ["TKingEngine.Composition"]   = Set("TKingEngine.API", "TKingEngine.Core",
                                                "TKingEngine.Infrastructure", "TKingEngine.Internal",
                                                "TKingEngine.Modules"
            ),
            ["TKingEngine.Infrastructure"]= Set("TKingEngine.Neutral", "TKingEngine.Internal"),
            ["TKingEngine.Core"]          = Set("TKingEngine.API", "TKingEngine.Internal"),
            ["TKingEngine.Modules"]       = Set("TKingEngine.API", "TKingEngine.Core",
                                                "TKingEngine.Neutral", "TKingEngine.Infrastructure", "TKingEngine.Internal"
            ),
            ["TKingEngine.Root"]          = Set("TKingEngine.API", "TKingEngine.Composition",
                                                "TKingEngine.Internal"
            )
        };
    [Fact]
    public void DocumentationProjectContainsNoHandWrittenSourceCode()
    {
        // ═══ 📚 TKE021: TKingEngine. Documentation is a pure Markdown project.
        string projectDirectory = Path.Combine(FindRepositoryRoot(), "TKingEngine.Documentation");

        string[] violations = Directory
            .EnumerateFiles(
            projectDirectory,
            "*.cs",
            SearchOption.AllDirectories
            )
            .Where(path => !path.Contains("\\bin\\", StringComparison.OrdinalIgnoreCase)
                && !path.Contains("\\obj\\", StringComparison.OrdinalIgnoreCase)
            )
            .ToArray();

        Assert.Empty(violations);

        XDocument project = XDocument.Load(Path.Combine(projectDirectory, "TKingEngine.Documentation.csproj"));
        Assert.Empty(project.Descendants("Compile"));
    }

    [Fact]
    public void KeeperProjectIsABuildToolWithoutEngineDependencies()
    {
        // ═══ 🛡️ TKE022: the Keeper must not carry engine runtime responsibility.
        XDocument project = XDocument.Load(
            Path.Combine(
                FindRepositoryRoot(),
                "TKingEngine.Keeper",
                "TKingEngine.Keeper.csproj"
                )
            );

        string[] projectReferences = GetElementAttributeValues(
            project,
            "ProjectReference",
            "Include"
            );

        Assert.All(projectReferences, include =>
            Assert.DoesNotContain(
                "TKingEngine",
                Path.GetFileNameWithoutExtension(include),
                StringComparison.Ordinal
                )
        );

        // ═══ The only permitted package family is the Roslyn compiler platform.
        string[] packageReferences = GetElementAttributeValues(
            project,
            "PackageReference",
            "Include"
            );
        Assert.All(packageReferences, package =>
            Assert.StartsWith(
                "Microsoft.CodeAnalysis",
                package,
                StringComparison.Ordinal
                )
        );
    }

    [Fact]
    public void MathematicsHasNoEngineDependenciesAtAll()
    {
        // ═══ 📐 TKE023: Mathematics is the isolated base layer.
        string root = FindRepositoryRoot();
        XDocument project = XDocument.Load(
            Path.Combine(
                root,
                "TKingEngine.Mathematics",
                "TKingEngine.Mathematics.csproj"
                )
            );

        Assert.Empty(GetElementAttributeValues(
            project,
            "ProjectReference",
            "Include"
            )
        );
        Assert.Empty(GetElementAttributeValues(
            project,
            "PackageReference",
            "Include"
            )
        );
    }

    [Fact]
    public void DirectProjectReferencesFollowTheEngineLayerGraph()
    {
        // ═══ 🔀 Build-level complement of TKE019: a forbidden engine assembly must not even be
        // ═══ present as a direct project reference, independent of whether a type uses it.
        // ═══ Transitive references are intentionally not checked here because MSBuild flows
        // ═══ them through the compiler; the analyzer enforces the type-level direction.
        string root = FindRepositoryRoot();

        foreach ((string projectName, HashSet<string> allowed) in AllowedDirectReferences)
        {
            string projectFile = Path.Combine(
                root,
                projectName,
                projectName + ".csproj"
                );
            if (!File.Exists(projectFile))
                continue;

            XDocument project = XDocument.Load(projectFile);
            string[] references = GetElementAttributeValues(
                project,
                "ProjectReference",
                "Include"
                )
                // ═══ 🛡️ The Keeper is a build tool, not a runtime layer reference.
                .Where(include => !Path.GetFileNameWithoutExtension(include).Equals("TKingEngine.Keeper", StringComparison.Ordinal))
                .ToArray();

            foreach (string include in references)
            {
                string referencedProject = Path.GetFileNameWithoutExtension(include);
                Assert.True(allowed.Contains(referencedProject),
                    $"{projectName} must not directly reference {referencedProject}; the engine layer graph forbids it."
                );
            }
        }
    }

    [Fact]
    public void RootUsesCompositionWithoutDirectCoreGraphicsOrModulesReferences()
    {
        // ═══ Root owns the public ignition surface only; Composition is the designated module bridge.
        string root = FindRepositoryRoot();
        XDocument project = XDocument.Load(
            Path.Combine(
                root,
                "TKingEngine.Root",
                "TKingEngine.Root.csproj"
                )
            );
        string[] directReferences = GetElementAttributeValues(
            project,
            "ProjectReference",
            "Include"
            )
            .Select(Path.GetFileNameWithoutExtension)
            .Where(static name => !string.Equals(
                name,
                "TKingEngine.Keeper",
                StringComparison.Ordinal
                )
            )
            .ToArray();

        Assert.Contains(
            "TKingEngine.Composition",
            directReferences,
            StringComparer.Ordinal
            );
        Assert.DoesNotContain(
            "TKingEngine.Modules",
            directReferences,
            StringComparer.Ordinal
            );
        Assert.DoesNotContain(
            "TKingEngine.Neutral",
            directReferences,
            StringComparer.Ordinal
            );
        Assert.DoesNotContain(
            "TKingEngine.Core",
            directReferences,
            StringComparer.Ordinal
            );
    }

    private static HashSet<string> Set(params string[] values)
        => new(values, StringComparer.Ordinal);

    private static string[] GetElementAttributeValues(
        XDocument project,
        string    elementName,
        string    attributeName
        )
        => project.Descendants(elementName)
            .Select(element => (string?)element.Attribute(attributeName))
            .Where(static value => !string.IsNullOrWhiteSpace(value))
            .Cast<string>()
            .ToArray();

    private static string FindRepositoryRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "The-King-Engine.sln")))
                return directory.FullName;

        throw new DirectoryNotFoundException(
            "Could not locate The-King-Engine.sln from the test output directory."
            );
    }
}
