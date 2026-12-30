using System.Reflection;

using Xunit;

using TKingEngine.Core.Module;
using TKingEngine.Core.Services;

using TKingEngine.Modules.Configuration;

namespace TKingEngine.Tests.Architecture;

/// <summary>Independent architecture checks that do not execute the Roslyn analyzer.</summary>
public sealed class ModuleBoundaryArchitectureTests
{
    [Fact]
    public void CoreOwnsModuleLifecycleAndCompositionIsTheOnlyRuntimeBridgeIntoModules()
    {
        Assembly composition = Assembly.Load(new AssemblyName("TKingEngine.Composition"));
        Assembly core = typeof(IModule).Assembly;
        Assembly modules = typeof(ConfigModule).Assembly;

        Assert.Equal("TKingEngine.Core", core.GetName().Name);
        Assert.Same(core, typeof(IServiceContext).Assembly);
        Assert.Same(core, typeof(IServiceRegistry).Assembly);
        Assert.Contains(modules.GetReferencedAssemblies(), reference => reference.Name == "TKingEngine.Core");
        Assert.DoesNotContain(core.GetReferencedAssemblies(), reference => reference.Name == "TKingEngine.Modules");
        Assert.Contains(
            composition.GetReferencedAssemblies(),
            reference => reference.Name == "TKingEngine.Modules"
            );
        Assert.DoesNotContain(
            modules.GetReferencedAssemblies(),
            reference => reference.Name == "TKingEngine.Composition"
            );
    }

    [Fact]
    public void ModuleConstructorsDoNotAcceptConcretePeerModules()
    {
        Assembly modules = typeof(ConfigModule).Assembly;
        Type[] moduleTypes = modules.GetTypes()
            .Where(type => type.Name.EndsWith("Module", StringComparison.Ordinal)
                && type.Namespace?.StartsWith("TKingEngine.Modules.", StringComparison.Ordinal) == true
            )
            .ToArray();

        var violations = new List<string>();
        foreach (Type source in moduleTypes)
            foreach (ConstructorInfo constructor in source.GetConstructors(
                     BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
                     ))
                foreach (ParameterInfo parameter in constructor.GetParameters())
                {
                    Type parameterType = parameter.ParameterType.IsGenericType
                ? parameter.ParameterType.GetGenericArguments().FirstOrDefault() ?? parameter.ParameterType
                : parameter.ParameterType;
                    if (parameterType.Assembly == modules &&
                parameterType.Name.EndsWith("Module", StringComparison.Ordinal) &&
                parameterType != source)
                        violations.Add($"{source.FullName}({parameterType.FullName})");
                }

        Assert.Empty(violations);
    }

    [Fact]
    public void RootEntryDoesNotNameModuleCoreOrGraphicsImplementationNamespaces()
    {
        string root = FindRepositoryRoot();
        string[] sources = Directory.EnumerateFiles(
                Path.Combine(root, "TKingEngine.Root"), "*.cs", SearchOption.AllDirectories
                )
            .Where(path => !path.Contains("\\bin\\", StringComparison.OrdinalIgnoreCase)
                && !path.Contains("\\obj\\", StringComparison.OrdinalIgnoreCase)
            )
            .Select(File.ReadAllText)
            .ToArray();

        Assert.All(sources, source =>
        {
            Assert.DoesNotContain(
                "TKingEngine.Modules.",
                source,
                StringComparison.Ordinal
                );
            Assert.DoesNotContain(
                "TKingEngine.Neutral.Graphics.",
                source,
                StringComparison.Ordinal
                );
            Assert.DoesNotContain(
                "TKingEngine.Core.",
                source,
                StringComparison.Ordinal
                );
        }
        );
    }

    private static string FindRepositoryRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "The-King-Engine.sln")))
                return directory.FullName;
        }

        throw new DirectoryNotFoundException(
            "Could not locate The-King-Engine.sln from the test output directory."
            );
    }
}
