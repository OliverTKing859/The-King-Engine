# Asset- und Shader-Pfad vertikal integrieren
## Understanding
Es soll die erste saubere vertikale Verbindung für Shader entstehen: Game-Code fordert Shader logisch über `assets.Shader.LoadShader(name, stage)` an, ohne Pfade, Dateiendungen, SPIR-V oder Vulkan zu kennen. Die bestehende Architektur mit `TKE.API`, `TKE.Assets`, `TKE.Modules`, `TKE.Internal`, `TKE.Graphics` und `TKE.Root` soll dabei respektiert und erweitert werden.

## Assumptions
- `IGameServices` ist aktuell die game-seitige Einstiegsschicht und muss um `IAssets` erweitert werden.
- Die bestehende `GraphicsManager`-Initialisierung bleibt erhalten; Shader müssen vor `GraphicsManager.Initialize()` geladen werden.
- Die alte `TKingEngine.Infrastructure.Asset.AssetLoader`-Logik ist obsolet, aber ihre Basis-/Modded-Suchidee und Cache-Verantwortung soll in `TKingEngine.Assets` wiederverwendet werden.
- Das aktuelle `ShaderAsset` in `TKE.API` verletzt die gewünschte API-Philosophie teilweise und muss auf eine backendfreie logische Asset-Repräsentation reduziert werden.

## Approach
Die öffentliche API wird um eine gruppierte Asset-Oberfläche erweitert: [TKingEngine.API/Assets/IAssets.cs](TKingEngine.API/Assets/IAssets.cs) liefert eine Shader-Fähigkeit aus [TKingEngine.API/Module/Shader/IShader.cs](TKingEngine.API/Module/Shader/IShader.cs). `IGameServices` und [TKingEngine.Core/Game/Services/GameServices.cs](TKingEngine.Core/Game/Services/GameServices.cs) projizieren diese Fähigkeit ins Spiel, sodass `CyA` keinen direkten `AssetLoader` oder `Graphics.SubmitShader` mehr kennen muss. `ShaderAsset` bleibt als public struct/asset handle backendfrei und trägt nur logische Metadaten.

Die eigentliche Auflösung wird in [TKingEngine.Assets/AssetLoader.cs](TKingEngine.Assets/AssetLoader.cs) als wiederverwendbarer Loader mit Asset-Root-Erkennung, Basis-/Modded-Suche und Shader-Stage-Dateiauflösung implementiert. In [TKingEngine.Modules/Shader](TKingEngine.Modules/Shader) entsteht ein Shader-Manager/Facade, der den Loader nutzt, Shader-Binaries cached und über einen kleinen internen Vertrag an Graphics weitergibt. [TKingEngine.Root/Engine/Modules/AssetsModule.cs](TKingEngine.Root/Engine/Modules/AssetsModule.cs) und [TKingEngine.Root/Engine/Modules/ShaderModule.cs](TKingEngine.Root/Engine/Modules/ShaderModule.cs) übernehmen nur Composition/Lifecycle und werden in [TKingEngine.Root/Engine/EngineBootstrap.cs](TKingEngine.Root/Engine/EngineBootstrap.cs) registriert und im Game-Context verfügbar gemacht.

## Key Files
- TKingEngine.API\Assets\IAssets.cs - öffentliche gruppierte Asset-Oberfläche
- TKingEngine.API\Module\Shader\IShader.cs - öffentliche Shader-Fähigkeit für das Game
- TKingEngine.API\Module\Shader\ShaderAsset.cs - backendfreie logische Shader-Repräsentation
- TKingEngine.Internal\Core\Game\Services\IGameServices.cs - Spielzugang auf Assets
- TKingEngine.Assets\AssetLoader.cs - Asset-Root-Auflösung und Shader-Dateisuche
- TKingEngine.Modules\Shader\ShaderManager.cs - shader-spezifische Engine-Logik und Caching
- TKingEngine.Modules\Assets\Manager\AssetManager.cs - gruppierte Asset-Fassade
- TKingEngine.Root\Engine\Modules\AssetsModule.cs - Lifecycle/Composition für Assets
- TKingEngine.Root\Engine\Modules\ShaderModule.cs - Lifecycle/Composition für Shader
- TKingEngine.Root\Engine\EngineBootstrap.cs - Modulregistrierung und Game-Context-Build
- CyA\Source\CyAGame.cs - Umstellung auf die neue öffentliche Verwendung

## Risks & Open Questions
- Die `.spv`-Dateien scheinen im Workspace nicht direkt auffindbar; falls sie physisch fehlen, muss entweder der Build-Prozess angepasst oder die erwartete Asset-Struktur präzisiert werden.
- `IGraphics` exponiert derzeit noch `SubmitShader`; es muss geprüft werden, ob die Signatur für Kompatibilität erhalten bleibt oder für diese Vertikale entkoppelt werden kann.
- Es gibt bereits doppelte `ShaderBinary`-Typen in `TKingEngine.Modules` und `TKingEngine.Internal`; einer davon ist wahrscheinlich überflüssig.

## Steps
1. Finalisiere die Zielarchitektur für API- und interne Shader-Verträge
2. Implementiere die öffentliche Asset- und Shader-API
3. Implementiere AssetLoader und Shader-Auflösung in TKingEngine.Assets
4. Implementiere Shader- und Asset-Manager in TKingEngine.Modules
5. Implementiere AssetsModule und ShaderModule in TKingEngine.Root
6. Verdrahte EngineBootstrap und GameServices mit dem neuen Asset-System
7. Migriere CyA auf `context.Assets.Shader.LoadShader(...)`
8. Bereinige veraltete Shader-/Asset-Pfade und redundante Typen
9. Baue die Solution und führe relevante Tests aus
10. Fasse die technische Änderung kurz zusammen