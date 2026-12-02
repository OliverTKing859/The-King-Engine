Ich zerlege deine Foundation jetzt in **aufeinander aufbauende Implementierungsphasen**, die du einzeln an OpenCode geben kannst, jeweils zusammen mit der vollständigen Foundation.

Dabei ist das Ziel nicht, künstlich möglichst viele Phasen zu erzeugen. Jede Phase soll einen klaren architektonischen oder technischen Abschluss haben, damit OpenCode nicht gleichzeitig fünf miteinander verknüpfte Systeme umbaut.

**Regel für jede Phase:** OpenCode implementiert ausschließlich den Scope der aktuellen Phase, prüft die Auswirkungen auf bestehende Architektur, dokumentiert die Änderungen und meldet offene Entscheidungen. Du prüfst die Umsetzung, bevor wir die nächste Phase freigeben.

# **SHADER REWORK – Implementation Roadmap**

## **Phase 0 – Architectural Baseline & Rework Preparation**

Ziel: Das bestehende Repository als Ausgangspunkt für den Rework festlegen, bevor strukturelle Veränderungen vorgenommen werden.

**Umsetzung:**

- Bestehende Shader-bezogene Projekte, Klassen und Abhängigkeiten anhand des aktuellen Repository-Standes verifizieren.
- Bestehende Shader-Implementierungen und Übergangslösungen identifizieren.
- Bereits vorhandene Funktionalitäten und deren tatsächliche Verwendung dokumentieren.
- Abhängigkeiten zwischen Assets, Shader Module, Compiler, Graphics und Graphics Integration erfassen.
- Bestehende Architekturprobleme und notwendige Migrationen identifizieren.
- Die Foundation mit dem realen Ist-Zustand abgleichen.

**Ergebnis:**

Ein verifizierter Ausgangspunkt für die Umsetzung. Keine unnötigen Neuentwicklungen oder Änderungen, bevor die tatsächlichen Abhängigkeiten verstanden sind.

## **Phase 1 – Shader Ownership & Structural Separation**

Ziel: Die Verantwortlichkeiten der Shader-System-Komponenten sauber etablieren und bestehende Fehlzuordnungen beseitigen.

**Umsetzung:**

- Shader-spezifische Verantwortlichkeiten aus fremden Modulen herauslösen, sofern sie dort architektonisch falsch liegen.
- Shader-spezifische Hot-Reload-Verantwortlichkeiten aus TKE.Assets entfernen und dem Shader Module zuordnen.
- Direkte Abhängigkeiten auf konkrete Compilerimplementierungen im Shader Module beseitigen.
- Shader-Verantwortlichkeiten innerhalb der vorhandenen Projektstruktur entsprechend der Foundation ordnen.
- Root und Composition auf reine Wiring-Verantwortlichkeiten begrenzen.
- Bestehende Übergangsarchitektur identifizieren und gezielt ablösen.
- Unnötige Projektneugründungen vermeiden.

**Ergebnis:**

**Klare Ownership und saubere strukturelle Grenzen.**

Das Shader System ist strukturell von Asset System, Compiler-Wrapper, Graphics und Renderer getrennt, ohne bereits sämtliche Shader-Funktionalitäten neu zu implementieren.

## **Phase 2 – Shader Domain & Core Contracts**

Ziel: Das logische Fundament des Shader Systems etablieren.

**Umsetzung:**

- Shader-Domain-Konzepte und grundlegende Verträge definieren.
- Shader Source Asset, Source Unit, Compilation Request, Artifact, Program, Variant und Pipeline als getrennte Konzepte etablieren.
- Shader-Identitäten und erforderliche Metadaten definieren.
- Verantwortlichkeiten und Abhängigkeiten der Domain-Verträge festlegen.
- Compiler-agnostische Shader-Verträge etablieren.
- API- und Domain-Verträge von konkreten Compiler- und Graphics-API-Implementierungen isolieren.
- Bestehende Shader-Verträge auf die neue Domain-Struktur migrieren.

**Ergebnis:**

**Eine klare Shader Domain als Grundlage aller folgenden Implementierungen.**

## **Phase 3 – Compiler Integration & Capability Model**

Ziel: Compiler-Technologien austauschbar und über definierte Verträge nutzbar machen.

**Umsetzung:**

- Compiler-Integrationsverträge etablieren.
- Compiler-Capabilities explizit definieren.
- Compiler-Identität und Versionsinformationen abbilden.
- Compiler-Ausgabeformate und unterstützte Shader-Sprachen repräsentieren.
- Unterstützte Shader-Stages, Entry Points, Targets und relevante Optionen abbilden.
- Compiler-Wrapper in TKE.Infrastructure.ShaderCompiler entsprechend der Contracts integrieren.
- Bestehende Shaderc-Integration entsprechend migrieren.
- Compiler-spezifische Ressourcen, Optionsübersetzung und Diagnostik innerhalb der Wrapper kapseln.
- Compiler-Integration für weitere Technologien vorbereiten, ohne DXC bereits vollständig implementieren zu müssen.

**Ergebnis:**

**Ein austauschbares Compiler-Integrationsmodell.**

Die Shader Domain kann Compiler über definierte Verträge nutzen, ohne an Shaderc oder eine konkrete Technologie gebunden zu sein.

## **Phase 4 – Shader Source Processing & Dependency Model**

Ziel: Shader-Quellen kontrolliert aufbereiten und deren Abhängigkeiten nachvollziehbar machen.

**Umsetzung:**

- Shader Source Units etablieren.
- Shader-Source-Aufbereitung und Processing innerhalb des Shader Systems koordinieren.
- Source Language und Source Identity berücksichtigen.
- Include- und Import-Verarbeitung integrieren.
- Transitive Shader-Abhängigkeiten erfassen.
- Abhängigkeiten zwischen Shader-Quellen und verwendeten Source Units nachvollziehbar machen.
- Asset-System-Integration für Engine-, Game- und weitere Asset-Quellen etablieren.
- Source-Processing-Ergebnisse und ihre relevanten Metadaten verwalten.
- Source Processing von Compiler-Technologie und GPU-Ressourcen trennen.

**Ergebnis:**

**Ein nachvollziehbares Shader-Source- und Dependency-System.**

Shader-Quellen können aufbereitet und ihre Abhängigkeiten ermittelt werden, ohne dass Compiler oder Graphics Integration die Asset-Auflösung übernehmen.

## **Phase 5 – Compilation Request & Compilation Workflow**

Ziel: Die eigentliche Compilation-Orchestrierung innerhalb des Shader Modules etablieren.

**Umsetzung:**

- Compilation Requests vollständig abbilden.
- Compilation Request Validation etablieren.
- Compiler Resolution und Selection im Shader Module implementieren.
- Compiler-Capabilities gegen konkrete Requests prüfen.
- Compiler-Optionen und Konfiguration kontrolliert übergeben.
- Compiler Execution über die Compiler-Integration koordinieren.
- Cancellation unterstützen.
- Compilation Diagnostics strukturiert zurückgeben.
- Unsupported Requests explizit behandeln.
- Compilation Results und Status nachvollziehbar verwalten.
- Compiler-Wrapper ausschließlich über definierte Verträge verwenden.

**Ergebnis:**

**Ein compiler-unabhängiger Compilation Workflow.**

Das Shader Module entscheidet und orchestriert. Die Infrastructure führt die technologieabhängige Compiler-Integration aus.

## **Phase 6 – Artifact Identity, Registry & Management**

Ziel: Kompilierte Shader-Ergebnisse zuverlässig identifizieren, verwalten und wiederverwenden können.

**Umsetzung:**

- Compiled Shader Artifacts als immutable Ergebnisse etablieren.
- Artifact Identity implementieren.
- Identitätsrelevante Compilation-Inputs berücksichtigen.
- Artifact Registry etablieren.
- Mehrere Artifacts desselben Shader-Stages, Sources und Entry Points korrekt verwalten.
- Artifacts von Source Assets und Logical Programs trennen.
- Artifact Metadata und Compiler-Informationen verwalten.
- Registry Updates und Artifact Publication kontrolliert implementieren.
- Vorhandene Path- und Stage-basierte Registrierungen migrieren, sofern diese dem Zielmodell widersprechen.

**Ergebnis:**

**Ein zuverlässiges Artifact-Management-System.**

Kompilierte Ergebnisse sind eindeutig identifizierbar und nicht mehr lediglich über Dateipfad und Shader Stage zuzuordnen.

## **Phase 7 – Shader Program Architecture**

Ziel: Logical Shader Programs als eigenständige Konzepte etablieren und Graphics und Compute gleichberechtigt unterstützen.

**Umsetzung:**

- Shader Programs als eigenständige logische Entitäten implementieren.
- Graphics Programs etablieren.
- Compute Programs etablieren.
- Gemeinsame Program-Grundlagen nutzen, sofern architektonisch sinnvoll.
- Graphics-spezifische Anforderungen von Compute-spezifischen Anforderungen trennen.
- Shader-Stages und Entry Points innerhalb der Program-Modelle abbilden.
- Program Composition und Artifact-Zuordnung etablieren.
- Program Identity und Program State definieren.
- Mehrere Entry Points und geeignete Stage-Konfigurationen berücksichtigen.
- Vorhandene Vertex/Fragment-only Program-Modelle ablösen.
- Program Validation Grundlagen etablieren.

**Ergebnis:**

**Ein eigenständiges Graphics- und Compute-Program-Modell.**

Compute ist kein Sonderfall einer Graphics Pipeline und Graphics Programs sind nicht mehr dauerhaft auf Vertex und Fragment beschränkt.

## **Phase 8 – Shader Variants**

Ziel: Unterschiedliche Shader- und Program-Konfigurationen kontrolliert verwalten.

**Umsetzung:**

- Shader Variant Model etablieren.
- Variant Identity definieren.
- Defines und relevante Konfigurationen abbilden.
- Varianten mit Compilation Requests und Artifacts verbinden.
- Program Variants berücksichtigen.
- Variant Validation etablieren.
- Variant Configuration und Variant Lifecycle kontrolliert verwalten.
- Identitätsrelevante Variant Inputs berücksichtigen.
- Unkontrollierte Variant-Erzeugung und unnötige Variant-Duplikation vermeiden.

**Ergebnis:**

**Ein kontrolliertes Shader Variant System.**

Varianten werden als definierte Shader-Konfigurationen behandelt und nicht als zufällige Compiler-Optionen oder Dateinamen-Konventionen.

## **Phase 9 – Reflection & Logical Interface Validation**

Ziel: Shader-Interfaces erkennen, beschreiben und logisch validieren.

**Umsetzung:**

- Reflection Model etablieren.
- Reflection Results verwalten.
- Entry Points und Stage-Informationen erfassen.
- Resource Bindings und relevante GPU-Ressourcenanforderungen erfassen.
- Shader-Interfaces und relevante Schnittstelleninformationen abbilden.
- Resource Requirements und Layout-Informationen beschreiben.
- Specialization Constants berücksichtigen.
- Graphics Program Interface Validation etablieren.
- Compute Program Interface Validation etablieren.
- Logical Reflection von API-spezifischen Native Layouts trennen.
- Reflection und Validation an die Compiler- und Program-Architektur integrieren.

**Ergebnis:**

**Ein compiler- und backend-neutraler Reflection- und Validierungsgrundlagen.**

Shader-Interfaces können analysiert und logical validiert werden, ohne native GPU-Layouts zum Eigentümer des Reflection-Modells zu machen.

## **Phase 10 – TKE.Graphics Shader & Pipeline Contracts**

Ziel: Die backend-neutralen GPU-Verträge für Shader Modules, Graphics Programs und Compute Programs etablieren.

**Umsetzung:**

- Backend-neutrale GPU Shader Module Contracts etablieren.
- Resource Binding Concepts etablieren.
- Resource Layout Contracts etablieren.
- Pipeline Layout Contracts etablieren.
- Graphics Pipeline Descriptions etablieren.
- Compute Pipeline Descriptions etablieren.
- Graphics- und Compute-spezifische Pipeline-Anforderungen voneinander trennen.
- Shader-related GPU Contracts in TKE.Graphics integrieren.
- Backend-neutrale Pipeline-Konfigurationen etablieren.
- Shader System Concepts von Native GPU Objects trennen.
- SPIR-V nicht als universelle Graphics-Abstraktion voraussetzen.
- Graphics Contracts mit Logical Programs und Reflection-Informationen verbinden.

**Ergebnis:**

**Eine backend-neutrale Shader- und Pipeline-Grundlage innerhalb von TKE.Graphics.**

TKE.Graphics definiert GPU-Verträge und Beschreibungen, aber keine Compiler-Orchestrierung oder native API-Implementierungen.

## **Phase 11 – Graphics API Integration & Pipeline Implementation**

Ziel: Die neuen Graphics- und Compute-Shader-Verträge in die tatsächliche GPU-Integration überführen.

**Umsetzung:**

- Graphics Integration an die neuen TKE.Graphics Contracts anbinden.
- Native Shader Module Creation etablieren.
- Resource Binding und Resource Layout Translation integrieren.
- Native Pipeline Layouts implementieren.
- Native Graphics Pipeline Creation implementieren.
- Native Compute Pipeline Creation implementieren.
- API-spezifische Pipeline-Validierung integrieren.
- Native Pipeline Management etablieren.
- Native Resource Lifetime und Synchronization berücksichtigen.
- Bestehende Vulkan-Integration entsprechend migrieren.
- Graphics- und Compute-Pipeline-Integration voneinander abgrenzen.
- Bestehende Pipeline Invalidation und Path-basierte Shader-Zuordnung migrieren.

**Ergebnis:**

**Eine funktionierende Graphics- und Compute-Pipeline-Integration auf Basis der neuen Architektur.**

Der Schwerpunkt der initialen Implementierung liegt auf dem tatsächlich vorhandenen und verwendeten Graphics Backend. OpenGL und DX12 werden nicht künstlich vorgezogen, wenn ihre Implementierung in der aktuellen Phase nicht erforderlich ist.

## **Phase 12 – Shader Hot Reload & Dependency-aware Updates**

Ziel: Shader-Änderungen kontrolliert durch das gesamte Shader System propagieren, ohne funktionierende GPU-Ressourcen unnötig zu beschädigen.

**Umsetzung:**

- Shader Hot Reload Workflow im Shader Module etablieren.
- Asset Change Notifications integrieren.
- Dependency-aware Invalidation implementieren.
- Compilation Generations etablieren.
- Superseded Compilation Requests erkennen.
- Cancellation und stale-result rejection integrieren.
- Hintergrundkompilierung integrieren.
- Artifact Validation vor Publication und Replacement berücksichtigen.
- Program Updates koordinieren.
- Pipeline Invalidation und Replacement koordinieren.
- Render-Thread Replacement etablieren.
- Native Resource Retirement berücksichtigen.
- Last-Known-Good Behavior sicherstellen.
- Fehlgeschlagene Updates ohne unnötige Invalidierung bestehender funktionierender Pipelines behandeln.

**Ergebnis:**

**Ein generation-aware, dependency-aware Shader Hot Reload System.**

Shader-Änderungen werden kontrolliert verarbeitet und nur dann in die laufende GPU-Ausführung übernommen, wenn die aktualisierten Shader und ihre Pipeline-Integration erfolgreich validiert und bereitgestellt werden können.

## **Phase 13 – Threading, Lifecycle & Resource Safety**

Ziel: Das gesamte Shader System in TKEs Threading-, Lifecycle- und Ownership-Modell integrieren.

**Umsetzung:**

- Shader-System Thread Ownership überprüfen und etablieren.
- Compilation Worker Integration mit dem Engine Worker Pool umsetzen.
- Unkontrollierte Task-basierte Scheduling-Mechanismen entfernen, sofern sie dem Engine-Modell widersprechen.
- Thread-safe Registry Operations etablieren.
- Artifact Publication und Program Updates kontrolliert implementieren.
- GPU Resource Operations mit Graphics Thread Ownership koordinieren.
- Native Resource Destruction und Deferred Retirement integrieren.
- Lifecycle Integration vollständig umsetzen.
- Build → Config → Wire → Validate → Activate → Runtime → Shutdown → Dispose berücksichtigen.
- Compiler Resource Lifetime integrieren.
- Pending Compilation Work beim Shutdown kontrollieren.
- Shader Watchers, Registries und Program Lifetime berücksichtigen.
- Fehlerhafte Lifecycle-Übergänge und unkontrollierte Ressourcenfreigaben verhindern.

**Ergebnis:**

**Ein vollständig in den Engine-Lifecycle und das Threading-Modell integriertes Shader System.**

## **Phase 14 – Developer API & Workflow**

Ziel: Shader-System-Funktionalitäten für Engine- und Game-Developer zugänglich machen.

**Umsetzung:**

- Public Shader API auf Basis der etablierten Domain und Program Architecture entwickeln.
- Shader Program Access etablieren.
- Graphics Program Workflow etablieren.
- Compute Program Workflow etablieren.
- Artifact- und Variant-Zugriff über geeignete API-Mechanismen ermöglichen.
- Shader-Konfiguration und Compilation Requests abstrahieren.
- Entwicklerfreundliche Shader-Registrierung und Nutzung etablieren.
- Shader System API von konkreten Compiler-Technologien isolieren.
- Native Graphics API Details aus der grundlegenden Shader API fernhalten.
- CyA und bestehende Engine Consumer auf die neue API migrieren.
- Bestehende Shader Consumer und Render-Systeme entsprechend anpassen.

**Ergebnis:**

**Eine konsistente, zugängliche und erweiterbare Shader API.**

Engine- und Game-Developer können Shader nutzen, ohne sich im normalen Workflow mit Compiler-Wrappern oder Native GPU Objects auseinandersetzen zu müssen.

## **Phase 15 – Integration, Stabilization & Architectural Verification**

Ziel: Das gesamte Rework gegen die Foundation überprüfen und die neue Architektur stabilisieren.

**Umsetzung:**

- Bestehende Shader Consumer vollständig überprüfen.
- Engine Shader Assets migrieren.
- CyA Shader Assets und Shader Consumer migrieren.
- Graphics und Compute Workflows überprüfen.
- Compilation und Artifact Management überprüfen.
- Reflection und Validation überprüfen.
- Hot Reload unter realistischen Szenarien überprüfen.
- Threading und Lifecycle Verhalten überprüfen.
- Compiler-Integration und Capability Handling überprüfen.
- Architectural Ownership und Dependency Boundaries überprüfen.
- Bestehende transitional implementations entfernen.
- Unnötige Legacy Shader Structures entfernen.
- Dokumentation und Architekturentscheidungen aktualisieren.
- Verbleibende Probleme, Einschränkungen und zukünftige Aufgaben dokumentieren.

**Ergebnis:**

**Ein vollständig integriertes, überprüftes und stabilisiertes Shader System entsprechend der SHADER REWORK Foundation.**

# **Was ausdrücklich nicht Bestandteil dieser initialen Implementierungsphasen ist**

Damit OpenCode nicht aus einer Architekturvorgabe einen unkontrollierten Großumbau macht:

| Thema                             | Behandlung                                                                                              |
| --------------------------------- | ------------------------------------------------------------------------------------------------------- |
| DXC vollständig implementieren    | Vorbereiten, aber nur implementieren, wenn die Phase bzw. vorhandene Anforderungen es notwendig machen. |
| OpenGL vollständig implementieren | Nicht automatisch Bestandteil des initialen Reworks.                                                    |
| DX12 vollständig implementieren   | Nicht automatisch Bestandteil des initialen Reworks.                                                    |
| Raytracing                        | Architektonisch berücksichtigen, nicht implementieren.                                                  |
| Mesh / Task Shaders               | Architektonisch berücksichtigen, nicht implementieren.                                                  |
| Modding Shader System             | Future consideration, kein initialer Implementierungsauftrag.                                           |
| Disk Cache                        | Architektur vorbereiten, Implementierung bei Bedarf separat.                                            |
| Vollständiges GPU Voxel Meshing   | Shader System stellt die Grundlage bereit, Meshing selbst gehört nicht zum Rework.                      |
| Renderer-Neubau                   | Nur notwendige Anpassungen an Shader-Integration und Consumer.                                          |
| Komplettes Graphics Rework        | Nicht Bestandteil, sofern die neue Shader-Architektur keine konkret notwendigen Änderungen verlangt.    |

# **Regeln für OpenCode bei jeder Phase**

Diese Regeln sollten Bestandteil jedes einzelnen Phase-Prompts sein und nicht nur in der Foundation stehen.

1. **Foundation Compliance:** Die gesamte Foundation ist verbindliche Architekturvorgabe. Die aktuelle Phase darf ihr nicht widersprechen.
2. **Phase Scope:** Ausschließlich die Aufgaben der aktuellen Phase implementieren. Keine vorgezogenen Folgephasen.
3. **Repository Verification:** Bestehenden Code, Verträge und Abhängigkeiten vor Änderungen überprüfen.
4. **Architectural Ownership:** Keine Verantwortlichkeiten in fremde Module verschieben, nur weil die Implementierung dort einfacher wäre.
5. **No Premature Abstraction:** Keine unnötigen Projekte, Interfaces, Services oder generischen Frameworks erstellen.
6. **No Silent Decisions:** Wesentliche Architekturentscheidungen, die nicht durch die Foundation gedeckt sind, müssen aufgezeigt und begründet werden.
7. **No Unnecessary Legacy:** Transitional Implementierungen nicht dauerhaft konservieren, wenn sie im Scope der Phase ersetzt werden.
8. **Compatibility:** Bestehende Consumer und Funktionalitäten berücksichtigen. Breaking Changes innerhalb des Engine-Reworks sind zulässig, müssen aber bewusst umgesetzt und migriert werden.
9. **Verification:** Builds, Tests und relevante Prüfungen durchführen, soweit technisch möglich.
10. **Review Report:** Nach Abschluss einen strukturierten Bericht liefern, der Implementierung, geänderte Projekte, Architekturentscheidungen, Tests, verbleibende Probleme und Abweichungen zur Foundation umfasst.
11. **Stop After Phase:** Nach Abschluss der aktuellen Phase stoppen. Keine nächste Phase automatisch starten.
12. **Review Gate:** Die nächste Phase beginnt erst nach deinem ausdrücklichen Auftrag.

## **Meine Empfehlung für die tatsächliche Reihenfolge**

**Jetzt bereit für die Umsetzung.**

Die Foundation bleibt das übergeordnete Dokument. Die 16 Phasen sind daraus abgeleitete, einzeln ausführbare Implementierungsaufträge.

**Phase 0**

Baseline & Vorbereitung

Als Erstes

OpenCode verifiziert zunächst den tatsächlichen Ist-Zustand und erstellt die Grundlage für den Umbau. Noch keine Architekturveränderungen.

Ich würde die Phasen genau so als Ausgangspunkt nehmen. Phase 0 ist dabei kein unnötiger Bürokratie-Schritt: Wir haben zwar bereits einen Audit-Bericht, aber OpenCode muss die aktuelle Repository-Situation für den konkreten Implementierungszeitpunkt noch einmal verifizieren.

Danach beginnt Phase 1 mit den tatsächlichen strukturellen Änderungen.

Damit haben wir endlich eine klare Route für **SHADER REWORK**, die wir nicht jedes Mal neu erfinden müssen.

---

Bei Shader Source Unit und ShaderSourceContracts, die Klassen alle splitten