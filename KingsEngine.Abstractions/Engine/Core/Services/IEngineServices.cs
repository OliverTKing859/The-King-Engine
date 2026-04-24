namespace TKingEngine.Abstractions.Engine.Core.Services
{
    public interface IEngineServices
    {
        void Add<T>(T service) where T : notnull;

        T Get<T>() where T : notnull;

        bool TryGet<T>(out T service);
    }
}
