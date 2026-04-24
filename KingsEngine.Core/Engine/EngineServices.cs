using TKingEngine.Abstractions.Engine.Core.Services;

namespace TKingEngine.Core.Engine
{
    public sealed class EngineServices : IEngineServices
    {
        private readonly Dictionary<Type, object> services = new();

        public void Add<T>(T service) where T : notnull
            => services[typeof(T)] = service;

        public T Get<T>() where T : notnull
            => (T)services[typeof(T)];

        public bool TryGet<T>(out T service)
        {
            if (services.TryGetValue(typeof(T), out var obj))
            {
                service = (T)obj;
                return true;
            }

            service = default!;
            return false;
        }
    }
}
