using System.Collections.Immutable;
using System.Reflection;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Emit;

using Xunit;

using TKingEngine.Keeper;

namespace TKingEngine.Tests.Architecture;

public sealed class ArchitectureBoundaryAnalyzerTests
{
    [Fact]
    public async Task FacadeOwnershipAndFacadeOnlyApiImplementationAreCompilerErrors()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using TKingEngine.API.Module.UI;
            using TKingEngine.Core.Module;
            using TKingEngine.Core.Module.Lifecycle;
            using TKingEngine.Core.Module.Context;
            using TKingEngine.Core.Services;
            using TKingEngine.Internal.Composition;
            namespace TKingEngine.Modules.UserInterface
            {
                internal sealed class UIModule : IModule
                {
                    public string Name => "UserInterface";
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
            namespace TKingEngine.Modules.UserInterface.Facade
            {
                internal sealed class BadFacade : IUI, IDisposable
                {
                    public bool IsEnabled => false;
                    public float Scale { get; set; }
                    public void Enable() { }
                    public void Disable() { }
                    public void SetGamePanel(IReadOnlyList<(string Label, string Value)> rows) { }
                    public void Dispose() { }
                }

                [EngineOwnedResource]
                internal sealed class OwnedResourceFacade : IUI, IDisposable
                {
                    public bool IsEnabled => false;
                    public float Scale { get; set; }
                    public void Enable() { }
                    public void Disable() { }
                    public void SetGamePanel(IReadOnlyList<(string Label, string Value)> rows) { }
                    public void Dispose() { }
                }
            }
            namespace TKingEngine.Modules.UserInterface.Manager
            {
                internal sealed class ApiLeakingManager : IUI
                {
                    public bool IsEnabled => false;
                    public float Scale { get; set; }
                    public void Enable() { }
                    public void Disable() { }
                    public void SetGamePanel(IReadOnlyList<(string Label, string Value)> rows) { }
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("TKingEngine.Modules", source);

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == ArchitectureBoundaryAnalyzer.FacadeOwnershipId);
        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == ArchitectureBoundaryAnalyzer.FacadeBoundaryId);
        Assert.DoesNotContain(diagnostics, diagnostic =>
            diagnostic.Id == ArchitectureBoundaryAnalyzer.FacadeOwnershipId
            && diagnostic.GetMessage().Contains("OwnedResourceFacade", StringComparison.Ordinal)
        );
    }

    [Fact]
    public async Task PublicApiCannotExposeSilkNetTypesButApiAndMathematicsAreAllowed()
    {
        const string source = """
            namespace TKingEngine.API.Module.UI
            {
                public interface IUI { }
            }
            namespace TKingEngine.API
            {
                public interface ILeakingContract
                {
                    Silk.NET.Vulkan.Instance VulkanInstance { get; }
                }
                public interface IValidContract
                {
                    TKingEngine.API.Module.UI.IUI UI { get; }
                    TKingEngine.Mathematics.Albredo.Vector2.Vec2I<int> Position { get; }
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("TKingEngine.API", source);

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == ArchitectureBoundaryAnalyzer.PublicApiLeakId);
        Assert.DoesNotContain(diagnostics, diagnostic =>
            diagnostic.Id == ArchitectureBoundaryAnalyzer.PublicApiLeakId
            && diagnostic.GetMessage().Contains("IValidContract", StringComparison.Ordinal)
        );
    }

    [Fact]
    public async Task ModulesMayResolveOnlyDeclaredServiceConsumers()
    {
        const string source = """
            using TKingEngine.Core.Module;
            using TKingEngine.Core.Module.Lifecycle;
            using TKingEngine.Core.Module.Context;
            using TKingEngine.Core.Services;
            using TKingEngine.Internal.Composition;
            using TKingEngine.Modules.Window.Contracts;
            using TKingEngine.Modules.Cursor.Contracts;
            namespace TKingEngine.Modules.Window.Contracts
            {
                [ModuleContractPolicy("Window", "Input")]
                internal interface IWindowInputContract { }
            }
            namespace TKingEngine.Modules.Cursor.Contracts
            {
                [ModuleContractPolicy("Cursor", "Cursor")]
                internal interface ICursorWindowContract { }
            }
            namespace TKingEngine.Modules.Input
            {
                internal sealed class InputModule : IModule
                {
                    public string Name => "Input";
                    public ModuleDisposalAffinity DisposalAffinity => ModuleDisposalAffinity.Platform;
                    public IReadOnlyCollection<string> Dependencies => ["Window"];
                    public void Build() { }
                    public void Configure() { }
                    public void Wire(IModuleContext modules, IServiceContext services)
                    {
                        _ = modules.GetContract<IWindowInputContract>();
                        _ = modules.GetContract<ICursorWindowContract>();
                    }
                    public void Validate() { }
                    public void Activate() { }
                    public void Runtime(IRuntimeRegistry registry) { }
                    public void Shutdown() { }
                    public void Disposed() { }
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("TKingEngine.Modules", source);

        Assert.Contains(diagnostics, diagnostic =>
            diagnostic.Id == ArchitectureBoundaryAnalyzer.ServiceContractId
            && diagnostic.GetMessage().Contains("ICursorWindowContract", StringComparison.Ordinal)
        );
        Assert.DoesNotContain(diagnostics, diagnostic =>
            diagnostic.Id == ArchitectureBoundaryAnalyzer.ServiceContractId
            && diagnostic.GetMessage().Contains("IWindowInputContract", StringComparison.Ordinal)
        );
    }

    [Fact]
    public async Task BackendAndModuleContractsUseSeparateContexts()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using TKingEngine.Core.Module;
            using TKingEngine.Core.Module.Lifecycle;
            using TKingEngine.Core.Services;
            using TKingEngine.Internal.Composition;
            using TKingEngine.Modules.Window.Contracts;
            using TKingEngine.Modules.Input.Contracts;
            namespace TKingEngine.Modules.Window.Contracts
            {
                [ModuleContractPolicy("Window", "Input")]
                internal interface IWindowModuleContract { }
            }
            namespace TKingEngine.Modules.Input.Contracts
            {
                [ModuleContractPolicy("Engine", "Input")]
                internal interface IInputBackendContract { }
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
                    public void Configure(IServiceContext services)
                        => _ = services.Get<IInputBackendContract>();
                    public void Wire(IModuleContext modules, IServiceContext services)
                    {
                        _ = modules.GetContract<IWindowModuleContract>();
                        _ = services.Get<IInputBackendContract>();
                        _ = services.Get<IWindowModuleContract>();
                        _ = modules.GetContract<IInputBackendContract>();
                    }
                    public void Validate() { }
                    public void Activate() { }
                    public void Runtime(IRuntimeRegistry registry) { }
                    public void Shutdown() { }
                    public void Disposed() { }
                }
            }
            """;

        CSharpCompilation probe = CSharpCompilation.Create(
            "TKingEngine.Modules",
            [CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Preview))],
            References("TKingEngine.Modules"),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable
            )
            );
        Assert.Empty(probe.GetDiagnostics().Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("TKingEngine.Modules", source);

        Assert.Contains(diagnostics, diagnostic =>
            diagnostic.Id == ArchitectureBoundaryAnalyzer.ServiceContractId
            && diagnostic.GetMessage().Contains("module-owned contracts must be resolved through IModuleContext", StringComparison.Ordinal)
        );
        Assert.Contains(diagnostics, diagnostic =>
            diagnostic.Id == ArchitectureBoundaryAnalyzer.ServiceContractId
            && diagnostic.GetMessage().Contains("engine/backend contracts must be resolved through IServiceContext", StringComparison.Ordinal)
        );
        Assert.Contains(diagnostics, diagnostic =>
            diagnostic.Id == ArchitectureBoundaryAnalyzer.ServiceContractId
            && diagnostic.GetMessage().Contains("Configure has no service context", StringComparison.Ordinal)
        );
    }

    [Fact]
    public async Task CompositionCannotRegisterModuleContractsIntoBackendServiceRegistry()
    {
        byte[] modulesAssembly = await EmitModuleProviderAssemblyAsync();
        ImmutableArray<MetadataReference> references = References("TKingEngine.Composition")
            .Add(MetadataReference.CreateFromImage(modulesAssembly));

        const string moduleContractRegistration = """

            using TKingEngine.Core.Services;
            using TKingEngine.Modules.Window.Contracts;
            using TKingEngine.Modules.Window;
            namespace TKingEngine.Composition.Registration;
            internal sealed class ModuleRegistration
            {
                internal void Register(IServiceRegistry services, WindowModule window)
                    => services.Register<IWindowInputContract>(window);
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            "TKingEngine.Composition", moduleContractRegistration, references
            );
        Assert.Contains(diagnostics, diagnostic =>
            diagnostic.Id == ArchitectureBoundaryAnalyzer.ServiceContractId
            && diagnostic.GetMessage().Contains("module-owned contracts belong in ModuleRegistry/IModuleContext", StringComparison.Ordinal)
        );
    }

    [Fact]
    public async Task CompositionCanRegisterBackendContractsIntoBackendServiceRegistry()
    {
        const string source = """
            using TKingEngine.Core.Services;
            using TKingEngine.Internal.Composition;
            namespace TKingEngine.Modules.Test.Contracts
            {
                [ModuleContractPolicy("Engine", "Renderer")]
                internal interface IBackendProbe { }
            }
            namespace TKingEngine.Composition.Registration
            {
                internal sealed class BackendProbe : TKingEngine.Modules.Test.Contracts.IBackendProbe { }
                internal sealed class ServiceRegistration
                {
                    internal void Register(IServiceRegistry services, BackendProbe backend)
                        => services.Register<TKingEngine.Modules.Test.Contracts.IBackendProbe>(backend);
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            "TKingEngine.Composition", source, References("TKingEngine.Composition")
            );

        Assert.DoesNotContain(diagnostics, diagnostic =>
            diagnostic.Id == ArchitectureBoundaryAnalyzer.ServiceContractId
        );
    }

    [Fact]
    public async Task ModuleBackgroundWorkMustUseTheWorkerContract()
    {
        const string source = """
            using System.Threading.Tasks;
            namespace TKingEngine.Modules.Shader.HotReload;
            internal sealed class ReloadCoordinator
            {
                internal void Reload() => _ = Task.Run(() => 42);
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("TKingEngine.Modules", source);

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == ArchitectureBoundaryAnalyzer.WorkerSchedulingId);
    }

    [Fact]
    public async Task EngineWorkerPoolSubmissionIsAllowedForModuleBackgroundWork()
    {
        const string source = """

            namespace TKingEngine.Modules.Shader.HotReload;
            internal sealed class ReloadCoordinator
            {
                internal void Reload(IEngineWorkerPool workers)
                    => workers.Submit(token => 42, cancellationToken: default);
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("TKingEngine.Modules", source);

        Assert.DoesNotContain(diagnostics, diagnostic => diagnostic.Id == ArchitectureBoundaryAnalyzer.WorkerSchedulingId);
    }

    [Fact]
    public async Task DirectThreadPoolAndThreadConstructionAreRejectedInModules()
    {
        const string source = """
            using System.Threading;
            using System.Threading.Tasks;
            namespace TKingEngine.Modules.Input;
            internal sealed class BackgroundWork
            {
                internal void Start()
                {
                    _ = Task.Factory.StartNew(static () => 1);
                    ThreadPool.QueueUserWorkItem(static _ => { });
                    _ = new Thread(static () => { });
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("TKingEngine.Modules", source);

        Assert.Equal(3, diagnostics.Count(diagnostic =>
            diagnostic.Id == ArchitectureBoundaryAnalyzer.WorkerSchedulingId
        )
        );
    }

    [Fact]
    public async Task AModuleCannotDisposeAServiceOwnedByAPeerModule()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using TKingEngine.Internal.Composition;
            using TKingEngine.Core.Module;
            using TKingEngine.Core.Module.Lifecycle;
            using TKingEngine.Core.Module;
            using TKingEngine.Core.Services;
            using TKingEngine.Core.Module.Context;
            using TKingEngine.Modules.Graphics.Contracts;

            namespace TKingEngine.Modules.Graphics.Contracts
            {
                [ModuleContractPolicy("Graphics", "Renderer")]
                internal interface IGraphicsManager : IDisposable { }
            }

            namespace TKingEngine.Modules.Renderer
            {
                internal sealed class RendererModule : IModule
                {
                    public string Name => "Renderer";
                    public IReadOnlyCollection<string> Dependencies => ["Graphics"];
                    public ModuleDisposalAffinity DisposalAffinity => ModuleDisposalAffinity.Render;
                    public void Build() { }
                    public void Configure() { }
                    public void Wire(IModuleContext modules, IServiceContext services)
                        => modules.GetContract<IGraphicsManager>().Dispose();
                    public void Validate() { }
                    public void Activate() { }
                    public void Runtime(IRuntimeRegistry registry) { }
                    public void Shutdown() { }
                    public void Disposed() { }
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("TKingEngine.Modules", source);

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == ArchitectureBoundaryAnalyzer.ForeignResourceCleanupId);
    }

    [Fact]
    public async Task AModuleCannotDisposeAResourceOwnedByAModuleContextPeer()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using TKingEngine.Core.Module;
            using TKingEngine.Core.Module.Lifecycle;
            using TKingEngine.Core.Module.Context;
            using TKingEngine.Core.Services;

            namespace TKingEngine.Modules.Graphics
            {
                internal sealed class GraphicsModule : IModule
                {
                    public string Name => "Graphics";
                    public IReadOnlyCollection<string> Dependencies => Array.Empty<string>();
                    public ModuleDisposalAffinity DisposalAffinity => ModuleDisposalAffinity.Platform;
                    public OwnedGraphicsManager Manager { get; } = new();
                    public void Build() { }
                    public void Configure() { }
                    public void Wire(IModuleContext modules, IServiceContext services) { }
                    public void Validate() { }
                    public void Activate() { }
                    public void Runtime(IRuntimeRegistry registry) { }
                    public void Shutdown() { }
                    public void Disposed() { }
                }

                internal sealed class OwnedGraphicsManager : IDisposable
                {
                    public void Dispose() { }
                }
            }

            namespace TKingEngine.Modules.Renderer
            {
                internal sealed class RendererModule : IModule
                {
                    public string Name => "Renderer";
                    public IReadOnlyCollection<string> Dependencies => ["Graphics"];
                    public ModuleDisposalAffinity DisposalAffinity => ModuleDisposalAffinity.Render;
                    public void Build() { }
                    public void Configure() { }
                    public void Wire(IModuleContext modules, IServiceContext services)
                        => modules.Get<TKingEngine.Modules.Graphics.GraphicsModule>().Manager.Dispose();
                    public void Validate() { }
                    public void Activate() { }
                    public void Runtime(IRuntimeRegistry registry) { }
                    public void Shutdown() { }
                    public void Disposed() { }
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("TKingEngine.Modules", source);

        Assert.Contains(diagnostics, diagnostic =>
            diagnostic.Id == ArchitectureBoundaryAnalyzer.ForeignResourceCleanupId
        );
    }

    [Fact]
    public async Task GamesMayUseTheRootIgniterButNotOtherRootImplementations()
    {
        const string source = """
            using TKingEngine.Root;
            internal sealed class GameHost
            {
                internal System.Type Entry => typeof(EngineIgniter);
                internal System.Type Forbidden => typeof(TKingEngine.Root.EngineBootstrap);
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("CyA", source);

        Assert.Contains(diagnostics, diagnostic =>
            diagnostic.Id == ArchitectureBoundaryAnalyzer.GameBoundaryId
            && diagnostic.GetMessage().Contains("EngineBootstrap", StringComparison.Ordinal)
        );
        Assert.DoesNotContain(diagnostics, diagnostic =>
            diagnostic.Id == ArchitectureBoundaryAnalyzer.GameBoundaryId
            && diagnostic.GetMessage().Contains("EngineIgniter", StringComparison.Ordinal)
        );
    }

    [Fact]
    public async Task GameProjectCannotReferenceAnImplementationAssemblyEvenWhenUnused()
    {
        const string source = """
            namespace CyA;
            internal sealed class GameCode { }
            """;
        string corePath = Directory.EnumerateFiles(AppContext.BaseDirectory, "TKingEngine.Core.dll")
            .Single();
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            "CyA",
            source,
            References("CyA").Add(MetadataReference.CreateFromFile(corePath))
            );

        Assert.Contains(diagnostics, diagnostic =>
            diagnostic.Id == ArchitectureBoundaryAnalyzer.GameBoundaryId
            && diagnostic.Location == Location.None
            && diagnostic.GetMessage().Contains("TKingEngine.Core", StringComparison.Ordinal)
        );
    }

    [Fact]
    public async Task TechnologyTypesAreRejectedOutsideInfrastructure()
    {
        const string source = """
            namespace TKingEngine.Neutral.Graphics;
            internal sealed class LeakingGraphicsType
            {
                internal Silk.NET.Vulkan.Instance Instance { get; }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("TKingEngine.Neutral", source);

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == ArchitectureBoundaryAnalyzer.BackendLeakId);

        const string integrationLeak = """
            using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.Settings;
            namespace TKingEngine.Root;
            internal sealed class BackendSettingsLeak
            {
                internal object Settings => new VulkanSettings();
            }
            """;
        ImmutableArray<Diagnostic> integrationDiagnostics = await AnalyzeAsync("TKingEngine.Root", integrationLeak);
        Assert.Contains(integrationDiagnostics, diagnostic => diagnostic.Id == ArchitectureBoundaryAnalyzer.BackendLeakId);

        const string gameLeak = """
            namespace CyA;
            internal sealed class BackendUsage
            {
                internal System.Type VulkanType => typeof(Silk.NET.Vulkan.Instance);
            }
            """;
        string silkPath = Directory.EnumerateFiles(AppContext.BaseDirectory, "Silk.NET.Vulkan.dll").Single();
        ImmutableArray<Diagnostic> gameDiagnostics = await AnalyzeAsync(
            "CyA",
            gameLeak,
            References("CyA").Add(MetadataReference.CreateFromFile(silkPath))
            );
        Assert.Contains(gameDiagnostics, diagnostic => diagnostic.Id == ArchitectureBoundaryAnalyzer.BackendLeakId);
    }

    private static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string assemblyName, string source)
        => await AnalyzeAsync(
            assemblyName,
            source,
            References(assemblyName)
            );

    private static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(
        string                            assemblyName,
        string                            source,
        ImmutableArray<MetadataReference> references
        )
    {
        CSharpCompilation compilation = CSharpCompilation.Create(
            assemblyName,
            [CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Preview))],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable
            )
            );

        var analyzers = ImmutableArray.Create<DiagnosticAnalyzer>(
            new ModuleBoundaryAnalyzer(),
            new ArchitectureBoundaryAnalyzer()
            );

        return await compilation.WithAnalyzers(analyzers).GetAnalyzerDiagnosticsAsync();
    }

    private static ImmutableArray<MetadataReference> References(string targetAssembly)
    {
        string? trustedAssemblies = AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string;
        IEnumerable<string> platformPaths = trustedAssemblies?.Split(Path.PathSeparator)
            .Where(static path =>
            {
                try
                {
                    string name = AssemblyName.GetAssemblyName(path).Name ?? string.Empty;

                    return !name.StartsWith("TKingEngine.", StringComparison.Ordinal);
                }

                catch (BadImageFormatException)
                {
                    return false;
                }
            }
            )
            ?? [typeof(object).Assembly.Location];
        bool gameCompilation = !targetAssembly.StartsWith("TKingEngine.", StringComparison.Ordinal);
        IEnumerable<string> localPaths = Directory.EnumerateFiles(AppContext.BaseDirectory, "*.dll")
            .Where(path =>
            {
                try
                {
                    string name = AssemblyName.GetAssemblyName(path).Name ?? string.Empty;
                    if (name == targetAssembly
                        || name is "TKingEngine.Modules" or "TKingEngine.Tests")
                        return false;

                    return !gameCompilation
                        || name is "TKingEngine.API" or "TKingEngine.Mathematics" or "TKingEngine.Root";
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

    private static async Task<byte[]> EmitModuleProviderAssemblyAsync()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using System.Runtime.CompilerServices;
            using TKingEngine.API.Module.Window;
            using TKingEngine.Core.Module;
            using TKingEngine.Core.Module.Lifecycle;
            using TKingEngine.Core.Services;
            using TKingEngine.Internal.Composition;
            using TKingEngine.Internal.Window.Context.InputContext;
            [assembly: InternalsVisibleTo("TKingEngine.Composition")]
            namespace TKingEngine.Modules.Window.Contracts
            {
                [ModuleContractPolicy("Window", "Input")]
                internal interface IWindowInputContract
                {
                    WindowId WindowId { get; }
                    IWindow Window { get; }
                    IWindowInputContext GetInputContext();
                }
            }
            namespace TKingEngine.Modules.Window
            {
                internal sealed class WindowModule : IModule, TKingEngine.Modules.Window.Contracts.IWindowInputContract
                {
                    public string Name => "Window";
                    public IReadOnlyCollection<string> Dependencies => Array.Empty<string>();
                    public ModuleDisposalAffinity DisposalAffinity => ModuleDisposalAffinity.Platform;
                    public WindowId WindowId => default;
                    public IWindow Window => null!;
                    public IWindowInputContext GetInputContext() => null!;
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
                internal sealed class InputModule : IModule, TKingEngine.Modules.Window.Contracts.IWindowInputContract
                {
                    public string Name => "Input";
                    public IReadOnlyCollection<string> Dependencies => ["Window"];
                    public ModuleDisposalAffinity DisposalAffinity => ModuleDisposalAffinity.Platform;
                    public WindowId WindowId => default;
                    public IWindow Window => null!;
                    public IWindowInputContext GetInputContext() => null!;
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
            """;

        CSharpCompilation compilation = CSharpCompilation.Create(
            "TKingEngine.Modules",
            [CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Preview))],
            References("TKingEngine.Modules"),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
            );
        using var stream = new MemoryStream();
        EmitResult result = compilation.Emit(stream);
        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));

        return stream.ToArray();
    }
}
