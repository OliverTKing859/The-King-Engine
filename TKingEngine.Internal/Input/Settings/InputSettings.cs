namespace TKingEngine.Internal.Input.Backend.Settings
{
    /// <summary>
    ///     🏛️ Technology-neutral provider selection for input backend resolution.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Keeps selected provider identifiers out of technology-specific implementation types.
    ///     </para>
    /// </remarks>
    internal sealed record InputSettings(string Provider);
}
