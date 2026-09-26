using TKingEngine.API.Core.Game;
using TKingEngine.API.Module.Config;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Window;
using TKingEngine.Internal.Window.Config;
using EngineWindowConfig = TKingEngine.Internal.Window.Config.WindowConfig;
using TKingEngine.Modules.Window.Config.State;
using TKingEngine.Modules.Window.Platform;

namespace TKingEngine.Modules.Window.Config;

/// <summary>Owns Window desired-state interpretation and apply decisions.</summary>
internal sealed class WindowConfigurationService
{
    private readonly ILogger logger;
    private readonly Func<IConfig> configurationProvider;
    private readonly Action<string, IReadOnlyDictionary<string, object?>>? persist;
    private readonly EngineWindowConfig defaults;
    private Func<WindowMode, bool>? applyMode;
    private WindowPlatformCommandQueue? platformCommands;

    public WindowConfigState State { get; } = new();

    public WindowConfigurationService(
        ILogger logger,
        Func<IConfig> configurationProvider,
        EngineWindowConfig defaults,
        Action<string, IReadOnlyDictionary<string, object?>>? persist = null)
    {
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        this.configurationProvider = configurationProvider
            ?? throw new ArgumentNullException(nameof(configurationProvider));
        this.defaults = defaults ?? throw new ArgumentNullException(nameof(defaults));
        this.persist = persist;
    }

    public EngineWindowConfig Prepare()
    {
        string title = defaults.Title;
        int width = defaults.Width;
        int height = defaults.Height;
        bool resizable = defaults.Resizable;
        WindowMode mode = defaults.Mode;

        if (configurationProvider().TryGet<IGameConfiguration>(
                out IGameConfiguration? configuration)
            && configuration is not null)
        {
            if (configuration.TryGet("Window", "Title", out string? configuredTitle)
                && configuredTitle is not null)
                title = configuredTitle;
            if (configuration.TryGet("Window", "Width", out int configuredWidth))
                width = configuredWidth;
            if (configuration.TryGet("Window", "Height", out int configuredHeight))
                height = configuredHeight;
            if (configuration.TryGet("Window", "Resizable", out bool configuredResizable))
                resizable = configuredResizable;
            if (configuration.TryGet("Window", "Mode", out string? modeName)
                && Enum.TryParse(modeName, ignoreCase: true, out WindowMode parsedMode))
                mode = parsedMode;
        }

        State.Set(title, width, height, resizable, mode);
        return new EngineWindowConfig
        {
            Title = State.Title,
            Width = State.Width,
            Height = State.Height,
            Resizable = State.Resizable,
            Mode = State.Mode
        };
    }

    public void BindTransition(Func<WindowMode, bool> applyMode)
        => this.applyMode = applyMode ?? throw new ArgumentNullException(nameof(applyMode));

    public void BindPlatformCommands(WindowPlatformCommandQueue platformCommands)
        => this.platformCommands = platformCommands
            ?? throw new ArgumentNullException(nameof(platformCommands));

    public void Activate()
    {
        try
        {
            if (applyMode is null)
                throw new InvalidOperationException(
                    "The window transition has not been wired.");

            // The configuration is desired state. The transition owns the
            // runtime apply and commits its runtime state only on success.
            bool applied = applyMode(State.Mode);
            if (!applied && State.Mode != WindowMode.Windowed)
                throw new InvalidOperationException(
                    $"The window mode '{State.Mode}' could not be applied.");

            logger.Info(
                LogCategory.Window,
                nameof(WindowConfigurationService),
                $"Initial window configuration applied: mode={State.Mode}.");
        }
        catch (Exception exception)
        {
            logger.Error(
                LogCategory.Window,
                nameof(WindowConfigurationService),
                "Failed to apply window configuration.",
                exception);
            throw;
        }
    }

    public bool ApplyExternalConfiguration(IGameConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        string? title = null;
        int? width = null;
        int? height = null;
        bool? resizable = null;
        WindowMode? mode = null;

        if (configuration.TryGet("Window", "Title", out string? configuredTitle)
            && configuredTitle is not null)
            title = configuredTitle;
        if (configuration.TryGet("Window", "Width", out int configuredWidth))
            width = configuredWidth;
        if (configuration.TryGet("Window", "Height", out int configuredHeight))
            height = configuredHeight;
        if (configuration.TryGet("Window", "Resizable", out bool configuredResizable))
            resizable = configuredResizable;
        if (configuration.TryGet("Window", "Mode", out string? modeName)
            && !string.IsNullOrWhiteSpace(modeName))
        {
            if (!Enum.TryParse(modeName, ignoreCase: true, out WindowMode parsedMode))
            {
                logger.Warn(LogCategory.Window, nameof(WindowConfigurationService),
                    "Window configuration reload contained an invalid mode.");
                return false;
            }

            mode = parsedMode;
        }

        var request = new WindowSettingsChange
        {
            Title = title,
            Width = width,
            Height = height,
            Resizable = resizable,
            Mode = mode
        };

        if (platformCommands is not null)
            return platformCommands.RequestExternalConfiguration(request);

        return ApplyExternalConfigurationOnPlatform(request);
    }

    internal bool ApplyExternalConfigurationOnPlatform(WindowSettingsChange request)
    {
        try
        {
            var candidate = new WindowConfigState();
            candidate.Set(
                request.Title ?? State.Title,
                request.Width ?? State.Width,
                request.Height ?? State.Height,
                request.Resizable ?? State.Resizable,
                request.Mode ?? State.Mode);

            if (applyMode is null)
                return false;

            if (candidate.Mode != State.Mode && !applyMode(candidate.Mode))
                return false;

            State.Set(candidate.Title, candidate.Width, candidate.Height,
                candidate.Resizable, candidate.Mode);
            return true;
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory.Window, nameof(WindowConfigurationService),
                "Failed to apply window configuration.", exception);
            return false;
        }
    }

    public RuntimeSettingsChangeResult ApplyRuntimeSettings(WindowSettingsChange change)
        => platformCommands is not null
            ? platformCommands.RequestRuntimeSettings(change)
            : ApplyRuntimeSettingsOnPlatform(change);

    internal RuntimeSettingsChangeResult ApplyRuntimeSettingsOnPlatform(WindowSettingsChange change)
    {
        if (!change.HasChanges || change.Mode is null)
            return new(RuntimeSettingsChangeStatus.Unhandled);
        if (change.Width is not null || change.Height is not null
            || change.Resizable is not null || change.Title is not null)
            return new(RuntimeSettingsChangeStatus.Unhandled,
                "Only WindowMode has a runtime apply owner.");

        try
        {
            if (applyMode is null || !applyMode(change.Mode.Value))
                return new(RuntimeSettingsChangeStatus.NoChange);

            State.Set(State.Title, State.Width, State.Height,
                State.Resizable, change.Mode.Value);
            logger.Info(LogCategory.Window, nameof(WindowConfigurationService),
                $"Window configuration applied successfully: mode={change.Mode.Value}.");
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory.Window, nameof(WindowConfigurationService),
                "Failed to apply window configuration.", exception);
            return new(RuntimeSettingsChangeStatus.Failed, exception.Message);
        }

        try
        {
            persist?.Invoke("Window", new Dictionary<string, object?>
            {
                ["Mode"] = change.Mode.Value.ToString()
            });
            logger.Info(LogCategory.Window, nameof(WindowConfigurationService),
                "Window configuration persisted successfully.");
            return new(RuntimeSettingsChangeStatus.Applied);
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory.Window, nameof(WindowConfigurationService),
                "Window configuration was applied successfully, but persistence failed.",
                exception);
            return new(RuntimeSettingsChangeStatus.PersistenceFailed, exception.Message);
        }
    }

    private bool ApplyMode(WindowMode mode, bool shouldPersist)
    {
        if (applyMode is null || !applyMode(mode))
            return false;

        State.Set(State.Title, State.Width, State.Height, State.Resizable, mode);
        if (shouldPersist)
            persist?.Invoke("Window", new Dictionary<string, object?> { ["Mode"] = mode.ToString() });
        return true;
    }
}
