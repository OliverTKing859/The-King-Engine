using Create_your_Adventure.Source.DevDebug;
using Create_your_Adventure.Source.KingsEngine.Window;

namespace Create_your_Adventure.Source.KingsEngine.Core
{
    public static class KingsEngine
    {
        // ═══════════════════════════════════════════════════
        // START
        // ═══════════════════════════════════════════════════
        public static void Start(IGame game)
        {
            Logger.Info("[ENGINE] ═══════════════════════════════════════════");
            Logger.Info("[ENGINE] Kings Engine Starting...");
            Logger.Info("[ENGINE] ═══════════════════════════════════════════");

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

            Logger.Info("[ENGINE] WindowManager initialized");

            // ═══════════════════════════════════════════════════════════
            // PHASE 3: ENGINE LOOP CREATION
            // (EngineLoop constructor wires up all Silk.NET events)
            // (Engine managers initialized in EngineLoop.OnLoad)
            // (Game-specific loading via IGame.OnLoad)
            // ═══════════════════════════════════════════════════════════
            var engineLoop = new EngineLoop(engine, game);

            Logger.Info("[ENGINE] EngineLoop created and wired");

            // ═══════════════════════════════════════════════════════════
            // PHASE 4: RUN MAIN LOOP
            // (Blocks until window closes)
            // ═══════════════════════════════════════════════════════════
            Logger.Info("[ENGINE] Entering main loop...");
            try
            {
                engine.Window.Run();
            }
            catch (Exception ex)
            {
                Logger.Error($"[ENGINE] Fatal crash: {ex}");
                throw;
            }
            finally
            {
                engine.Window.Dispose();
                Logger.Info("[ENGINE] Cleanup complete");
            }

            Logger.Info("[ENGINE] ═══════════════════════════════════════════");
            Logger.Info("[ENGINE] Kings Engine Shutdown Complete ✓");
            Logger.Info("[ENGINE] ═══════════════════════════════════════════");
        }
    }
}