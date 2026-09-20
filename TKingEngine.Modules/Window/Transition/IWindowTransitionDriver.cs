using TKingEngine.Modules.Window.Mode.Specification;
using TKingEngine.Modules.Window.State;

namespace TKingEngine.Modules.Window.Transition
{
    /// <summary>Neutral technical operations used by the engine transition.</summary>
    /// <remarks>
    ///     Implementations belong at the module/infrastructure seam. This contract
    ///     carries no native handles or platform API types and performs no mode policy.
    /// </remarks>
    internal interface IWindowTransitionDriver
    {
        void Reset(WindowModeSpecification current);

        void RestoreBaseline(WindowBaseline baseline);

        void Apply(WindowModeSpecification target, WindowBaseline baseline);

        void Restore(WindowModeSpecification mode, WindowBaseline baseline);
    }
}
