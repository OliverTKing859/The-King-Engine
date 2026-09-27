# Phase 2 – Graphics Blueprint
## Understanding
Es soll ausschließlich die zweite Migrationsphase umgesetzt werden: `TKingEngine.Graphics` soll erstmals als klare GPU-Infrastruktur-Sprache strukturiert werden, ohne den bestehenden Vulkan-Runtime-Pfad zu brechen. Dabei sollen nur sinnvolle Blueprint-Typen und offensichtliche Infrastruktur-Verschiebungen eingeführt werden; Shader-, Renderer- und Backend-Migrationen bleiben für spätere Phasen zurückgestellt.
## Assumptions
- Der bestehende Build und der aktuelle Vulkan-Pfad müssen nach der Phase weiterhin kompilieren und grundsätzlich startbar bleiben.
- `GraphicsExtent` ist der offensichtlichste Kandidat für eine echte Graphics-Primitive und kann in dieser Phase in ein neues `Primitives`-Modell überführt werden.
- Andere `Graphics.Data`-Typen wie `ShaderBinary`, `ShaderStage`, `GraphicsFrame` und `Vertex` bleiben zunächst bestehen, weil ihre vollständige Domänenverschiebung erst in Phase 3+ vorgesehen ist.
## Approach
Ich analysiere zunächst die aktuelle Dateistruktur und die Referenzen im Projekt `TKingEngine.Graphics`, um den kleinsten tragfähigen Blueprint zu definieren. Danach führe ich eine neue Struktur unter `Device`, `Presentation`, `Resources`, `Pipeline`, `Binding`, `Commands` und `Backend` ein. Die neuen Typen bleiben bewusst klein: abstrakte GPU-Infrastruktur-Contracts mit klarer Dokumentation, aber ohne spekulative API-Flächen. Parallel verschiebe ich `GraphicsExtent` in ein neues `GraphicsExtent2D`-Primitive und aktualisiere die betroffenen Referenzen im bestehenden Runtime-Pfad.

Für die aktuelle Kompatibilität bleibt der bestehende Legacy-Pfad mit `GraphicsFrame`, `GraphicsSurfaceInfo`, `ShaderBinary`, `ShaderStage`, `Vertex`, `GraphicsManager` und dem aktuellen `IGraphicsBackend` erhalten. Abschließend validiere ich die Änderungen per Build und prüfe, ob Testprojekte vorhanden sind.
## Key Files
- TKingEngine.Graphics/TKingEngine.Graphics.csproj - Zielprojekt der neuen Blueprint-Struktur
- TKingEngine.Graphics/Data/GraphicsExtent.cs - offensichtlicher Infrastrukturtyp, der in `Primitives` verschoben werden soll
- TKingEngine.Graphics/Data/GraphicsSurfaceInfo.cs - verbleibt vorerst als Presentation-Boundary im Legacy-Pfad
- TKingEngine.Graphics/Backend/IGraphicsBackend.cs - bestehender Legacy-Backend-Vertrag, der mit der Blueprint-Struktur koexistieren muss
- TKingEngine.Modules/Graphics/Manager/GraphicsManager.cs - bestehender Adapter, der künftig auf `GraphicsDevice`/`Presentation` ausgerichtet bleibt
- TKingEngine.Root/Engine/Modules/GraphicsModule.cs - aktueller Graphics-Einstiegspunkt mit Presentation-Projektion
- TKingEngine.Modules/Renderer/Manager/RendererManager.cs - nutzt aktuell `GraphicsExtent` und muss auf das neue Primitive umgestellt werden
- TKingEngine.Graphics/API/SilkNet/Vulkan/VulkanBackend.cs - bestehender Vulkan-Pfad, der kompatibel bleiben muss
## Risks & Open Questions
- Das Umstellen von `GraphicsExtent` auf `GraphicsExtent2D` darf keine impliziten Gleichheits- oder Namespace-Annahmen im aktuellen Runtime-Pfad brechen.
- Einige Blueprint-Typen werden vorerst nur dokumentierende Contracts sein; sie müssen trotzdem architektonisch sinnvoll und nicht spekulativ bleiben.
- Wenn weitere `Graphics.Data`-Typen physisch verschoben würden, könnte dies Phase 3 vorwegnehmen; deshalb bleibt die Verschiebung in Phase 2 auf offensichtliche Infrastruktur beschränkt.
## Steps
1. Prüfe die aktuelle Graphics-Dateistruktur und Extent-Verwendungen
2. Erstelle die neue Graphics-Blueprint-Struktur mit minimalen Contracts
3. Überführe GraphicsExtent in GraphicsExtent2D und aktualisiere Referenzen
4. Richte GraphicsManager und Backend-Dokumentation auf die Blueprint-Rollen aus
5. Validiere Build und Testsituation