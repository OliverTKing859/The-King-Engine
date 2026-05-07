/*
using Create_your_Adventure.Source.KingsEngine.Input;
using Create_your_Adventure.Source.KingsEngine.Shader;
using Silk.NET.OpenGL;

namespace Create_your_Adventure.Source.DevDebug
{
    public sealed class ChunkDebugVisualizer
    {
        public bool WireframeEnabled { get; private set; } = false;
        public bool PointModeEnabled { get; private set; } = false;
        public bool TriColorEnabled { get; private set; } = false;

        private readonly GL gl;
        private readonly InputManager inputManager;

        // ══════════════════════════════════════════════════
        // CONSTRUCTOR
        // ══════════════════════════════════════════════════
        public ChunkDebugVisualizer(GL gl, InputManager inputManager)
        {
            this.gl = gl;
            this.inputManager = inputManager;
        }

        // ══════════════════════════════════════════════════
        // KEY REGISTRATION
        // ══════════════════════════════════════════════════
        public void RegisterDebugActions(InputRegistry registry)
        {

            registry.Register("Debug_Wireframe", InputActionType.Pressed)
                .AddKeyBinding(KeyCode.F1);

            registry.Register("Debug_PointMode", InputActionType.Pressed)
                .AddKeyBinding(KeyCode.F2);

            registry.Register("Debug_TriColor", InputActionType.Pressed)
                .AddKeyBinding(KeyCode.F3);

            Logger.Info("[DEBUG] ChunkDebugVisualizer actions registered (F1/F2/F3)");
        }

        // ══════════════════════════════════════════════════
        // APPLY — call in GameLoop.OnRender() BEFORE Draw()
        // ══════════════════════════════════════════════════
        public void Update()
        {
            var input = inputManager;

            if (input.IsActionTriggered("Debug_Wireframe"))
            {
                WireframeEnabled = !WireframeEnabled;
                // ═══ Wireframe and Point are mutually exclusive
                if (WireframeEnabled) PointModeEnabled = false;
                Logger.Info($"[DEBUG] Wireframe: {(WireframeEnabled ? "ON" : "OFF")}");
            }

            if (input.IsActionTriggered("Debug_PointMode"))
            {
                PointModeEnabled = !PointModeEnabled;
                if (PointModeEnabled) WireframeEnabled = false;
                Logger.Info($"[DEBUG] Point Mode: {(PointModeEnabled ? "ON" : "OFF")}");
            }

            if (input.IsActionTriggered("Debug_TriColor"))
            {
                TriColorEnabled = !TriColorEnabled;
                Logger.Info($"[DEBUG] Triangle Color: {(TriColorEnabled ? "ON" : "OFF")}");
            }
        }

        public void Apply(IShaderProgram shader)
        {
            // ═══ Polygon mode
            if (WireframeEnabled)
                gl.PolygonMode(TriangleFace.FrontAndBack, PolygonMode.Line);
            else if (PointModeEnabled)
            {
                gl.PolygonMode(TriangleFace.FrontAndBack, PolygonMode.Point);
                gl.PointSize(4.0f);
            }
            else
                gl.PolygonMode(TriangleFace.FrontAndBack, PolygonMode.Fill);

            // ═══ Triangle color override via shader uniform
            // ═══ The shader must recognize uDebugTriColor as a boolean and uDebugColor as a vec4
            shader.SetUniform("uDebugTriColor", TriColorEnabled ? 1 : 0);
        }

        // ══════════════════════════════════════════════════
        // RESET — call AFTER Draw() to restore normal state
        // ══════════════════════════════════════════════════
        public void Reset()
        {
            gl.PolygonMode(TriangleFace.FrontAndBack, PolygonMode.Fill);
            gl.PointSize(1.0f);
        }
    }
}
*/