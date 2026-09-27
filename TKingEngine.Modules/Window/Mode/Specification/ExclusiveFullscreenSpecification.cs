using TKingEngine.API.Module.Window;

namespace TKingEngine.Modules.Window.Mode.Specification
{
    /// <summary>Specification for fullscreen presentation requiring an exclusive display mode.</summary>
    internal sealed record ExclusiveFullscreenSpecification : WindowModeSpecification
    {
        public override WindowMode Mode => WindowMode.ExclusiveFullscreen;
        public override bool UsesWindowedGeometry => false;
        public override bool RequiresBorderlessPresentation => false;
        public override bool UsesMonitorBounds => true;
        public override bool RequiresExclusiveDisplayMode => true;
        public override bool AllowsUserResize => false;
        public override bool RequiresFullscreenWindow => true;
    }
}
