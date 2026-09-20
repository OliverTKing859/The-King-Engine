using TKingEngine.API.Module.Window;

namespace TKingEngine.Modules.Window.Mode.Specification
{
    /// <summary>Specification for borderless presentation using monitor bounds.</summary>
    internal sealed record BorderlessFullscreenSpecification : WindowModeSpecification
    {
        public override WindowMode Mode => WindowMode.BorderlessFullscreen;
        public override bool UsesWindowedGeometry => false;
        public override bool RequiresBorderlessPresentation => true;
        public override bool UsesMonitorBounds => true;
        public override bool RequiresExclusiveDisplayMode => false;
        public override bool AllowsUserResize => false;
        public override bool RequiresFullscreenWindow => false;
    }
}
