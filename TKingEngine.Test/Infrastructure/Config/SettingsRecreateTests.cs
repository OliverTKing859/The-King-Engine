using System.Collections.Generic;
using TKingEngine.API.Module.Window;
using TKingEngine.Composition.Configuration.Diff;
using TKingEngine.Composition.Configuration.Mapping;
using TKingEngine.Composition.Configuration.Runtime;
using TKingEngine.Composition.Configuration.Validation;
using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Window.Config;
using TKingEngine.Root.Engine.Composition.Reload;
using Xunit;

namespace TKingEngine.Test.Infrastructure.Config;

public sealed class SettingsRecreateTests
{
    [Fact]
    public void GroupsChangesForOneSubsystemIntoOneRequest()
    {
        var handler = new RecordingHandler(SettingsApplyStatus.Applied);
        var router = new SettingsRecreateRouter(new[] { handler });
        RuntimeSettingsState candidate = CreateState(2560, 1440);
        var changes = new[]
        {
            new SettingsChange("Graphics.SomeSetting", 1, 2),
            new SettingsChange("Graphics.OtherSetting", false, true)
        };

        SettingsApplyResult result = router.Route(
            candidate,
            new SettingsDiff(hasPrevious: true, changes));

        Assert.Equal(SettingsApplyStatus.Applied, result.Status);
        Assert.Single(handler.Requests);
        Assert.Equal(2, handler.Requests[0].Changes.Count);
    }

    [Fact]
    public void MissingHandlerDoesNotPretendRecreationSucceeded()
    {
        var router = new SettingsRecreateRouter(
            System.Array.Empty<ISettingsRecreateHandler>());

        SettingsApplyResult result = router.Route(
            CreateState(2560, 1440),
            new SettingsDiff(
                hasPrevious: true,
                new[] { new SettingsChange("Graphics.SomeSetting", 1, 2) }));

        Assert.Equal(SettingsApplyStatus.RequiresRecreate, result.Status);
    }

    [Fact]
    public void FailedRecreationIsReturnedToThePipeline()
    {
        var handler = new RecordingHandler(SettingsApplyStatus.Failed);
        var router = new SettingsRecreateRouter(new[] { handler });

        SettingsApplyResult result = router.Route(
            CreateState(2560, 1440),
            new SettingsDiff(
                hasPrevious: true,
                new[] { new SettingsChange("Graphics.SomeSetting", 1, 2) }));

        Assert.Equal(SettingsApplyStatus.Failed, result.Status);
        Assert.Single(handler.Requests);
    }

    private static RuntimeSettingsState CreateState(int width, int height)
    {
        var mapped = new MappedEngineSettings(
            new WindowConfig
            {
                Width = width,
                Height = height,
                Mode = WindowMode.Windowed
            },
            new GraphicsConfig());

        return RuntimeSettingsStateFactory.Create(
            new ValidatedEngineSettings(mapped));
    }

    private sealed class RecordingHandler : ISettingsRecreateHandler
    {
        public RecordingHandler(SettingsApplyStatus status)
        {
            Status = status;
        }

        public SettingsApplyStatus Status { get; }

        public List<SettingsRecreateRequest> Requests { get; } = new();

        public bool CanHandle(IReadOnlyList<SettingsChange> changes)
            => changes.Count > 0
                && changes[0].Path.StartsWith("Graphics.");

        public SettingsApplyResult Recreate(SettingsRecreateRequest request)
        {
            Requests.Add(request);
            return new SettingsApplyResult(Status);
        }
    }
}
