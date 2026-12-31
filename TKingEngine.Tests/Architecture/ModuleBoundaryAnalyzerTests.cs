using System.Collections.Immutable;
using System.Reflection;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Emit;

using Xunit;

using TKingEngine.Keeper;

namespace TKingEngine.Tests.Architecture;

public sealed class ModuleBoundaryAnalyzerTests
{

    private const string CompleteModuleSource = """
        using System;
        using System.Collections.Generic;
        using TKingEngine.Core.Module;
        using TKingEngine.Core.Module.Lifecycle;
        using TKingEngine.Core.Services;
        namespace TKingEngine.Modules.Input;
        internal sealed class InputModule : IModule
        {
            public string Name => "Input";
            public IReadOnlyCollection<string> Dependencies => Array.Empty<string>();
            public ModuleDisposalAffinity DisposalAffinity => ModuleDisposalAffinity.Platform;
            public void Build() { }
            public void Configure() { }
            public void Wire(IModuleContext modules, IServiceContext services) { }
            public void Validate() { }
            public void Activate() { }
            public void Runtime(IRuntimeRegistry registry) { }
            public void Shutdown() { }
            public void Disposed() { }
        }
        """;
    [Fact]
    public async Task ModuleReferenceToConcretePeerIsAnError()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using TKingEngine.Core.Module;
            using TKingEngine.Core.Module.Lifecycle;
            using TKingEngine.Core.Services;
            namespace TKingEngine.Modules.Window
            {
                public sealed class WindowModule : IModule
                {
                    public string Name => "Window";
                    public IReadOnlyCollection<string> Dependencies => Array.Empty<string>();
                    public ModuleDisposalAffinity DisposalAffinity => ModuleDisposalAffinity.Platform;
                    public void Build() { }
                    public void Configure() { }
                    public void Wire(IModuleContext modules, IServiceContext services) { }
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
                    public IReadOnlyCollection<string> Dependencies => ["Window"];
                    public ModuleDisposalAffinity DisposalAffinity => ModuleDisposalAffinity.Platform;
                    public void Build() { }
                    public void Configure() { }
                    public void Wire(IModuleContext modules, IServiceContext services)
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
            References()
            );

        Assert.Contains(diagnostics, diagnostic =>
            diagnostic.Id == ModuleBoundaryAnalyzer.CrossModuleReferenceId
            && diagnostic.Severity == DiagnosticSeverity.Error
        );
    }

    [Fact]
    public async Task ModuleContextAllowsOnlyDeclaredConcreteModuleDependencies()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using TKingEngine.Core.Module;
            using TKingEngine.Core.Module.Lifecycle;
            using TKingEngine.Core.Services;
            namespace TKingEngine.Modules.Window
            {
                internal sealed class WindowModule : IModule
                {
                    public string Name => "Window";
                    public IReadOnlyCollection<string> Dependencies => Array.Empty<string>();
                    public ModuleDisposalAffinity DisposalAffinity => ModuleDisposalAffinity.Platform;
                    public void Build() { }
                    public void Configure() { }
                    public void Wire(IModuleContext modules, IServiceContext services) { }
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
                    public IReadOnlyCollection<string> Dependencies => ["Window"];
                    public ModuleDisposalAffinity DisposalAffinity => ModuleDisposalAffinity.Platform;
                    public void Build() { }
                    public void Configure() { }
                    public void Wire(IModuleContext modules, IServiceContext services)
                        => _ = modules.Get<TKingEngine.Modules.Window.WindowModule>();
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
            References()
            );

        Assert.DoesNotContain(diagnostics, diagnostic => diagnostic.Id == ModuleBoundaryAnalyzer.CrossModuleReferenceId);
    }

    [Fact]
    public async Task ModuleContextCannotResolveAnUndeclaredConcreteModuleDependency()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using TKingEngine.Core.Module;
            using TKingEngine.Core.Module.Lifecycle;
            using TKingEngine.Core.Services;
            namespace TKingEngine.Modules.Window
            {
                internal sealed class WindowModule : IModule
                {
                    public string Name => "Window";
                    public IReadOnlyCollection<string> Dependencies => Array.Empty<string>();
                    public ModuleDisposalAffinity DisposalAffinity => ModuleDisposalAffinity.Platform;
                    public void Build() { }
                    public void Configure() { }
                    public void Wire(IModuleContext modules, IServiceContext services) { }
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
                    public IReadOnlyCollection<string> Dependencies => Array.Empty<string>();
                    public ModuleDisposalAffinity DisposalAffinity => ModuleDisposalAffinity.Platform;
                    public void Build() { }
                    public void Configure() { }
                    public void Wire(IModuleContext modules, IServiceContext services)
                        => _ = modules.Get<TKingEngine.Modules.Window.WindowModule>();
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
            References()
            );

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == ModuleBoundaryAnalyzer.CrossModuleReferenceId);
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
            References()
            );

        Assert.Contains(diagnostics, diagnostic =>
            diagnostic.Id == ModuleBoundaryAnalyzer.MissingModuleLifecycleId
            && diagnostic.Severity == DiagnosticSeverity.Error
        );
    }

    [Fact]
    public async Task ModuleWithoutContractsDirectoryIsAnErrorEvenWithoutDependencies()
    {
        string moduleDirectory = GetSyntheticModuleDirectory();
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeModuleFilesAsync(
            (CompleteModuleSource, Path.Combine(moduleDirectory, "InputModule.cs"))
            );

        Assert.Contains(diagnostics, diagnostic =>
            diagnostic.Id == ModuleBoundaryAnalyzer.MissingModuleContractsId
            && diagnostic.Severity == DiagnosticSeverity.Error
        );
    }

    [Fact]
    public async Task ModuleWithContractsDirectoryPassesEvenWhenItHasNoServiceContracts()
    {
        string moduleDirectory = GetSyntheticModuleDirectory();
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeModuleFilesAsync(
            (CompleteModuleSource, Path.Combine(moduleDirectory, "InputModule.cs")),
            ("namespace TKingEngine.Modules.Input.Contracts; internal static class ContractsFolderMarker { }",
                Path.Combine(
                    moduleDirectory,
                    "Contracts",
                    "ContractsFolderMarker.cs"
                    ))
            );

        Assert.DoesNotContain(diagnostics, diagnostic =>
            diagnostic.Id == ModuleBoundaryAnalyzer.MissingModuleContractsId
        );
    }

    [Fact]
    public async Task RootCannotInstantiateModulesEvenInsideAnOldRegistrationBoundary()
    {
        byte[] modulesAssembly = await EmitModulesAssemblyAsync();
        var references = References().Add(MetadataReference.CreateFromImage(modulesAssembly));
        const string source = """
            using TKingEngine.Core.Module;
            using TKingEngine.Modules.Window;
            namespace TKingEngine.Root.Composition.Module;
            internal sealed class ModuleRegistration
            {
                internal IModule Create() => new WindowModule();
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            "TKingEngine.Root",
            source,
            references
            );

        Assert.Contains(diagnostics, diagnostic =>
            diagnostic.Id == ModuleBoundaryAnalyzer.RootModuleReferenceId
            && diagnostic.Severity == DiagnosticSeverity.Error
        );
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

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            "TKingEngine.Root",
            source,
            references
            );

        Assert.Contains(diagnostics, diagnostic =>
            diagnostic.Id == ModuleBoundaryAnalyzer.RootModuleReferenceId
            && diagnostic.Severity == DiagnosticSeverity.Error
        );
        Assert.Contains(diagnostics, diagnostic =>
            diagnostic.Id == ModuleBoundaryAnalyzer.RootModuleCleanupId
            && diagnostic.Severity == DiagnosticSeverity.Error
        );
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

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            "TKingEngine.Root",
            source,
            references
            );

        Assert.Contains(diagnostics, diagnostic =>
            diagnostic.Id == ModuleBoundaryAnalyzer.RootModuleCleanupId
            && diagnostic.Severity == DiagnosticSeverity.Error
        );
    }

    private static async Task<byte[]> EmitModulesAssemblyAsync()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using TKingEngine.Core.Module;
            using TKingEngine.Core.Module.Lifecycle;
            using TKingEngine.Core.Services;
            namespace TKingEngine.Modules.Window
            {
                public sealed class WindowModule : IModule
                {
                    public string Name => "Window";
                    public IReadOnlyCollection<string> Dependencies => Array.Empty<string>();
                    public ModuleDisposalAffinity DisposalAffinity => ModuleDisposalAffinity.Platform;
                    public WindowManager Manager { get; } = new();
                    public void Build() { }
                    public void Configure() { }
                    public void Wire(IModuleContext modules, IServiceContext services) { }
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

        CSharpCompilation compilation = CreateCompilation(
            "TKingEngine.Modules",
            source,
            References()
            );
        using var stream = new MemoryStream();
        EmitResult result = compilation.Emit(stream);
        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));

        return stream.ToArray();
    }

    private static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(
        string                            assemblyName,
        string                            source,
        ImmutableArray<MetadataReference> references
        )
    {
        CSharpCompilation compilation = CreateCompilation(
            assemblyName,
            source,
            references
            );
        var analyzer = new ModuleBoundaryAnalyzer();

        return await compilation
            .WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(analyzer))
            .GetAnalyzerDiagnosticsAsync();
    }

    private static async Task<ImmutableArray<Diagnostic>> AnalyzeModuleFilesAsync(
        params (string Source, string Path)[] files
        )
    {
        var parseOptions = new CSharpParseOptions(LanguageVersion.Preview);
        SyntaxTree[] syntaxTrees = files
            .Select(file => CSharpSyntaxTree.ParseText(
                file.Source,
                parseOptions,
                file.Path
                )
            )
            .ToArray();
        CSharpCompilation compilation = CSharpCompilation.Create(
            "TKingEngine.Modules",
            syntaxTrees,
            References(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable
            )
            );

        var analyzer = new ModuleBoundaryAnalyzer();

        return await compilation
            .WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(analyzer))
            .GetAnalyzerDiagnosticsAsync();
    }

    private static string GetSyntheticModuleDirectory()
        => Path.Combine(
            Path.GetTempPath(),
            "TKEKeeperTests",
            "TKingEngine.Modules",
            "Input"
            );

    private static CSharpCompilation CreateCompilation(
        string                            assemblyName,
        string                            source,
        ImmutableArray<MetadataReference> references
        )
        => CSharpCompilation.Create(
            assemblyName,
            [CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Preview))],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable)
            );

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
                        and not "TKingEngine.Tests";
                }

                catch (BadImageFormatException)
                {
                    return false;
                }
            }
            );

        return platformPaths.Concat(localPaths)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(path => MetadataReference.CreateFromFile(path))
            .ToImmutableArray<MetadataReference>();
    }
}
