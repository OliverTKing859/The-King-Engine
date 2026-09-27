namespace TKingEngine.API.Module.Window
{
    /// <summary>Engine-owned identity of one window instance.</summary>
    /// <remarks>
    ///     The type remains available as a neutral boundary value for internal
    ///     registries and multi-window services. It is intentionally not exposed
    ///     by <see cref="IWindow"/> as a game-facing property.
    /// </remarks>
    public readonly record struct WindowId(long Value)
    {
        public override string ToString() => Value.ToString();
    }
}
