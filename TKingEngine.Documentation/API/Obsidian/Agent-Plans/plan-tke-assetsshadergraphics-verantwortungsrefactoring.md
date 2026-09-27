# TKE Assets/Shader/Graphics Verantwortungsrefactoring
## Understanding
Die Asset-, Shader- und Graphics-Struktur soll entlang der bestehenden TKE-Architektur getrennt werden: Module orchestrieren, Fachklassen tragen die eigentliche Logik, Manager behalten nur echte Runtime-Verantwortung, und öffentliche Zugriffe laufen über passende Facades. Zusätzlich muss die Shader-Pipeline sauber über interne Contracts an das Graphics-Backend angebunden werden, ohne Vulkan-/Silk.NET-Typen in höhere Schichten zu ziehen.
## Assumptions
- `AssetsModule`, `ShaderModule` und `GraphicsModule` bleiben als Feature-Orchestratoren im Root erhalten.
- `AssetManager` und `ShaderManager` sollen als bestehende Architekturklassen erhalten bleiben, auch wenn nach dem Refactoring nur ein Blueprint verbleibt.
- Ein echter Quelltext-Shader-Compiler ist im Workspace derzeit nicht implementiert; die bestehende Pipeline nutzt vorliegende `.spv`-Artefakte, daher wird nur tatsächlich vorhandene Verantwortung modelliert.
- Die aktive Pipeline benötigt derzeit Vertex- und Fragment-Shader; die Auswahl dieser Binärdaten soll nicht mehr im `GraphicsManager` liegen.
## Approach
Zuerst wird die fehlerhafte Shader-Grenze bereinigt, indem `ShaderBinary` und internes `ShaderStage` als backend-neutrale Engine-Contracts in [TKingEngine.Internal](TKingEngine.Internal/TKingEngine.Internal.csproj) verankert werden. Darauf aufbauend wird die Shader-Fachlogik in dedizierte Komponenten in [TKingEngine.Modules/Shader](TKingEngine.Modules/Shader) zerlegt: Stage-Ermittlung, Registry/Set-Verwaltung und Asset-Laden. Das Asset-System erhält eine generische Loader-Registrierung in [TKingEngine.Modules/Assets](TKingEngine.Modules/Assets), sodass `IAssets.Load<T>` fachlich über den Asset-Typ dispatcht und nicht mehr direkt auf den `ShaderManager` zeigt.

Anschließend wird der Graphics-Pfad entkoppelt: [GraphicsManager](TKingEngine.Modules/Graphics/Manager/GraphicsManager.cs) behält nur Backend-Lifecycle und Frame-Rendering, während eine spezialisierte Shader-Set-Komponente die für die Initialisierung benötigten Binärdaten liefert. [GraphicsModule](TKingEngine.Root/Engine/Modules/GraphicsModule.cs), [ShaderModule](TKingEngine.Root/Engine/Modules/ShaderModule.cs) und [AssetsModule](TKingEngine.Root/Engine/Modules/AssetsModule.cs) werden danach als reine Orchestratoren neu verdrahtet. Abschließend werden direkt betroffene XML-Dokumentationen angepasst und der Build validiert.
## Key Files
- TKingEngine.Root\Engine\Modules\AssetsModule.cs - orchestriert die Asset-Fassade und verdrahtet aktuell Shader direkt
- TKingEngine.Modules\Assets\Manager\AssetManager.cs - bestehende Manager-Klasse, die auf Blueprint reduziert werden soll
- TKingEngine.Modules\Assets\Loader\AssetLoader.cs - physischer Asset-Dateilader als bestehende Fachkomponente
- TKingEngine.Root\Engine\Modules\ShaderModule.cs - orchestriert aktuell Loader, Cache und Graphics-Anbindung gemischt
- TKingEngine.Modules\Shader\Manager\ShaderManager.cs - bestehende Manager-Klasse mit falschen Verantwortungen
- TKingEngine.Modules\Graphics\Manager\GraphicsManager.cs - enthält aktuell auch Shader-Sammellogik
- TKingEngine.Root\Engine\Modules\GraphicsModule.cs - muss Module-Wire und Aktivierung sauber orchestrieren
- TKingEngine.Graphics\Backend\IGraphicsBackend.cs - interne Backend-Grenze für Shader-Binärdaten
- TKingEngine.Graphics\API\SilkNet\Vulkan\VulkanBackend.cs - Vulkan-spezifische Backend-Umsetzung
- TKingEngine.Graphics\API\SilkNet\Vulkan\VKShader\VulkanShaderBinary.cs - Vulkan-spezifische Übersetzung von ShaderBinary zu VkShaderModule
- TKingEngine.Internal\Graphics\Config\GraphicsConfig.cs - Referenz für interne neutrale Contracts; hieran angrenzend werden Shader-Contracts sauber platziert
## Risks & Open Questions
- Ohne vorhandene Compiler-Implementierung darf keine künstliche Kompilierabstraktion mit Scheinlogik entstehen.
- Die bestehende Initialisierungsreihenfolge (`LoadServices` vor `GraphicsManager.Initialize`) muss erhalten bleiben.
- Änderungen an internen Contracts können mehrere Projekte tangieren; Namespaces und Referenzen müssen strikt layer-konform bleiben.
## Steps
1. Definiere interne Shader-Contracts
2. Zerlege die Shader-Fachlogik
3. Generalisiere die Asset-Fassade
4. Entkopple den Graphics-Manager von Shader-Orchestrierung
5. Verdrahte die Root-Module neu
6. Aktualisiere direkt betroffene Dokumentation
7. Validiere Build und behebe Restfehler