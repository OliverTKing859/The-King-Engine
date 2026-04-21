namespace TKingEngine.Abstractions.Engine.Core
{
    public interface ITickable
    {
        void Tick(double deltaTime);
    }
}
