using TKingEngine.API.Module.Window;

namespace TKingEngine.Modules.Window.Mode.Specification
{
    /// <summary>Specification for normal windowed presentation.</summary>
    internal sealed record WindowedSpecification : WindowModeSpecification
    {
        public override WindowMode Mode => WindowMode.Windowed;
        public override bool UsesWindowedGeometry => true;
        public override bool RequiresBorderlessPresentation => false;
        public override bool UsesMonitorBounds => false;
        public override bool RequiresExclusiveDisplayMode => false;
        public override bool AllowsUserResize => true;
        public override bool RequiresFullscreenWindow => false;
    }
}
