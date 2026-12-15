namespace TKingEngine.Internal.Cursor.Settings
{
    /// <summary>
    ///     🏛️ Technology-neutral provider selection for cursor backend resolution.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Keeps technology-specific settings and implementation types inside Infrastructure.
    ///     </para>
    /// </remarks>
    internal sealed record CursorSettings(string Provider);
}
