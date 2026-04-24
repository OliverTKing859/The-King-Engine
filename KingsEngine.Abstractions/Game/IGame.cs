namespace TKingEngine.Abstractions.Game
{
    public interface IGame
    {
        void Initialize(IGameContext context);
        void Update(float deltaTime);
    }
}