using System.Collections.Immutable;
using System.Reflection;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Emit;

using Xunit;

using TKingEngine.Keeper;

namespace TKingEngine.Tests.Architecture;

public sealed class LayerConcordanceAnalyzerTests
{
    // ════════════════════════════════════════════════════════════════════════════════
    // TKE019 — LAYER DEPENDENCY DIRECTION
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task CoreCannotReferenceModuleOwnedTypes()
    {
        byte[] modulesAssembly = await EmitHelperAssemblyAsync("TKingEngine.Modules", """
            namespace TKingEngine.Modules.Window
            {
                public sealed class WindowManager { }
            }
            """
        );

        var references = References().Add(MetadataReference.CreateFromImage(modulesAssembly));
        const string source = """
            namespace TKingEngine.Core.Loop;
            internal sealed class EngineLoop
            {
                internal void Use(TKingEngine.Modules.Window.WindowManager manager) { }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            "TKingEngine.Core",
            source,
            references
            );

        Assert.Contains(diagnostics, diagnostic =>
            diagnostic.Id == LayerConcordanceAnalyzer.LayerDependencyId
            && diagnostic.Severity == DiagnosticSeverity.Error
        );
    }

    [Fact]
    public async Task ModulesCannotReferenceRootTypes()
    {
        byte[] rootAssembly = await EmitHelperAssemblyAsync("TKingEngine.Root", """
            namespace TKingEngine.Root
            {
                public sealed class EngineBootstrap { }
            }
            """
        );

        var references = References().Add(MetadataReference.CreateFromImage(rootAssembly));
        const string source = """
            namespace TKingEngine.Modules.Input;
            internal sealed class InputManager
            {
                internal void Use(TKingEngine.Root.EngineBootstrap bootstrap) { }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            "TKingEngine.Modules",
            source,
            references
            );

        Assert.Contains(diagnostics, diagnostic =>
            diagnostic.Id == LayerConcordanceAnalyzer.LayerDependencyId
            && diagnostic.Severity == DiagnosticSeverity.Error
        );
    }

    [Fact]
    public async Task CompositionMayReferenceModulesAndCoreForEngineAssembly()
    {
        byte[] modulesAssembly = await EmitHelperAssemblyAsync("TKingEngine.Modules", """
            namespace TKingEngine.Modules.Window;
            public sealed class WindowModule { }
            """
        );
        byte[] coreAssembly = await EmitHelperAssemblyAsync("TKingEngine.Core", """
            namespace TKingEngine.Core.Orchestrator;
            public sealed class EngineOrchestrator { }
            """
        );

        var references = References()
            .Add(MetadataReference.CreateFromImage(modulesAssembly))
            .Add(MetadataReference.CreateFromImage(coreAssembly));
        const string source = """
            namespace TKingEngine.Composition.Registration;
            internal sealed class EngineComposition
            {
                internal void Register(
                    TKingEngine.Modules.Window.WindowModule window,
                    TKingEngine.Core.Orchestrator.EngineOrchestrator orchestrator) { }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            "TKingEngine.Composition", source, references
            );

        Assert.DoesNotContain(diagnostics, diagnostic =>
            diagnostic.Id == LayerConcordanceAnalyzer.LayerDependencyId
        );
    }

    [Fact]
    public async Task RootCannotReferenceModulesGraphicsOrCoreTypes()
    {
        byte[] modulesAssembly = await EmitHelperAssemblyAsync("TKingEngine.Modules", """
            namespace TKingEngine.Modules.Window;
            public sealed class WindowModule { }
            """
        );
        byte[] graphicsAssembly = await EmitHelperAssemblyAsync("TKingEngine.Neutral", """
            namespace TKingEngine.Neutral.Graphics.Device;
            public sealed class GraphicsDevice { }
            """
        );
        byte[] coreAssembly = await EmitHelperAssemblyAsync("TKingEngine.Core", """
            namespace TKingEngine.Core.Loop;
            public sealed class EngineLoop { }
            """
        );

        var references = References()
            .Add(MetadataReference.CreateFromImage(modulesAssembly))
            .Add(MetadataReference.CreateFromImage(graphicsAssembly))
            .Add(MetadataReference.CreateFromImage(coreAssembly));
        const string source = """
            namespace TKingEngine.Root;
            internal sealed class EngineIgniter
            {
                internal void Use(
                    TKingEngine.Modules.Window.WindowModule module,
                    TKingEngine.Neutral.Graphics.Device.GraphicsDevice graphics,
                    TKingEngine.Core.Loop.EngineLoop loop) { }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            "TKingEngine.Root",
            source,
            references
            );

        string[] forbiddenTargets = diagnostics
            .Where(diagnostic => diagnostic.Id == LayerConcordanceAnalyzer.LayerDependencyId)
            .Select(diagnostic => diagnostic.GetMessage())
            .Select(message => new[] { "TKingEngine.Modules", "TKingEngine.Neutral", "TKingEngine.Core" }
                .Single(assembly => message.Contains(assembly, StringComparison.Ordinal))
            )
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(
            new[] { "TKingEngine.Core", "TKingEngine.Modules", "TKingEngine.Neutral" },
            forbiddenTargets.Order(StringComparer.Ordinal)
            );
    }

    [Fact]
    public async Task CoreMayReferenceAllowedLowerLayers()
    {
        // ═══ ✅ TKingEngine. Internal is part of the reviewed Core dependency set.
        const string source = """
            namespace TKingEngine.Core.Loop;
            internal sealed class EngineLoop
            {
                internal void Use(TKingEngine.Internal.Input.Sink.PlatformInputEvent inputEvent) { }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            "TKingEngine.Core",
            source,
            References()
            );

        Assert.DoesNotContain(diagnostics, diagnostic =>
            diagnostic.Id == LayerConcordanceAnalyzer.LayerDependencyId
        );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE020 — ASSEMBLY / NAMESPACE CONCORDANCE
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task ForeignNamespaceInsideInfrastructureIsAnError()
    {
        const string source = """
            namespace TKingEngine.Composition.Services.Foreign;
            internal interface IUnbridgedBackend { }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            "TKingEngine.Infrastructure",
            source,
            References()
            );

        Assert.Contains(diagnostics, diagnostic =>
            diagnostic.Id == LayerConcordanceAnalyzer.NamespaceConcordanceId
            && diagnostic.Severity == DiagnosticSeverity.Error
        );
    }

    [Fact]
    public async Task OwnNamespaceIsAllowed()
    {
        const string source = """
            namespace TKingEngine.Infrastructure.Input.Backend;
            internal interface IInputBackend { }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            "TKingEngine.Infrastructure",
            source,
            References()
            );

        Assert.DoesNotContain(diagnostics, diagnostic =>
            diagnostic.Id == LayerConcordanceAnalyzer.NamespaceConcordanceId
        );
    }



    [Fact]
    public async Task ForeignNamespaceInAnyEngineAssemblyIsAnError()
    {
        // ═══ 🏷️ The concordance gate covers every engine assembly, not only the ones with a
        // ═══ TKE019 dependency entry — Keeper included.
        const string source = """
            namespace TKingEngine.SomeForeign.Place;
            internal sealed class StrayAnalyzerType { }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            "TKingEngine.Keeper",
            source,
            References()
            );

        Assert.Contains(diagnostics, diagnostic =>
            diagnostic.Id == LayerConcordanceAnalyzer.NamespaceConcordanceId
            && diagnostic.Severity == DiagnosticSeverity.Error
        );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPERS
    // ════════════════════════════════════════════════════════════════════════════════
    private static async Task<byte[]> EmitHelperAssemblyAsync(string assemblyName, string source)
    {
        CSharpCompilation compilation = CreateCompilation(
            assemblyName,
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
        var analyzer = new LayerConcordanceAnalyzer();

        return await compilation
            .WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(analyzer))
            .GetAnalyzerDiagnosticsAsync();
    }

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
