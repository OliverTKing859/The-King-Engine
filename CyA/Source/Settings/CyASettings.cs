namespace CyA.Source.Settings
{
    internal sealed class CyASettings
    {
        public CyASettings(CameraSettings camera)
        {
            Camera = camera;
        }

        public CameraSettings Camera { get; }

        public static CyASettings Defaults
            => new(new CameraSettings(false, false, 0.0025f));

        public static CyASettings From(TKingEngine.API.Core.Game.IGameConfiguration settings)
        {
            bool invertX = settings.TryGet("camera", "invert_x", out bool configuredInvertX)
                && configuredInvertX;
            bool invertY = settings.TryGet("camera", "invert_y", out bool configuredInvertY)
                && configuredInvertY;
            float sensitivity = settings.TryGet("camera", "sensitivity", out float configuredSensitivity)
                ? configuredSensitivity
                : 0.0025f;

            return new CyASettings(new CameraSettings(invertX, invertY, sensitivity));
        }
    }
}
