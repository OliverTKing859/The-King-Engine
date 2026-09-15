namespace TKingEngine.API.Core.Game
{
    /// <summary>Engine capability that can be requested by a game composition.</summary>
    public enum GameCapability
    {
        Time,
        World,
        Window,
        Input,
        Cursor,
        Camera,
        Graphics,
        Assets,
        Mesh,
        Texture,
        Shader,
        Material,
        Renderer
    }
}
