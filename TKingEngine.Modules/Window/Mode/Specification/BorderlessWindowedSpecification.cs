using TKingEngine.API.Module.Window;

namespace TKingEngine.Modules.Window.Mode.Specification
{
    /// <summary>Specification for a borderless window retaining its own geometry.</summary>
    internal sealed record BorderlessWindowedSpecification : WindowModeSpecification
    {
        public override WindowMode Mode => WindowMode.BorderlessWindowed;
        public override bool UsesWindowedGeometry => true;
        public override bool RequiresBorderlessPresentation => true;
        public override bool UsesMonitorBounds => false;
        public override bool RequiresExclusiveDisplayMode => false;
        public override bool AllowsUserResize => false;
        public override bool RequiresFullscreenWindow => false;
    }
}
