# Asset- und Shader-Architektur entkoppeln
## Understanding
Die aktuelle Architektur mischt öffentliche Game-API und interne Shader-/Asset-Implementierung. Ziel ist, `IAssets` zu einer generischen öffentlichen Fassade umzubauen, den alten `IAssets.Shader.LoadShader(...)`-Pfad zu entfernen und Shader intern als normales Asset unter `TKingEngine.Modules` zu laden.

## Assumptions
- Das aktuell produktiv genutzte Asset-System betrifft primär Shader; Mesh/Texture/Material sollen als öffentliche Asset-Typen vorbereitet werden, auch wenn noch keine vollständigen Loader existieren.
- `TKE.Graphics` benötigt weiterhin interne Shader-Binärdaten vor der Backend-Initialisierung; diese Übergabe bleibt intern über `ShaderBinary` erhalten.
- Der bestehende Game-Code in `CyA` ist die wichtigste Verbraucherstelle und muss auf `assets.Load<IShader>(path)` umgestellt werden.

## Approach
Ich ersetze die öffentliche Shader-Loader-API in [TKingEngine.API\Module\Assets\IAssets.cs](TKingEngine.API\Module\Assets\IAssets.cs) und [TKingEngine.API\Module\Shader\IShader.cs](TKingEngine.API\Module\Shader\IShader.cs) durch eine generische Asset-Fassade plus marker-artige öffentliche Graphics-Asset-Interfaces. Intern wird [TKingEngine.Modules\Assets\Loader\AssetLoader.cs](TKingEngine.Modules\Assets\Loader\AssetLoader.cs) auf pfadbasierte Asset-Auflösung umgebaut, während [TKingEngine.Modules\Shader\Manager\ShaderManager.cs](TKingEngine.Modules\Shader\Manager\ShaderManager.cs) nicht mehr öffentliche API implementiert, sondern interne Shader-Assets inkl. Stage-Erkennung, Caching und Übergabe an Graphics verwaltet.

Die Modulverdrahtung in [TKingEngine.Root\Engine\Modules\AssetsModule.cs](TKingEngine.Root\Engine\Modules\AssetsModule.cs) und [TKingEngine.Root\Engine\Modules\ShaderModule.cs](TKingEngine.Root\Engine\Modules\ShaderModule.cs) wird neu organisiert, sodass Assets die öffentliche Fassade bereitstellen und Shader nur noch intern angebunden werden. Danach aktualisiere ich alle alten Aufrufe und entferne verbliebene öffentliche Abhängigkeitslecks wie `ShaderAsset`/`ShaderStage`-Verwendungen außerhalb des internen Moduls.

## Key Files
- TKingEngine.API\Module\Assets\IAssets.cs - öffentliche Asset-Fassade
- TKingEngine.API\Module\Shader\IShader.cs - öffentliche Shader-Repräsentation statt Loader
- TKingEngine.Modules\Assets\Loader\AssetLoader.cs - pfadbasierte Asset-Auflösung
- TKingEngine.Modules\Assets\Manager\AssetManager.cs - generische Assets-Implementierung
- TKingEngine.Modules\Shader\Manager\ShaderManager.cs - interne Shader-Ladepipeline
- TKingEngine.Modules\Shader\Stages\ShaderStage.cs - internes Stage-Enum erweitern/isolieren
- TKingEngine.Root\Engine\Modules\AssetsModule.cs - neue Verdrahtung der öffentlichen Assets-Fassade
- TKingEngine.Root\Engine\Modules\ShaderModule.cs - interne Shader-Modulverdrahtung
- CyA\Source\CyAGame.cs - Umstellung des Game-Codes auf die neue API

## Risks & Open Questions
- Falls `IShader` aktuell außerhalb des Asset-Systems semantisch als benutzbares Shader-Objekt erwartet wird, muss die neue öffentliche Repräsentation kompatibel minimal gehalten werden.
- Der Graphics-Manager ist derzeit auf genau ein Vertex- und ein Fragment-Shader-Binary vor Init ausgelegt; die Refaktorierung darf diese bestehende Laufzeitannahme nicht unbemerkt brechen.
- Es kann weitere alte, auskommentierte oder historische Dateien geben; ich ändere nur aktive Projektdateien, sofern nichts anderes nötig ist.

## Steps
1. Öffentliche API-Ziele konkretisieren
2. Interne Asset- und Shader-Pipeline umbauen
3. Modulverdrahtung im Root anpassen
4. Verbrauchercode und Referenzen migrieren
5. Relevante Tests und Build validieren