namespace TKingEngine.API.Module.Window
{
    /// <summary>Neutral identity of one window instance.</summary>
    public readonly record struct WindowId(long Value)
    {
        public override string ToString() => Value.ToString();
    }
}
