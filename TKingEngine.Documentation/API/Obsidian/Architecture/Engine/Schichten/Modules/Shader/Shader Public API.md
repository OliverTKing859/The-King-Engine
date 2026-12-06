# TKingEngine Shader Public API

## Einstiegspunkt

`IShader` ist der zentrale öffentliche Einstiegspunkt für die Shader-Domäne. Es gibt keinen separaten öffentlichen Shader-Service.

```csharp
IShader shader = game.Shader;
ShaderRegistrationResult<ShaderProgram> result = shader.RegisterGraphicsProgram(
    new GraphicsShaderProgramDefinition(
        new ShaderProgramId("game:cube"),
        new ShaderStageSource("shaders/cube/cube.vert"),
        new ShaderStageSource("shaders/cube/cube.frag")));

ShaderProgram program = result.Resource
    ?? throw new InvalidOperationException("The shader program could not be registered.");

IMaterial material = game.Material.Create("Cube", program);
```

## Program und Variant

Ein `ShaderProgram` beschreibt die logische Stage-Komposition. Eine
`ShaderProgramVariant` beschreibt eine konfigurierte Ausprägung eines Programs.
Variants ersetzen das Program nicht und besitzen keine eigene unabhängige Program-Identität.

```csharp
ShaderRegistrationResult<ShaderProgramVariant> variantResult =
    shader.RegisterVariant(new ShaderProgramVariantDefinition(
        new ShaderProgramId("game:cube"),
        new ShaderProgramVariantId("game:cube:textured"),
        new ShaderVariantConfiguration(
            new Dictionary<string, string> { ["USE_ALBEDO"] = "1" })));
```

## Ownership und Runtime

- Programs und Variants sind logische, backend-neutrale Ressourcen.
- Der Shader-Module besitzt Registrierung und Runtime-State.
- Compiler, Source Processing, Artifact Registry und Vulkan-Ressourcen bleiben intern.
- Reload ersetzt intern nur eine validierte Active-Version.
- Bei Fehlern bleibt die zuletzt gültige Version aktiv.

## Graphics-Abgrenzung

`IShader` erzeugt keine Graphics Pipeline. Vertex Layout, Rasterization, Depth/Stencil,
Render Targets, Descriptor Layouts und native Pipeline Handles verbleiben in
`TKingEngine.Graphics`, `TKingEngine.Modules.Renderer` und dem jeweiligen Backend.

## Diagnostics

Registrierungsoperationen liefern strukturierte `ShaderDiagnostics`. Fehler bei Source-
Verarbeitung, Compilation, Program-Komposition oder Interface-Validation führen nicht
zur Aktivierung eines ungültigen Candidates.

## Compute

Die Shader-Domain kann Compute-Definitionen beschreiben. Die aktuelle Runtime stellt
jedoch keinen vollständigen Compute-Compilation- und Dispatch-Workflow bereit. Daher
wird Compute im aktuellen öffentlichen Einstiegspunkt als nicht unterstützte Fähigkeit
gemeldet, statt einen unvollständigen Dispatch-Pfad vorzutäuschen.

## Legacy-Workflow

`game.Assets.Load<IShader>(path)` bleibt für einzelne Shader-Assets kompatibel.
Für neue Anwendungen wird die explizite Program-Registrierung empfohlen, weil dadurch
die Zuordnung von Vertex- und Fragment-Stage nicht mehr aus Dateinamenskonventionen
abgeleitet werden muss.
