using Xunit;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Infrastructure.Logger.Level;

using TKingEngine.Core.Module;
using TKingEngine.Core.Module.Lifecycle;
using TKingEngine.Core.Orchestrator;
using TKingEngine.Core.Services;

namespace TKingEngine.Tests.Architecture;

public sealed class EngineOrchestratorLifecycleTests
{
    [Fact]
    public void PhaseOrderIsMandatory()
    {
        var orchestrator = EngineOrchestrator.Create(new TestLogger());
        orchestrator.Register(new FirstRecordingModule("module", []));

        Assert.Throws<InvalidOperationException>(orchestrator.RunConfigurePhase);
    }

    [Fact]
    public void FailedPhaseRollsBackShutdownAndPlatformOwnedResourcesInReverseOrder()
    {
        List<string> calls = [];
        var orchestrator = EngineOrchestrator.Create(new TestLogger());
        orchestrator.Register(new FirstRecordingModule("first", calls));
        orchestrator.Register(new SecondRecordingModule(
            "second",
            calls,
            failConfigure: true
            )
        );

        Assert.Throws<InvalidOperationException>(() =>
        {
            orchestrator.RunBuildPhase();
            orchestrator.RunConfigurePhase();
        }
        );

        Assert.Equal(
            ["build:first", "build:second", "configure:first", "configure:second",
             "shutdown:second", "shutdown:first", "disposed:second", "disposed:first"],
            calls
            );
    }

    private abstract class RecordingModule : IModule
    {
        private readonly List<string> _calls;
        private readonly bool         _failConfigure;

        public string Name { get; }
        public ModuleDisposalAffinity DisposalAffinity => ModuleDisposalAffinity.Platform;
        public IReadOnlyCollection<string> Dependencies => Array.Empty<string>();

        public RecordingModule(
            string       name,
            List<string> calls,
            bool         failConfigure = false
            )
        {
            Name           = name;
            _calls         = calls;
            _failConfigure = failConfigure;
        }
        public void Build() => _calls.Add($"build:{Name}");
        public void Configure()
        {
            _calls.Add($"configure:{Name}");
            if (_failConfigure)
                throw new InvalidOperationException(
                    "intentional configure failure"
                    );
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
        public void Shutdown() => _calls.Add($"shutdown:{Name}");
        public void Disposed() => _calls.Add($"disposed:{Name}");
    }

    private sealed class FirstRecordingModule(string name, List<string> calls)
        : RecordingModule(name, calls);

    private sealed class SecondRecordingModule(
        string       name,
        List<string> calls,
        bool         failConfigure = false
        )
        : RecordingModule(name, calls, failConfigure);

    private sealed class TestLogger : ILogger
    {
        public LogLevel MinimumLevel { get; set; } = LogLevel.Trace;
        public bool IsEnableDebug { get; set; }
        public void Trace(
            LogCategory category,
            string      context,
            string      message
            )
        {
        }
        public void Debug(
            LogCategory category,
            string      context,
            string      message
            )
        {
        }
        public void Info(
            LogCategory category,
            string      context,
            string      message
            )
        {
        }
        public void Warn(
            LogCategory category,
            string      context,
            string      message
            )
        {
        }
        public void Error(
            LogCategory category,
            string      context,
            string      message
            )
        {
        }
        public void Error(
            LogCategory category,
            string      context,
            string      message,
            Exception   exception
            )
        {
        }
        public void Fatal(
            LogCategory category,
            string      context,
            string      message
            )
        {
        }
        public void Fatal(
            LogCategory category,
            string      context,
            string      message,
            Exception   exception
            )
        {
        }
        public void EnableCategory(string category)
        {
        }
        public void DisableCategory(string category)
        {
        }
        public void Enable(string category, LogLevel level)
        {
        }
        public void Disable(string category, LogLevel level)
        {
        }
        public bool IsEnabled(LogCategory category, LogLevel level)
            => MinimumLevel <= level && !(level == LogLevel.Debug && !IsEnableDebug);

        public bool IsTraceEnabled(LogCategory category) => IsEnabled(category, LogLevel.Trace);

        public bool IsDebugEnabled(LogCategory category) => IsEnabled(category, LogLevel.Debug);
    }
}
