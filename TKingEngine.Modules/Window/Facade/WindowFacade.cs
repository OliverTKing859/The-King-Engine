using TKingEngine.API.Module.Window;

using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Modules.Window.Facade
{
    /// <summary>
    ///     Provides the module-level facade for the game-facing window contract.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="WindowFacade"/> implements <see cref="IWindow"/> by delegating
    ///         game-facing commands and presentation data to the wrapped window resource.
    ///     </para>
    ///     <para>
    ///         The facade does not access native APIs, resolve backends, or implement
    ///         presentation-mode transitions.
    ///     </para>
    /// </remarks>
    internal sealed class WindowFacade : IWindow
    {
        private readonly IWindow window;

        public Vec2I<int> Size => window.Size;
        public WindowMode Mode => window.Mode;

        /// <summary>Initializes the facade for one engine window resource.</summary>
        public WindowFacade(IWindow window)
        {
            ArgumentNullException.ThrowIfNull(window);

            this.window = window;
        }

        /// <summary>Requests the engine window to close.</summary>
        public void Close()
            => window.Close();

        /// <summary>Requests that the engine window be centered.</summary>
        public void Center()
            => window.Center();

        /// <summary>Requests a presentation mode from the window engine.</summary>
        public void SetMode(WindowMode mode)
            => window.SetMode(mode);
    }
}
