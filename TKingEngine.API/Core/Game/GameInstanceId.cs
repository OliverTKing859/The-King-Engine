namespace TKingEngine.API.Core.Game
{
    /// <summary>Engine-owned identity of one game runtime.</summary>
    public readonly record struct GameInstanceId(long Value)
    {
        public override string ToString() => Value.ToString();
    }
}
