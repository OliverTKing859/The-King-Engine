# Phase 5 – Mesh
## Understanding
Phase 5 führt Mesh als ersten echten Consumer der API-neutralen Graphics-Architektur ein. Dafür muss eine engine-seitige Mesh-Domain ohne Vulkan-Bezug geschaffen, das MeshModule zur Nutzung von Graphics-Abstraktionen erweitert und die Buffer-Kette bis in das Vulkan-Backend sauber getrennt umgesetzt werden.
## Assumptions
- Phase 1–4 sind bereits abgeschlossen und der aktuelle Vollbuild ist grün.
- Bestehende Mesh-Typen oder Services dürfen angepasst werden, solange keine Themen außerhalb des freigegebenen Scopes vorweggenommen werden.
- `GraphicsBuffer` ist die zentrale GPU-Buffer-Abstraktion und kann in dieser Phase erweitert oder bereinigt werden, falls Vulkan-Annahmen darin stecken.
## Approach
Zuerst wird die bestehende Mesh- und Graphics-Struktur untersucht, insbesondere `IMesh`, `MeshManager`, `GraphicsBuffer` und die vorhandenen Vulkan-Buffer-/Mesh-Typen. Danach wird eine kleine, API-neutrale Mesh-Domain mit Vertexdaten, Indexdaten und Layout eingeführt und das Mesh-Modul so umgebaut, dass es daraus GPU-Ressourcen ausschließlich über `TKE.Graphics` erzeugt. Anschließend wird die Vulkan-Seite auf eine konkrete `GraphicsBuffer`-Umsetzung ausgerichtet, sodass die Kette Mesh → MeshModule → GraphicsDevice → GraphicsBuffer → VulkanBuffer konsistent ist.

Die Änderungen bleiben bewusst auf Mesh-Ressourcen und Buffer-Erzeugung begrenzt. Validiert werden Build, vorhandene Tests und die Abhängigkeitsgrenzen, insbesondere dass `TKE.Graphics` keine Vulkan-Semantik nach außen trägt und `MeshModule` keine direkte Vulkan-Referenz erhält.
## Key Files
- TKingEngine.API/Module/Mesh/IMesh.cs - bestehender Mesh-Vertrag, wahrscheinlich Startpunkt für die Domain
- TKingEngine.Modules/Mesh/MeshManager.cs - bestehendes Mesh-Modul bzw. Service
- TKingEngine.Graphics/Resources/GraphicsBuffer.cs - API-neutrale Buffer-Abstraktion
- TKingEngine.Graphics/Device/GraphicsDevice.cs - Device-Abstraktion für Buffer-Erzeugung
- TKingEngine.Graphics/API/SilkNet/Vulkan/VkResource/VkVertexBuffer/VulkanVertexBuffer.cs - vorhandene Vulkan-Buffer-Implementierung
- TKingEngine.Graphics/API/SilkNet/Vulkan/VkResource/VkMesh/VulkanMesh.cs - bestehende Vulkan-Mesh-Ressource, vermutlich Legacy/Übergang
## Risks & Open Questions
- Es ist noch offen, wie weit bestehende Mesh-Verträge bereits produktiv genutzt werden und wie kompatibel die neue Domain dazu bleiben muss.
- Möglicherweise fehlt noch eine API-neutrale Buffer-Beschreibung für Usage/Layout; diese muss dann minimal eingeführt werden.
- Falls `GraphicsDevice` aktuell keine Ressourcenerzeugung außer Command-Encoding besitzt, ist eine kleine Erweiterung in dieser Phase nötig.
## Steps
1. Untersuche Mesh- und Graphics-Basis
2. Entwerfe API-neutrale Mesh- und Buffer-Verträge
3. Implementiere Mesh-Domain und Mesh-GPU-Ressourcen
4. Erweitere GraphicsDevice und GraphicsBuffer für Mesh-Uploads
5. Implementiere VulkanBuffer-basierte Backend-Umsetzung
6. Binde MeshModule an die Graphics-Abstraktionen
7. Validiere Build, Tests und Architekturgrenzen