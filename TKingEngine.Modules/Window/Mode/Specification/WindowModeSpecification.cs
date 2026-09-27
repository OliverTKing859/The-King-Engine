using TKingEngine.API.Module.Window;

namespace TKingEngine.Modules.Window.Mode.Specification
{
    /// <summary>Engine-owned requirements for one TKE window presentation mode.</summary>
    /// <remarks>
    ///     The specification describes the target engine state. It does not contain
    ///     native handles, platform APIs, or the transition that applies the state.
    /// </remarks>
    internal abstract record WindowModeSpecification
    {
        public abstract WindowMode Mode { get; }

        public abstract bool UsesWindowedGeometry { get; }

        public abstract bool RequiresBorderlessPresentation { get; }

        public abstract bool UsesMonitorBounds { get; }

        public abstract bool RequiresExclusiveDisplayMode { get; }

        public abstract bool AllowsUserResize { get; }

        public abstract bool RequiresFullscreenWindow { get; }
    }
}
