using TKingEngine.Abstractions.Input.Core;

namespace TKingEngine.Abstractions.Input.Devices
{
    public interface IInputDevice : IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        string Name { get; }

        bool IsConnected { get; }

        void Initialize();

        void RegisterEvents(IInputSink sink);

        void UnregisterEvents();

        void Poll(IInputSink sink);
    }
}