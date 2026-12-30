using TKingEngine.API.Module.Window;

namespace TKingEngine.API.Core.Game
{
    /// <summary>Controlled runtime settings entry point exposed to a game.</summary>
    public interface IRuntimeSettings
    {
        RuntimeSettingsChangeResult UpdateWindow(WindowSettingsChange change);

        RuntimeSettingsChangeResult Persist();
    }

    public readonly record struct WindowSettingsChange
    {
        public WindowMode? Mode { get; init; }
        public int? Width { get; init; }
        public int? Height { get; init; }
        public bool? Resizable { get; init; }
        public string? Title { get; init; }

        public bool HasChanges
            => Mode.HasValue
                || Width.HasValue
                || Height.HasValue
                || Resizable.HasValue
                || Title is not null;
    }

    public enum RuntimeSettingsChangeStatus
    {
        Applied,
        NoChange,
        Invalid,
        Failed,
        PersistenceFailed,
        RestartRequired,
        Unhandled,
        /// <summary>Request was accepted and will be applied by the owning platform context.</summary>
        Pending
    }

    public readonly record struct RuntimeSettingsChangeResult(
        RuntimeSettingsChangeStatus Status,
        string?                     Message = null
        );
}
