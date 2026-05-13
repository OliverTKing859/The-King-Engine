using TKingEngine.Core.Window;
using TKingEngine.Infrastructure.Windowing.SilkNet;

namespace TKingEngine.Root.Engine.Bundle
{
    public sealed class WindowBundle
    {
        public SilkNetWindow Window  { get; init; } = null!;

        public WindowManager Manager { get; set; } = null!;
    }
}
