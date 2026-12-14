using System.Reflection;
using TKingEngine.Composition.Modules;
using TKingEngine.Modules.Configuration;
using Xunit;

namespace TKingEngine.Test.Architecture;

/// <summary>Independent architecture checks that do not execute the Roslyn analyzer.</summary>
public sealed class ModuleBoundaryArchitectureTests
{
    [Fact]
    public void CompositionContractsDoNotReferenceTheModulesAssembly()
    {
        Assembly composition = typeof(IModule).Assembly;

        Assert.DoesNotContain(
            composition.GetReferencedAssemblies(),
            reference => reference.Name == "TKingEngine.Modules");
    }

    [Fact]
    public void ModuleConstructorsDoNotAcceptConcretePeerModules()
    {
        Assembly modules = typeof(ConfigModule).Assembly;
        Type[] moduleTypes = modules.GetTypes()
            .Where(type => type.Name.EndsWith("Module", StringComparison.Ordinal)
                && type.Namespace?.StartsWith("TKingEngine.Modules.", StringComparison.Ordinal) == true)
            .ToArray();

        var violations = new List<string>();
        foreach (Type source in moduleTypes)
        foreach (ConstructorInfo constructor in source.GetConstructors(
                     BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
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
    public void RootRuntimeCoordinatorDoesNotReachIntoModuleImplementations()
    {
        string root = FindRepositoryRoot();
        string bootstrapPath = Path.Combine(root, "TKingEngine.Root", "EngineBootstrap.cs");
        string source = File.ReadAllText(bootstrapPath);

        Assert.DoesNotContain("TKingEngine.Modules.", source, StringComparison.Ordinal);
        Assert.DoesNotContain(".Manager", source, StringComparison.Ordinal);
        Assert.DoesNotContain(".Facade", source, StringComparison.Ordinal);
        Assert.DoesNotContain(".Manager.Dispose()", source, StringComparison.Ordinal);
        Assert.DoesNotContain("DisposeRenderResources", source, StringComparison.Ordinal);
        Assert.DoesNotContain("ReleaseResourceBindings", source, StringComparison.Ordinal);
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

        throw new DirectoryNotFoundException("Could not locate The-King-Engine.sln from the test output directory.");
    }
}
