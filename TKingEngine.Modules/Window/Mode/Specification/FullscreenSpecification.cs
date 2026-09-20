using TKingEngine.API.Module.Window;

namespace TKingEngine.Modules.Window.Mode.Specification
{
    /// <summary>Specification for non-exclusive fullscreen presentation.</summary>
    internal sealed record FullscreenSpecification : WindowModeSpecification
    {
        public override WindowMode Mode => WindowMode.Fullscreen;
        public override bool UsesWindowedGeometry => false;
        public override bool RequiresBorderlessPresentation => false;
        public override bool UsesMonitorBounds => true;
        public override bool RequiresExclusiveDisplayMode => false;
        public override bool AllowsUserResize => false;
        public override bool RequiresFullscreenWindow => true;
    }
}
