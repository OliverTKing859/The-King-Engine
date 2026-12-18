using System.Collections.Immutable;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Emit;
using TKingEngine.Keeper;
using Xunit;

namespace TKingEngine.Test.Architecture;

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
            using TKingEngine.Core.Services;
            using TKingEngine.Internal.Composition;
            namespace TKingEngine.Modules.UserInterface
            {
                internal sealed class UIModule : IModule
                {
                    public string Name => "UserInterface";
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
            && diagnostic.GetMessage().Contains("OwnedResourceFacade", StringComparison.Ordinal));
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
            && diagnostic.GetMessage().Contains("IValidContract", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ModulesMayResolveOnlyDeclaredServiceConsumers()
    {
        const string source = """
            using TKingEngine.Core.Module;
            using TKingEngine.Core.Module.Lifecycle;
            using TKingEngine.Core.Services;
            using TKingEngine.Internal.Composition;
            using TKingEngine.Modules.Window.Contracts;
            using TKingEngine.Modules.Cursor.Contracts;
            namespace TKingEngine.Modules.Window.Contracts
            {
                [ModuleServiceContract("Window", "Input")]
                internal interface IWindowInputServices { }
            }
            namespace TKingEngine.Modules.Cursor.Contracts
            {
                [ModuleServiceContract("Cursor", "Cursor")]
                internal interface ICursorWindowServices { }
            }
            namespace TKingEngine.Modules.Input
            {
                internal sealed class InputModule : IModule
                {
                    public string Name => "Input";
                    public ModuleDisposalAffinity DisposalAffinity => ModuleDisposalAffinity.Platform;
                    public IReadOnlyCollection<string> Dependencies => ["Window"];
                    public void Build() { }
                    public void Configure(IServiceContext services) { }
                    public void Wire(IServiceContext services)
                    {
                        _ = services.Get<IWindowInputServices>();
                        _ = services.Get<ICursorWindowServices>();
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
            && diagnostic.GetMessage().Contains("ICursorWindowServices", StringComparison.Ordinal));
        Assert.DoesNotContain(diagnostics, diagnostic =>
            diagnostic.Id == ArchitectureBoundaryAnalyzer.ServiceContractId
            && diagnostic.GetMessage().Contains("IWindowInputServices", StringComparison.Ordinal));
    }

    [Fact]
    public async Task CompositionRegistersModuleServicesOnlyWithTheirDeclaredProvider()
    {
        byte[] modulesAssembly = await EmitModuleProviderAssemblyAsync();
        ImmutableArray<MetadataReference> references = References("TKingEngine.Composition")
            .Add(MetadataReference.CreateFromImage(modulesAssembly));

        const string validProvider = """

            using TKingEngine.Core.Services;
            using TKingEngine.Modules.Window.Contracts;
            using TKingEngine.Modules.Window;
            namespace TKingEngine.Composition.Registration;
            internal sealed class ModuleRegistration
            {
                internal void Register(IServiceRegistry services, WindowModule window)
                    => services.Register<IWindowInputServices>(window);
            }
            """;

        ImmutableArray<Diagnostic> validDiagnostics = await AnalyzeAsync(
            "TKingEngine.Composition", validProvider, references);
        Assert.DoesNotContain(validDiagnostics, diagnostic =>
            diagnostic.Id == ArchitectureBoundaryAnalyzer.ServiceContractId);

        const string wrongProvider = """

            using TKingEngine.Core.Services;
            using TKingEngine.Modules.Window.Contracts;
            using TKingEngine.Modules.Input;
            namespace TKingEngine.Composition.Registration;
            internal sealed class ModuleRegistration
            {
                internal void Register(IServiceRegistry services, InputModule input)
                    => services.Register<IWindowInputServices>(input);
            }
            """;

        CSharpCompilation providerProbe = CSharpCompilation.Create(
            "TKingEngine.Composition",
            [CSharpSyntaxTree.ParseText(wrongProvider, new CSharpParseOptions(LanguageVersion.Preview))],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        Assert.Empty(providerProbe.GetDiagnostics().Where(static diagnostic =>
            diagnostic.Severity == DiagnosticSeverity.Error));

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            "TKingEngine.Composition", wrongProvider, references);

        Assert.Contains(diagnostics, diagnostic =>
            diagnostic.Id == ArchitectureBoundaryAnalyzer.ServiceContractId
            && diagnostic.GetMessage().Contains("registered instance belongs to 'Input'", StringComparison.Ordinal));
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
            diagnostic.Id == ArchitectureBoundaryAnalyzer.WorkerSchedulingId));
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
            using TKingEngine.Modules.Graphics.Contracts;

            namespace TKingEngine.Modules.Graphics.Contracts
            {
                [ModuleServiceContract("Graphics", "Renderer")]
                internal interface IGraphicsManager : IDisposable { }
            }

            namespace TKingEngine.Modules.Renderer
            {
                internal sealed class RendererModule : IModule
                {
                    public string Name => "Renderer";
                    public IReadOnlyCollection<string> Dependencies => Array.Empty<string>();
                    public ModuleDisposalAffinity DisposalAffinity => ModuleDisposalAffinity.Render;
                    public void Build() { }
                    public void Configure(IServiceContext services) { }
                    public void Wire(IServiceContext services)
                        => services.Get<IGraphicsManager>().Dispose();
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
    public async Task GamesMayUseTheRootIgniterButNotOtherRootImplementations()
    {
        const string source = """
            using TKingEngine.Root;
            internal sealed class GameHost
            {
                internal System.Type Entry => typeof(EngineIgniter);
                internal System.Type Forbidden => typeof(TKingEngine.Root.Logging.EngineLoggingFactory);
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("CyA", source);

        Assert.Contains(diagnostics, diagnostic =>
            diagnostic.Id == ArchitectureBoundaryAnalyzer.GameBoundaryId
            && diagnostic.GetMessage().Contains("EngineLoggingFactory", StringComparison.Ordinal));
        Assert.DoesNotContain(diagnostics, diagnostic =>
            diagnostic.Id == ArchitectureBoundaryAnalyzer.GameBoundaryId
            && diagnostic.GetMessage().Contains("EngineIgniter", StringComparison.Ordinal));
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
            References("CyA").Add(MetadataReference.CreateFromFile(corePath)));

        Assert.Contains(diagnostics, diagnostic =>
            diagnostic.Id == ArchitectureBoundaryAnalyzer.GameBoundaryId
            && diagnostic.Location == Location.None
            && diagnostic.GetMessage().Contains("TKingEngine.Core", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TechnologyTypesAreRejectedOutsideInfrastructure()
    {
        const string source = """
            namespace TKingEngine.Graphics;
            internal sealed class LeakingGraphicsType
            {
                internal Silk.NET.Vulkan.Instance Instance { get; }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("TKingEngine.Graphics", source);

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
            References("CyA").Add(MetadataReference.CreateFromFile(silkPath)));
        Assert.Contains(gameDiagnostics, diagnostic => diagnostic.Id == ArchitectureBoundaryAnalyzer.BackendLeakId);
    }

    private static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string assemblyName, string source)
        => await AnalyzeAsync(assemblyName, source, References(assemblyName));

    private static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(
        string assemblyName,
        string source,
        ImmutableArray<MetadataReference> references)
    {
        CSharpCompilation compilation = CSharpCompilation.Create(
            assemblyName,
            [CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Preview))],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));

        var analyzers = ImmutableArray.Create<DiagnosticAnalyzer>(
            new ModuleBoundaryAnalyzer(),
            new ArchitectureBoundaryAnalyzer());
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
            })
            ?? [typeof(object).Assembly.Location];
        bool gameCompilation = !targetAssembly.StartsWith("TKingEngine.", StringComparison.Ordinal);
        IEnumerable<string> localPaths = Directory.EnumerateFiles(AppContext.BaseDirectory, "*.dll")
            .Where(path =>
            {
                try
                {
                    string name = AssemblyName.GetAssemblyName(path).Name ?? string.Empty;
                    if (name == targetAssembly
                        || name is "TKingEngine.Modules" or "TKingEngine.Test")
                        return false;
                    return !gameCompilation
                        || name is "TKingEngine.API" or "TKingEngine.Mathematics" or "TKingEngine.Root";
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
                [ModuleServiceContract("Window", "Input")]
                internal interface IWindowInputServices
                {
                    WindowId WindowId { get; }
                    IWindow Window { get; }
                    IWindowInputContext GetInputContext();
                }
            }
            namespace TKingEngine.Modules.Window
            {
                internal sealed class WindowModule : IModule, TKingEngine.Modules.Window.Contracts.IWindowInputServices
                {
                    public string Name => "Window";
                    public IReadOnlyCollection<string> Dependencies => Array.Empty<string>();
                    public ModuleDisposalAffinity DisposalAffinity => ModuleDisposalAffinity.Platform;
                    public WindowId WindowId => default;
                    public IWindow Window => null!;
                    public IWindowInputContext GetInputContext() => null!;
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
                internal sealed class InputModule : IModule, TKingEngine.Modules.Window.Contracts.IWindowInputServices
                {
                    public string Name => "Input";
                    public IReadOnlyCollection<string> Dependencies => ["Window"];
                    public ModuleDisposalAffinity DisposalAffinity => ModuleDisposalAffinity.Platform;
                    public WindowId WindowId => default;
                    public IWindow Window => null!;
                    public IWindowInputContext GetInputContext() => null!;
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
            """;

        CSharpCompilation compilation = CSharpCompilation.Create(
            "TKingEngine.Modules",
            [CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Preview))],
            References("TKingEngine.Modules"),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var stream = new MemoryStream();
        EmitResult result = compilation.Emit(stream);
        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));
        return stream.ToArray();
    }
}
