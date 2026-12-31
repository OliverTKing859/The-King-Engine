using Xunit;

using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Source.Dependencies;
using TKingEngine.Internal.Shader.Source.Diagnostics;
using TKingEngine.Internal.Shader.Source.Processing;
using TKingEngine.Internal.Shader.Source.References;
using TKingEngine.Internal.Shader.Source.Resolution;
using TKingEngine.Internal.Shader.Source.Results;

using TKingEngine.Modules.Shader.Source;

namespace TKingEngine.Tests.Modules.Shader.Source;

public sealed class ShaderSourceProcessingTests
{
    [Fact]
    public void Processing_ExpandsNestedIncludesAndBuildsTransitiveGraph()
    {
        var resolver = new MemorySourceResolver(
            CreateSource("game://shaders/root.vert", "#version 450\n#include \"common.glsl\"\nvoid main(){}"),
            CreateSource("game://shaders/common.glsl", "#include \"math.glsl\"\nvec4 common();"),
            CreateSource("game://shaders/math.glsl", "vec4 math();")
            );
        var service = CreateService(resolver);

        IShaderSourceProcessingResult result = service.Process(
            new ShaderSourceReference("game://shaders/root.vert", ShaderSourceReferenceKind.Root)
            );

        Assert.True(result.Succeeded);
        Assert.Equal(ShaderSourceUnitKind.Raw, result.RawRootSource.Kind);
        Assert.Equal(ShaderSourceUnitKind.Processed, result.ProcessedRootSource.Kind);
        Assert.Contains("vec4 math();", result.ProcessedRootSource.Content);
        Assert.Contains("vec4 common();", result.ProcessedRootSource.Content);
        Assert.Equal(2, result.Dependencies.GetTransitiveDependencies(result.RawRootSource.Id).Count);
        Assert.Equal(3, result.Dependencies.Nodes.Count);
        Assert.Equal(2, result.Dependencies.Edges.Count);
    }

    [Fact]
    public void Processing_PreservesIncludeAndImportKindsAndMultipleEdges()
    {
        var shared = CreateSource("game://shaders/shared.glsl", "vec4 shared();");
        var root = CreateSource(
            "game://shaders/root.vert",
            "#include \"shared.glsl\"\n#import \"shared.glsl\"\nvoid main(){}"
            );
        var resolver = new MemorySourceResolver(root, shared);

        IShaderSourceProcessingResult result = CreateService(resolver).Process(
            new ShaderSourceReference("game://shaders/root.vert", ShaderSourceReferenceKind.Root)
            );

        Assert.True(result.Succeeded);
        Assert.Equal(2, result.Dependencies.Edges.Count);
        Assert.Contains(result.Dependencies.Edges,
            edge => edge.Reference.Kind == ShaderSourceReferenceKind.Include
        );
        Assert.Contains(result.Dependencies.Edges,
            edge => edge.Reference.Kind == ShaderSourceReferenceKind.Import
        );
        Assert.Single(result.Dependencies.Nodes,
            node => node.Asset.Value == "game://shaders/shared.glsl"
        );
    }

    [Fact]
    public void Processing_DetectsCyclesAndReturnsErrorDiagnostics()
    {
        var resolver = new MemorySourceResolver(
            CreateSource("game://shaders/a.glsl", "#include \"b.glsl\""),
            CreateSource("game://shaders/b.glsl", "#include \"a.glsl\"")
            );

        IShaderSourceProcessingResult result = CreateService(resolver).Process(
            new ShaderSourceReference("game://shaders/a.glsl", ShaderSourceReferenceKind.Root)
            );

        Assert.False(result.Succeeded);
        Assert.NotEmpty(result.Dependencies.Cycles);
        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Code == "CyclicDependency");
        Assert.Contains(result.Dependencies.Edges,
            edge => edge.Status == ShaderDependencyResolutionStatus.CycleDetected
        );
    }

    [Fact]
    public void Processing_ReportsMissingDependenciesWithoutLosingRootIdentity()
    {
        var resolver = new MemorySourceResolver(
            CreateSource("game://shaders/root.vert", "#include \"missing.glsl\"\nvoid main(){}")
            );

        IShaderSourceProcessingResult result = CreateService(resolver).Process(
            new ShaderSourceReference("game://shaders/root.vert", ShaderSourceReferenceKind.Root)
            );

        Assert.False(result.Succeeded);
        Assert.Equal("game://shaders/root.vert", result.RootAsset.LogicalPath);
        Assert.Contains(result.Dependencies.Edges,
            edge => edge.Status == ShaderDependencyResolutionStatus.Missing && edge.Target is null
        );
        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Code == "SourceResolutionFailed");
    }

    private static ShaderSourceProcessingService CreateService(MemorySourceResolver resolver)
        => new(
            resolver,
            new ShaderSourceProcessorRegistry(
                new IShaderSourceProcessor[] { new GlslShaderSourceProcessor() }
                )
            );

    private static ShaderSourceUnit CreateSource(string path, string content)
    {
        var asset = new ShaderSourceAsset(
            new ShaderSourceAssetId(path),
            path,
            "GLSL",
            path[..path.IndexOf("://", StringComparison.Ordinal)]
            );

        return new ShaderSourceUnit(
            new ShaderSourceUnitId($"raw:{path}"),
            asset.Id,
            "GLSL",
            content,
            format: "GLSL"
            );
    }

    private sealed class MemorySourceResolver : IShaderSourceResolver
    {
        private readonly IReadOnlyDictionary<string, ShaderSourceUnit> _sources;

        public MemorySourceResolver(params ShaderSourceUnit[] sources)
            => _sources = sources.ToDictionary(
                source => source.SourceAsset.Value,
                StringComparer.OrdinalIgnoreCase
                );

        public ShaderSourceResolution Resolve(
            ShaderSourceReference          reference,
            ShaderSourceResolutionContext? context = null
            )
        {
            string logicalPath = reference.Value;
            if (!logicalPath.Contains("://", StringComparison.Ordinal))
            {
                if (context is null)
                    return ShaderSourceResolution.Failure(new[]
                    {
                        new ShaderSourceDiagnostic(
                            ShaderSourceDiagnosticSeverity.Error,
                            "Missing source context.",
                            Code: "MissingSourceContext"
                            )
                    }
                    );

                string parent = context.ParentLogicalPath;
                int slash = parent.LastIndexOf('/');
                logicalPath = (slash < 0 ? string.Empty : parent[..(slash + 1)]) + logicalPath;
            }

            if (!_sources.TryGetValue(logicalPath, out ShaderSourceUnit? source))
                return ShaderSourceResolution.Failure(new[]
                {
                    new ShaderSourceDiagnostic(
                        ShaderSourceDiagnosticSeverity.Error,
                        $"Source '{logicalPath}' was not found.",
                        Code: "SourceResolutionFailed"
                        )
                }
                );

            var asset = new ShaderSourceAsset(
                source.SourceAsset,
                logicalPath,
                source.Language,
                logicalPath[..logicalPath.IndexOf("://", StringComparison.Ordinal)]
                );

            return ShaderSourceResolution.Success(asset, source);
        }
    }
}
