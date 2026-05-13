using TKingEngine.Abstractions.Core.Engine.Logger;
using TKingEngine.Core.Events;
using TKingEngine.Core.Time;

namespace TKingEngine.Root.Engine.Bundle
{
    public sealed class CoreBundle
    {
        public EventBus    EventBus { get; init; } = null!;

        public TimeManager Time     { get; init; } = null!;

        public ILogger     Logger   { get; init; } = null!;
    }
}
