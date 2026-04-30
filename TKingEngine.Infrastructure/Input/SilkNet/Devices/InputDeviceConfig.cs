namespace Infrastructure.Input.SilkNet.Devices
{
    public sealed class InputDeviceConfig
    {
        public bool EnableKeyboard { get; init; } = true;
        public bool EnableMouse { get; init; } = true;
        public bool EnableGamepad { get; init; } = true;
    }
}
