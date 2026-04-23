namespace TKingEngine.Abstractions.Engine.Core.Tick
{
    public interface IPreTickable
    {
        void TickPre(double delta);
    }
}