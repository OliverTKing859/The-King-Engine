using Create_your_Adventure.Source.DevDebug;

namespace TKingEngine.Core.Engine
{
    public static class KingsEngine
    {
        // ════════════════════════════════════════════════════════════
        // START
        // ════════════════════════════════════════════════════════════
        public static void Start(IGame game)
        {
            ConsoleLogger.Info("[ENGINE] ═══════════════════════════════════════════");
            ConsoleLogger.Info("[ENGINE] Kings Engine Starting...");
            ConsoleLogger.Info("[ENGINE] ═══════════════════════════════════════════");

            // ════════════════════════════════════════════════════════════
            // PHASE 1: CREATE ALL ENGINE SYSTEMS (Composition Root)
            // ════════════════════════════════════════════════════════════
            var engine = Bootstrapper.CreateSystems();

            // ════════════════════════════════════════════════════════════
            // PHASE 2: WINDOW MANAGER INITIALIZATION
            // ════════════════════════════════════════════════════════════
            engine.Window.Initialize(new WindowSettings
            {
                Title = "Create your Adventure",
                Width = 1920,
                Height = 1080
            });

            ConsoleLogger.Info("[ENGINE] WindowManager initialized");

            // ═══════════════════════════════════════════════════════════
            // PHASE 3: ENGINE LOOP CREATION
            // (EngineLoop constructor wires up all Silk.NET events)
            // (Engine managers initialized in EngineLoop.OnLoad)
            // (Game-specific loading via IGame.OnLoad)
            // ═══════════════════════════════════════════════════════════
            var engineLoop = new EngineLoop(engine, game);

            ConsoleLogger.Info("[ENGINE] EngineLoop created and wired");

            // ═══════════════════════════════════════════════════════════
            // PHASE 4: RUN MAIN LOOP
            // (Blocks until window closes)
            // ═══════════════════════════════════════════════════════════
            ConsoleLogger.Info("[ENGINE] Entering main loop...");
            try
            {
                engine.Window.Run();
            }
            catch (Exception ex)
            {
                ConsoleLogger.Error($"[ENGINE] Fatal crash: {ex}");
                throw;
            }
            finally
            {
                engine.Window.Dispose();
                ConsoleLogger.Info("[ENGINE] Cleanup complete");
            }

            ConsoleLogger.Info("[ENGINE] ═══════════════════════════════════════════");
            ConsoleLogger.Info("[ENGINE] Kings Engine Shutdown Complete ✓");
            ConsoleLogger.Info("[ENGINE] ═══════════════════════════════════════════");
        }
    }
}