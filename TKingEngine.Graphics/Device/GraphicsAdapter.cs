namespace TKingEngine.Graphics.Device
{
    /// <summary>
    ///     Describes the physical or logical graphics adapter selected for the active graphics device.
    /// </summary>
    internal sealed record GraphicsAdapter(
        string  Name,
        string? Vendor            = null,
        bool    IsSoftwareAdapter = false
    );
}
