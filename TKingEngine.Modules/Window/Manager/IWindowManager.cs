namespace TKingEngine.Modules.Window.Manager
{
    /// <summary>Internal lifecycle contract for the Window administration.</summary>
    internal interface IWindowManager : IDisposable
    {
        Registry.IWindowRegistry Registry { get; }
    }
}
