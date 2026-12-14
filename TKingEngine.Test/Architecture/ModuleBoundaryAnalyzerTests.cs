using System.Collections.Immutable;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Emit;
using TKingEngine.Keeper;
using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Lifecycle;
using Xunit;

namespace TKingEngine.Test.Architecture;

public sealed class ModuleBoundaryAnalyzerTests
{
    [Fact]
    public async Task ModuleReferenceToConcretePeerIsAnError()
    {
        const string source = """
            using TKingEngine.Composition.Modules;
            using TKingEngine.Composition.Modules.Lifecycle;
            using TKingEngine.Composition.Runtime.Registry;
            using TKingEngine.Composition.Services.Context;
            namespace TKingEngine.Modules.Window
            {
                public sealed class WindowModule : IModule
                {
                    public string Name => "Window";
                    public ModuleDisposalAffinity DisposalAffinity => ModuleDisposalAffinity.Platform;
                    public void Build() { }
                    public void Configure(IServiceContext services) { }
                    public void Wire(IServiceContext services) { }
                    public void Validate() { }
                    public void Activate() { }
                    public void Runtime(IRuntimeRegistry registry) { }
                    public void Shutdown() { }
                    public void Disposed() { }
                }
            }
            namespace TKingEngine.Modules.Input
            {
                internal sealed class InputModule : IModule
                {
                    public string Name => "Input";
                    public ModuleDisposalAffinity DisposalAffinity => ModuleDisposalAffinity.Platform;
                    public void Build() { }
                    public void Configure(IServiceContext services) { }
                    public void Wire(IServiceContext services)
                    {
                        _ = services.Get<TKingEngine.Modules.Window.WindowModule>();
                    }
                    public void Validate() { }
                    public void Activate() { }
                    public void Runtime(IRuntimeRegistry registry) { }
                    public void Shutdown() { }
                    public void Disposed() { }
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            "TKingEngine.Modules",
            source,
            References());

        Assert.Contains(diagnostics, diagnostic =>
            diagnostic.Id == ModuleBoundaryAnalyzer.CrossModuleReferenceId
            && diagnostic.Severity == DiagnosticSeverity.Error);
    }

    [Fact]
    public async Task ModuleEntryWithoutTheCompleteLifecycleIsAnError()
    {
        const string source = """
            namespace TKingEngine.Modules.Input
            {
                internal sealed class InputModule { }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            "TKingEngine.Modules",
            source,
            References());

        Assert.Contains(diagnostics, diagnostic =>
            diagnostic.Id == ModuleBoundaryAnalyzer.MissingModuleLifecycleId
            && diagnostic.Severity == DiagnosticSeverity.Error);
    }

    [Fact]
    public async Task RootCanInstantiateConcreteModulesInsideModuleRegistration()
    {
        byte[] modulesAssembly = await EmitModulesAssemblyAsync();
        var references = References().Add(MetadataReference.CreateFromImage(modulesAssembly));
        const string source = """
            using TKingEngine.Composition.Modules;
            using TKingEngine.Modules.Window;
            namespace TKingEngine.Root.Composition.Module;
            internal sealed class ModuleRegistration
            {
                internal IModule Create() => new WindowModule();
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("TKingEngine.Root", source, references);

        Assert.DoesNotContain(diagnostics, diagnostic =>
            diagnostic.Id == ModuleBoundaryAnalyzer.RootModuleReferenceId);
    }

    [Fact]
    public async Task RootCannotReferenceOrDisposeConcreteModuleResourcesOutsideRegistration()
    {
        byte[] modulesAssembly = await EmitModulesAssemblyAsync();
        var references = References().Add(MetadataReference.CreateFromImage(modulesAssembly));
        const string source = """
            using TKingEngine.Modules.Window;
            namespace TKingEngine.Root;
            internal sealed class EngineBootstrap
            {
                internal void Stop(WindowModule module) => module.Disposed();
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("TKingEngine.Root", source, references);

        Assert.Contains(diagnostics, diagnostic =>
            diagnostic.Id == ModuleBoundaryAnalyzer.RootModuleReferenceId
            && diagnostic.Severity == DiagnosticSeverity.Error);
        Assert.Contains(diagnostics, diagnostic =>
            diagnostic.Id == ModuleBoundaryAnalyzer.RootModuleCleanupId
            && diagnostic.Severity == DiagnosticSeverity.Error);
    }

    [Fact]
    public async Task RootCannotDisposeAResourceManagerObtainedFromAModule()
    {
        byte[] modulesAssembly = await EmitModulesAssemblyAsync();
        var references = References().Add(MetadataReference.CreateFromImage(modulesAssembly));
        const string source = """
            using TKingEngine.Modules.Window;
            namespace TKingEngine.Root;
            internal sealed class EngineBootstrap
            {
                internal void Stop(WindowModule module) => module.Manager.Dispose();
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("TKingEngine.Root", source, references);

        Assert.Contains(diagnostics, diagnostic =>
            diagnostic.Id == ModuleBoundaryAnalyzer.RootModuleCleanupId
            && diagnostic.Severity == DiagnosticSeverity.Error);
    }

    private static async Task<byte[]> EmitModulesAssemblyAsync()
    {
        const string source = """
            using TKingEngine.Composition.Modules;
            using TKingEngine.Composition.Modules.Lifecycle;
            using TKingEngine.Composition.Runtime.Registry;
            using TKingEngine.Composition.Services.Context;
            namespace TKingEngine.Modules.Window
            {
                public sealed class WindowModule : IModule
                {
                    public string Name => "Window";
                    public ModuleDisposalAffinity DisposalAffinity => ModuleDisposalAffinity.Platform;
                    public WindowManager Manager { get; } = new();
                    public void Build() { }
                    public void Configure(IServiceContext services) { }
                    public void Wire(IServiceContext services) { }
                    public void Validate() { }
                    public void Activate() { }
                    public void Runtime(IRuntimeRegistry registry) { }
                    public void Shutdown() { }
                    public void Disposed() { }
                }
                public sealed class WindowManager
                {
                    public void Dispose() { }
                }
            }
            """;

        CSharpCompilation compilation = CreateCompilation("TKingEngine.Modules", source, References());
        using var stream = new MemoryStream();
        EmitResult result = compilation.Emit(stream);
        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));
        return stream.ToArray();
    }

    private static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(
        string assemblyName,
        string source,
        ImmutableArray<MetadataReference> references)
    {
        CSharpCompilation compilation = CreateCompilation(assemblyName, source, references);
        var analyzer = new ModuleBoundaryAnalyzer();
        return await compilation
            .WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(analyzer))
            .GetAnalyzerDiagnosticsAsync();
    }

    private static CSharpCompilation CreateCompilation(
        string assemblyName,
        string source,
        ImmutableArray<MetadataReference> references)
        => CSharpCompilation.Create(
            assemblyName,
            [CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Preview))],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

    private static ImmutableArray<MetadataReference> References()
    {
        string? trustedAssemblies = AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string;
        IEnumerable<string> platformPaths = trustedAssemblies?.Split(Path.PathSeparator)
            ?? [typeof(object).Assembly.Location];

        IEnumerable<string> localPaths = Directory.EnumerateFiles(AppContext.BaseDirectory, "*.dll")
            .Where(path =>
            {
                try
                {
                    string name = AssemblyName.GetAssemblyName(path).Name ?? string.Empty;
                    return name is not "TKingEngine.Modules"
                        and not "TKingEngine.Root"
                        and not "TKingEngine.Test";
                }
                catch (BadImageFormatException)
                {
                    return false;
                }
            });

        return platformPaths.Concat(localPaths)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(path => MetadataReference.CreateFromFile(path))
            .ToImmutableArray<MetadataReference>();
    }
}
