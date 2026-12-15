namespace TKingEngine.Internal.Graphics.Settings
{
    /// <summary>
    ///     🏛️ Technology-neutral graphics provider selection passed to Infrastructure.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Concrete backend settings and API-specific options remain inside Infrastructure.
    ///     </para>
    /// </remarks>
    internal sealed record GraphicsSettings(string Provider);
}
