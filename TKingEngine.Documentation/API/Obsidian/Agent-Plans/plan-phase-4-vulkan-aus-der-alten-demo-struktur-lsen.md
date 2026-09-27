# Phase 4 – Vulkan aus der alten Demo-Struktur lösen
## Understanding
Die Aufgabe ist, die monolithische Vulkan-Demo-Struktur um `VulkanContext`, `VulkanScene` und `VulkanRenderer` in getrennte Graphics-/Vulkan-Verantwortlichkeiten zu überführen, ohne bereits die finale Renderer- oder Command-Architektur vollständig zu bauen.
## Assumptions
- Phase 3 ist abgeschlossen und der Workspace ist aktuell buildbar.
- Der bestehende Runtime-Testpfad mit Demo-Dreieck und Legacy-`RenderFrame(GraphicsFrame)` muss weiterhin funktionieren.
- Bereits vorhandene Blueprint-Typen in `TKingEngine.Graphics` sollen jetzt erstmals sinnvoll angebunden werden, aber nur mit minimal notwendiger API.
## Approach
Ich analysiere zuerst die tatsächlichen Verantwortlichkeiten in `VulkanContext`, `VulkanRenderer`, `VulkanScene`, den Vulkan-Ressourcenklassen und den vorhandenen `TKingEngine.Graphics`-Blueprints. Danach extrahiere ich die heute bereits klar trennbaren Verantwortlichkeiten in konkrete Vulkan-Komponenten für Device, Presentation, Pipeline, Shader und Command-Ausführung sowie in passende backend-neutrale `Graphics`-Konzepte. Bestehende Demo-/Legacy-Logik bleibt nur als kleine, explizite Übergangsbrücke erhalten und darf die neue Struktur nicht dominieren.

Die zentrale technische Leitlinie ist: `TKingEngine.Graphics` beschreibt GPU-Bedeutungen, die Vulkan-Schicht implementiert sie. `VulkanScene` soll als Konzept verschwinden; Testgeometrie darf nur noch als kleine Demo-/Legacy-Ressource existieren. `VulkanRenderer` darf nicht weiter als Sammelcontainer für Backend-, Präsentations- und Renderentscheidungslogik fungieren. `GraphicsManager` bleibt Lifecycle-/Composition-Adapter und wird nicht zum Renderer erweitert.
## Key Files
- TKingEngine.Graphics\API\SilkNet\Vulkan\VulkanContext.cs - aktueller monolithischer Vulkan-Kompositionscontainer
- TKingEngine.Graphics\API\SilkNet\Vulkan\VulkanBackend.cs - aktueller Backend-Einstiegspunkt
- TKingEngine.Graphics\API\SilkNet\Vulkan\VkRender\VkRenderer\VulkanRenderer.cs - gemischte Render-/Backend-Verantwortung
- TKingEngine.Graphics\API\SilkNet\Vulkan\VkResource\VkScene\VulkanScene.cs - Demo-Szenencontainer, der als Architekturkonzept verschwinden soll
- TKingEngine.Graphics\API\SilkNet\Vulkan\VkResource\VkVertexBuffer\VulkanVertexBuffer.cs - bestehende Buffer-Ressource
- TKingEngine.Graphics\Device\GraphicsDevice.cs - neutraler Geräte-Blueprint
- TKingEngine.Graphics\Presentation\* - vorbereitete Presentation-Grenzen
- TKingEngine.Graphics\Resources\* - vorbereitete GPU-Ressourcen-Blueprints
- TKingEngine.Graphics\Commands\GraphicsCommandEncoder.cs - vorbereitete Command-Blueprints
- TKingEngine.Modules\Graphics\Manager\GraphicsManager.cs - Lifecycle- und Backend-Besitzer
## Risks & Open Questions
- Die aktuelle Vulkan-Laufzeit ist vermutlich eng um `VulkanContext` verdrahtet; zu aggressive Extraktion kann Resize/Shutdown beschädigen.
- Einige `Graphics`-Blueprints könnten für reale Anbindung noch zu minimal sein; dort sind kleine, gezielte Erweiterungen erlaubt, aber keine God-APIs.
- Der Demo-Dreieck-Pfad muss als Testpfad erhalten bleiben, ohne erneut eine implizite Scene-Architektur im Backend zu etablieren.
## Steps
1. Analysiere die Vulkan- und Graphics-Verantwortlichkeiten im Ist-Zustand
2. Entwerfe die minimale Zielverdrahtung für Device-, Presenter- und Legacy-Demo-Komponenten
3. Extrahiere Presentation- und Device-Verantwortung aus VulkanContext
4. Entkopple VulkanScene in eine explizite Demo-/Legacy-Ressource
5. Reduziere VulkanRenderer auf Ausführungsverantwortung und entzerre gemischte Logik
6. Verbinde Graphics-Blueprints mit den neuen Vulkan-Komponenten
7. Validiere Build, Grenzen und verbleibende Legacy-Strukturen