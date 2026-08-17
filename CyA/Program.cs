using CyA.Source;

namespace CyA
{
    /// <summary>
    /// Application entry point responsible for bootstrapping the TKingEngine runtime.
    /// </summary>
    /// <remarks>
    /// This is the first executed code of the application.
    /// It initializes the engine and starts the main game loop
    /// using the provided game implementation (<see cref="CyAGame"/>).
    ///
    /// Keep this class minimal. All initialization logic should be handled
    /// inside the engine or the game implementation.
    /// </remarks>
    internal class Program
    {
        /// <summary>
        /// Main entry point of the application.
        /// </summary>
        /// <remarks>
        /// Starts the engine and hands over control to the runtime loop.
        /// </remarks>
        public static void Main()
        {
            TKingEngine.Root.Engine.TKingEngine.Start(new CyAGame());
        }
    }
}