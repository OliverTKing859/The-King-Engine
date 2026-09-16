# Phase 1 – Architecture Boundaries
## Understanding
Die Aufgabe ist, ausschließlich Phase 1 der Graphics-Architektur umzusetzen: Verantwortlichkeiten schärfen, vermeidbare Schichtabhängigkeiten entfernen und den bestehenden Runtime-Pfad unverändert lassen. Es sollen keine Graphics-, Shader-, Vulkan- oder Renderer-Migrationen stattfinden, sondern nur minimale, begründete Boundary-Änderungen.
## Assumptions
- Der bestehende Runtime-Pfad über Window → Graphics → Renderer → Vulkan muss unverändert kompilieren und grundsätzlich lauffähig bleiben.
- Die auffällige Abhängigkeit `TKingEngine.Graphics -> TKingEngine.Composition` und `TKingEngine.Infrastructure -> TKingEngine.Composition` stammt primär aus dem `IService`-Marker und ist potenziell entfernbar.
- `TKingEngine.Modules -> TKingEngine.Graphics` bleibt in Phase 1 bewusst bestehen, weil die aktuelle Laufzeit darauf basiert.
## Approach
Ich prüfe zunächst die tatsächlichen `using`- und Projekt-Referenzen in `TKingEngine.Graphics` und `TKingEngine.Infrastructure`, um nur echte Boundary-Verletzungen anzugehen. Anschließend entferne ich die vermeidbare Composition-Kopplung über den Service-Marker in den Composition-Serviceverträgen und den backendnahen Service-Interfaces, und schärfe die XML-Dokumentation in den Boundary-relevanten Klassen wie [IGraphics](TKingEngine.API/Module/Graphics/IGraphics.cs), [GraphicsManager](TKingEngine.Modules/Graphics/Manager/GraphicsManager.cs), [IGraphicsBackend](TKingEngine.Graphics/Backend/IGraphicsBackend.cs), [GraphicsBackendBinding](TKingEngine.Modules/Graphics/Binding/GraphicsBackendBinding.cs), [GraphicsModule](TKingEngine.Root/Engine/Modules/GraphicsModule.cs), [RendererManager](TKingEngine.Modules/Renderer/Manager/RendererManager.cs), [RendererModule](TKingEngine.Root/Engine/Modules/RendererModule.cs) und [ShaderModule](TKingEngine.Root/Engine/Modules/ShaderModule.cs).

Zum Schluss validiere ich die Änderungen per Testsuche und Solution-Build. Dabei dokumentiere ich implizit, welche Abhängigkeiten bewusst bestehen bleiben und welche erst in späteren Phasen adressiert werden.
## Key Files
- TKingEngine.Composition/Services/Context/IServiceContext.cs - Service-API, über die die Composition-Kopplung entfallen kann
- TKingEngine.Composition/Services/Context/ServiceContext.cs - konkrete Serviceablage mit aktuellem `IService`-Marker
- TKingEngine.Composition/Services/Registry/IServiceRegistry.cs - Registrierungsvertrag mit aktuellem `IService`-Constraint
- TKingEngine.Composition/Services/Registry/ServiceRegistry.cs - konkrete Service-Registrierung
- TKingEngine.Graphics/TKingEngine.Graphics.csproj - enthält die vermeidbare ProjectReference auf Composition
- TKingEngine.Infrastructure/TKingEngine.Infrastructure.csproj - enthält die vermeidbare ProjectReference auf Composition
- TKingEngine.Graphics/Backend/Services/IGraphicsBackendServices.cs - backendnahes Service-Interface mit unnötiger Composition-Abhängigkeit
- TKingEngine.Infrastructure/Window/Backend/Services/IWindowBackendServices.cs - Infrastruktur-Servicevertrag mit unnötiger Composition-Abhängigkeit
- TKingEngine.Root/Engine/Modules/GraphicsModule.cs - zentrale Boundary-Dokumentation des aktuellen Graphics-Moduls
- TKingEngine.Modules/Graphics/Manager/GraphicsManager.cs - Rolle des Graphics-Managers im Ist-Zustand
## Risks & Open Questions
- Das Entfernen des `IService`-Constraints darf keine versteckten generischen Annahmen in Composition brechen.
- Es ist möglich, dass weitere Composition-Usings in `TKingEngine.Graphics` oder `TKingEngine.Infrastructure` existieren; diese müssen geprüft werden, bevor ProjectReferences entfernt werden.
- Phase 1 darf keine Logikänderung verursachen; deshalb bleiben Methodensignaturen und Runtime-Flows in Graphics/Renderer/Vulkan unverändert.
## Steps
1. Prüfe verbleibende Composition-Abhängigkeiten in Graphics und Infrastructure
2. Entkopple die Service-Verträge vom IService-Marker
3. Entferne vermeidbare Project References auf Composition
4. Schärfe Boundary-Dokumentation in API-, Module- und Graphics-Typen
5. Validiere Build und Testsituation