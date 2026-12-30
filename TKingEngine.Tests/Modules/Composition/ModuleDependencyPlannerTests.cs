using Xunit;

using TKingEngine.API.Core.Game;

using TKingEngine.Composition.Module.Dependency;

using TKingEngine.Core.Module;
using TKingEngine.Core.Module.Lifecycle;
using TKingEngine.Core.Services;

namespace TKingEngine.Tests.Modules.Composition;

public sealed class ModuleDependencyPlannerTests
{
    [Fact]
    public void PrerequisitesPrecedeConsumersAndIndependentModulesKeepInputOrder()
    {
        IModule[] modules =
        [
            new TestModule(
                "Renderer",
                "Graphics",
                "Mesh",
                "Shader",
                "Texture"
                ),
            new TestModule("Graphics"),
            new TestModule("Mesh", "Graphics"),
            new TestModule("Time"),
            new TestModule("Shader"),
            new TestModule("Texture", "Graphics")
        ];

        IReadOnlyList<IModule> ordered = new ModuleDependencyPlanner().Plan(modules);

        Assert.Equal(modules.Length, ordered.Count);
        Assert.True(IndexOf("Graphics") < IndexOf("Mesh"));
        Assert.True(IndexOf("Graphics") < IndexOf("Renderer"));
        Assert.True(IndexOf("Mesh") < IndexOf("Renderer"));
        Assert.True(IndexOf("Shader") < IndexOf("Renderer"));
        Assert.True(IndexOf("Texture") < IndexOf("Renderer"));

        int IndexOf(string name) => ordered.ToList().FindIndex(module => module.Name == name);
    }

    [Fact]
    public void MissingPrerequisiteIsReportedBeforeLifecycleExecution()
    {
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
            () => new ModuleDependencyPlanner().Plan([new TestModule("Renderer", "Graphics")])
            );

        Assert.Contains(
            "unregistered module 'Graphics'",
            exception.Message,
            StringComparison.Ordinal
            );
    }

    [Fact]
    public void DependencyCyclesAreReportedWithTheirPath()
    {
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
            () => new ModuleDependencyPlanner().Plan(
            [
                new TestModule("Graphics", "Renderer"),
                new TestModule("Renderer", "Graphics")
            ]
            )
            );

        Assert.Contains(
            "Graphics -> Renderer -> Graphics",
            exception.Message,
            StringComparison.Ordinal
            );
    }

    [Fact]
    public void DuplicateModuleNamesAreRejected()
    {
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
            () => new ModuleDependencyPlanner().Plan(
            [new TestModule("Graphics"), new TestModule("Graphics")]
            )
            );

        Assert.Contains(
            "registered more than once",
            exception.Message,
            StringComparison.Ordinal
            );
    }

    [Fact]
    public void CapabilityPlanPreservesPrerequisiteOrdering()
    {
        IReadOnlyList<GameCapability> plan = new ModuleDependencyPlanner().Plan(
            new GameRequirements([GameCapability.Renderer])
            );

        Assert.Equal(
            [
                GameCapability.Window,
                GameCapability.Graphics,
                GameCapability.Mesh,
                GameCapability.Texture,
                GameCapability.Assets,
                GameCapability.Shader,
                GameCapability.Renderer
            ],
            plan
            );
    }

    private sealed class TestModule(string name, params string[] dependencies) : IModule
    {
        public string Name { get; } = name;
        public IReadOnlyCollection<string> Dependencies { get; } = dependencies;
        public ModuleDisposalAffinity DisposalAffinity => ModuleDisposalAffinity.Platform;
        public void Build()
        {
        }
        public void Configure()
        {
        }
        public void Wire(IModuleContext modules, IServiceContext services)
        {
        }
        public void Validate()
        {
        }
        public void Activate()
        {
        }
        public void Runtime(IRuntimeRegistry registry)
        {
        }
        public void Shutdown()
        {
        }
        public void Disposed()
        {
        }
    }
}
