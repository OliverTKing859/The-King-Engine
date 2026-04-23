namespace TKingEngine.Abstractions.Engine.Core.Tick
{
    public interface ITickable
    {
        void Tick(double deltaTime);
    }
}