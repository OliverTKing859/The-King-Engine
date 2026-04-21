using TKingEngine.Abstractions.Input.Enums.Devices;

namespace TKingEngine.Abstractions.Input.Chord
{
    public readonly record struct InputToken
    {
        public InputDeviceType Device { get; }
        public int Code { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTUCTOR
        // ════════════════════════════════════════════════════════════
        public InputToken(InputDeviceType device, int code)
        {
            Device = device;
            Code = code;
        }
    }
}