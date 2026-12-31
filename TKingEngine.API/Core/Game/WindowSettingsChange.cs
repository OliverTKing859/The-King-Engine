using TKingEngine.API.Module.Window;

namespace TKingEngine.API.Core.Game
{
    /// <summary>Controlled window settings change requested by a game.</summary>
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
}
