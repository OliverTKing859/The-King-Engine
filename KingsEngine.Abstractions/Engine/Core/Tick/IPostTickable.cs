namespace TKingEngine.Abstractions.Engine.Core.Tick
{
    public interface IPostTickable
    {
        void TickPost(double delta);
    }
}