using TKingEngine.API.Core.Game;
using TKingEngine.Composition.Game.Instance;

namespace TKingEngine.Composition.Game.Instance.Registry
{
    /// <summary>Owns game-instance handles without owning engine-global services.</summary>
    internal sealed class GameInstanceRegistry : IDisposable
    {
        private readonly Dictionary<GameInstanceId, GameInstance> instances = new();

        public IReadOnlyCollection<GameInstance> Instances => instances.Values;

        public void Add(GameInstance instance)
        {
            ArgumentNullException.ThrowIfNull(instance);
            instances.Add(instance.Id, instance);
        }

        public bool TryGet(GameInstanceId id, out GameInstance? instance)
            => instances.TryGetValue(id, out instance);

        public bool Remove(GameInstanceId id)
        {
            if (!instances.Remove(id, out var instance))
                return false;

            instance.Dispose();
            return true;
        }

        public GameInstance Take(GameInstanceId id)
        {
            if (!instances.Remove(id, out var instance))
                throw new KeyNotFoundException($"GameInstance '{id}' is not registered.");

            return instance;
        }

        public void Dispose()
        {
            foreach (var instance in instances.Values)
                instance.Dispose();

            instances.Clear();
        }
    }
}
