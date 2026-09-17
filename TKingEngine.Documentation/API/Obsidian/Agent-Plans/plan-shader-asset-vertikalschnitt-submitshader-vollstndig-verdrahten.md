# Shader-Asset-Vertikalschnitt: SubmitShader vollständig verdrahten

## Understanding
Das Spiel ruft `context.Graphics.SubmitShader(vertShader)` auf, aber `IGraphics.SubmitShader` existiert noch nicht. `VulkanContext` nimmt bereits `InternalShaderModule` als Parameter, aber `VulkanBackend.Initialize()` übergibt noch keine. `IGraphicsBackend` hat noch kein Shader-API. Die Pipe ist: `CyAGame` → `IGraphics.SubmitShader(ShaderAsset)` → `GraphicsFacade` → `IGraphicsManager.SubmitShader` → `GraphicsManager` (speichert `ShaderBinary`) → `IGraphicsBackend.SubmitShaders(vertBinary, fragBinary)` → `VulkanBackend` → `VulkanContext`.

## Key Files
- `TKingEngine.API/Graphics/IGraphics.cs` – SubmitShader(ShaderAsset) hinzufügen
- `TKingEngine.Modules/Graphics/Facade/GraphicsFacade.cs` – delegieren
- `TKingEngine.Modules/Graphics/Manager/IGraphicsManager.cs` – SubmitShader hinzufügen
- `TKingEngine.Modules/Graphics/Manager/GraphicsManager.cs` – ShaderAsset→ShaderBinary konvertieren, speichern, bei Initialize weitergeben
- `TKingEngine.Graphics/Backend/IGraphicsBackend.cs` – SubmitShaders(ShaderBinary vert, ShaderBinary frag) hinzufügen
- `TKingEngine.Graphics/API/SilkNet/Vulkan/VulkanBackend.cs` – SubmitShaders implementieren, in Initialize an VulkanContext übergeben
- `TKingEngine.Modules/TKingEngine.Modules.csproj` – Referenz auf TKingEngine.Assets hinzufügen

## Assumptions
- `ShaderBinary` aus `TKingEngine.Modules.Shader` ist der interne Vertrag, `AssetLoader.ToShaderModule()` konvertiert `ShaderAsset` → `ShaderBinary`.
- Das aktuelle Pipeline-Design braucht exakt einen Vertex- und einen Fragment-Shader; die API nimmt vorerst genau diese zwei entgegen (kein Registry-Overkill).
- `VulkanContext` nimmt schon `InternalShaderModule` (= `ShaderBinary`) als ctor-Parameter – das bleibt so.
- `LoadShaderModule` in `VulkanContext` ist dead code nach diesem Refactor (wird nicht gelöscht, da er nicht offiziell verlinkt ist – er wird einfach nicht mehr aufgerufen).
- `TKingEngine.Modules` darf `TKingEngine.Assets` referenzieren (kein Zirkel: Assets → API+Internal, Modules → API+Internal, Graphics; alles ok).

## Steps
1. `TKingEngine.Modules.csproj` – Referenz auf `TKingEngine.Assets` hinzufügen
2. `IGraphics.cs` – `SubmitShader(ShaderAsset shader)` hinzufügen
3. `IGraphicsManager.cs` – `SubmitShader(ShaderAsset shader)` hinzufügen
4. `GraphicsManager.cs` – `SubmitShader` implementieren: ShaderAsset → ShaderBinary speichern; `Initialize` übergibt beide Shader an das Backend
5. `IGraphicsBackend.cs` – `SubmitShaders(ShaderBinary vert, ShaderBinary frag)` hinzufügen
6. `VulkanBackend.cs` – `SubmitShaders` implementieren (Shader speichern); `Initialize` übergibt sie an `VulkanContext`
7. `GraphicsFacade.cs` – `SubmitShader` delegieren an Manager
8. Build verifizieren
