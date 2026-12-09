namespace TKingEngine.Graphics.Buffer
{
    /// <summary>Provides a backend-neutral memory placement preference.</summary>
    internal enum GraphicsBufferMemoryPreference
    {
        Auto,
        DeviceLocalPreferred,
        HostVisiblePreferred
    }
}
