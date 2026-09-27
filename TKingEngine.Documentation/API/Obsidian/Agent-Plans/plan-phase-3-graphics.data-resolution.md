# Phase 3 – Graphics.Data Resolution
## Understanding
Die Aufgabe ist, den Sammelnamespace `TKE.Graphics.Data` anhand semantischer Ownership aufzulösen, bestehende Zieltypen bevorzugt zu verwenden und dabei den aktuellen Runtime-/Vulkan-Pfad funktionsfähig zu halten.
## Assumptions
- Phase 1 und Phase 2 sind bereits umgesetzt und der Workspace ist aktuell buildbar.
- Es gibt wahrscheinlich nur wenige verbleibende Typen unter `TKingEngine.Graphics\Data`, aber ihre Verwendungen können projektübergreifend sein.
- Shader- und Mesh-Domains sind noch nicht vollständig ausgebaut; deshalb können minimale vorbereitende Strukturen nötig sein.
## Approach
Ich erfasse zuerst alle Dateien und Verwendungen von `TKE.Graphics.Data` sowie die relevanten vorhandenen Zieltypen in `Graphics`, `Shader` und möglichen Mesh-/Renderer-Bereichen. Danach migriere ich jeden Typ gemäß seiner fachlichen Bedeutung: vorhandene Zieltypen wie `GraphicsExtent2D` und `PresentationDescription` werden bevorzugt, neue Zieltypen werden nur minimal und in der richtigen Domain eingeführt. Anschließend entferne ich den produktiven Sammelnamespace, halte unvermeidbare Legacy-Pfade minimal kompatibel und validiere die Lösung per Build und vorhandenen Tests.

Die Hauptarbeit wird in `TKingEngine.Graphics\Data`, den referenzierenden Modulen unter `TKingEngine.Modules`, dem Root-Wiring und dem Vulkan-Legacy-Pfad stattfinden. Falls für Shader oder Mesh noch keine passenden Domaintypen existieren, werden nur die kleinstmöglichen neutralen Typen in den passenden Projekten/Namespaces ergänzt, ohne Phase 4 oder spätere Mesh-Arbeit vorwegzunehmen.
## Key Files
- TKingEngine.Graphics\Data\* - Ausgangspunkt aller zu migrierenden Sammeltypen
- TKingEngine.Graphics\Presentation\PresentationDescription.cs - bevorzugter Zieltyp für Presentation-Beschreibung
- TKingEngine.Graphics\Primitives\GraphicsExtent2D.cs - kanonischer Graphics-Primitive
- TKingEngine.Graphics\API\SilkNet\Vulkan\* - Legacy-Adapter, die kompatibel bleiben müssen
- TKingEngine.Modules\Renderer\Manager\RendererManager.cs - mögliche `GraphicsFrame`-Abhängigkeit
- TKingEngine.Modules\Graphics\Manager\GraphicsManager.cs - aktuelle Übergabe in den Backend-Pfad
- TKingEngine.Root\Engine\Modules\ShaderModule.cs - möglicher Einstiegspunkt für Shader-Domain-Artefakte
## Risks & Open Questions
- `GraphicsFrame` kann noch tief im aktuellen Renderpfad verankert sein und muss vermutlich bewusst als Legacy-Typ verbleiben oder minimal verlagert werden.
- Für Shader/Mesh kann die richtige Ziel-Domain projektseitig bereits anders benannt sein als erwartet; das muss vor Änderungen geprüft werden.
- Eine vollständige Entfernung einzelner Legacy-Typen kann den Vulkan-Pfad destabilisieren, daher sind begrenzte Übergangslösungen möglich.
## Steps
1. Erfasse Graphics.Data-Bestand und bestehende Ziel-Domains
2. Analysiere projektweite Verwendungen der Data-Typen
3. Migriere Presentation- und Window-Typen in die richtige Domain
4. Migriere Shader- und Mesh-bezogene Data-Typen in passende Zielstrukturen
5. Bereinige verbleibende Graphics.Data-Referenzen und Legacy-Nutzung
6. Validiere Build und verfügbare Tests
7. Prüfe die finalen Architekturgrenzen und fasse die Migration zusammen