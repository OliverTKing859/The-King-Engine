namespace TKingEngine.API.Module.Assets
{
    /// <summary>
    ///     Öffentliche Asset-Fassade für das Game.
    /// </summary>
    public interface IAssets
    {
        /// <summary>
        ///     Lädt ein Asset relativ zum Asset-Verzeichnis.
        /// </summary>
        T Load<T>(string path)
            where T : class;
    }
}
