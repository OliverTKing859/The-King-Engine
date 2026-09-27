using System;
using TKingEngine.Internal.Window.Config;

namespace TKingEngine.Infrastructure.Window.Backend.Context
{
    /// <summary>Technical creation context passed to a Window backend.</summary>
    internal sealed class WindowBackendContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public WindowCreationData Creation { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public WindowBackendContext(WindowCreationData creation)
        {
            Creation = creation ?? throw new ArgumentNullException(nameof(creation));
        }
    }
}
