using TKingEngine.Abstractions.Input.Context;

namespace TKingEngine.Modules.Input.Context
{
    /// <summary>
    /// Groups a set of action map names under a single named context.
    /// Enabling or disabling the context activates or deactivates all its maps.
    /// </summary>
    public sealed class InputContext : IInputContext
    {
        private readonly List<string> mapNames;

        /// <inheritdoc />
        public string Name { get; }

        /// <inheritdoc />
        public IReadOnlyList<string> MapNames => mapNames;

        public InputContext(string name, IEnumerable<string> mapNames)
        {
            Name = name;
            this.mapNames = new List<string>(mapNames);
        }
    }
}
