namespace TKingEngine.Abstractions.Engine.Module.Input.Context
{
    /// <summary>
    /// Represents a named input context that controls which action maps are active.
    /// </summary>
    /// <remarks>
    /// The context system is additive – enabling a context does not automatically
    /// disable others. Manage combinations explicitly via EnableContext/DisableContext.
    /// Layer: TKingEngine.Abstractions.
    /// </remarks>
    public interface IInputContext
    {
        /// <summary>The unique name of this context.</summary>
        string Name { get; }

        /// <summary>The names of all action maps this context controls.</summary>
        IReadOnlyList<string> MapNames { get; }
    }
}
