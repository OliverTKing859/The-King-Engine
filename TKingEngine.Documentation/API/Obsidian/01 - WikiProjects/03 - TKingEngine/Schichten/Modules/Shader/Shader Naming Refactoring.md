# Shader Naming Refactoring – TKE.API ↔ TKE.Internal

Stand: 23.12.2026
Status: Abgeschlossen – Solution-Build fehlerfrei, 90/90 Shader-Tests bestanden.

## Ausgangslage

Klassen und Typen aus `TKingEngine.API` (`TKingEngine.API.Module.Shader`) waren teilweise
1:1 mit Typen aus `TKingEngine.Internal` (`TKingEngine.Internal.Shader.*`) gespiegelt.
Da `TKingEngine.Internal` auf `TKingEngine.API` verweist, erzeugen beide Namespaces in
Consumer-Dateien (v. a. `TKingEngine.Modules.Shader`) echte Mehrdeutigkeiten (CS0104).
Die Folgen im Bestand:

- Vollqualifizierte Typnamen wie `TKingEngine.Internal.Shader.Domain.ShaderProgramId`
  oder `API.Module.Shader.IShaderProgram` an über 100 Stellen.
- Alias-Konstruktionen (`using InternalStage = ...`, `using ShaderStage = ...`,
  `using PublicShaderProgram = ...`, `using ApiProgram = ...` u. a.) als Dauerlösung.
- Eine inkompilierbare Zwischenstufe in `ShaderFacade.cs` (ungültige
  `using`-Direktive auf einen Typ, verwaiste Alias-Referenzen).

**Ursache:** Die interne Ebene hat die Namen der öffentlichen Ebene dupliziert, statt
eigenständige, fachlich korrekte Namen für ihre tatsächliche Verantwortung zu vergeben.

## Grundsatz

- `TKingEngine.API` bleibt der stabile öffentliche Vertrag – **keine Namensänderungen**.
- `TKingEngine.Internal` erhält eigenständige Namen, die die interne Verantwortung
  beschreiben (Domänenmodell statt API-Spiegel).
- Keine pauschalen Umbenennungen: Jeder Name wurde anhand der konkreten Verantwortung
  des Typs vergeben.

## Vorgenommene Umbenennungen (TKE.Internal)

| Alt (Internal)             | Neu (Internal)                          | Namespace | Begründung |
|---|---|---|---|
| `IShaderProgram`           | `IComposedShaderProgram`                | `Internal.Shader.Domain` | Interne Vertrag des aus Stage-Artefekten **komponierten** Programms; die API behält `IShaderProgram` als öffentliche View. |
| `ShaderProgram`            | `ComposedShaderProgram`                 | `Internal.Shader.Domain` | Basisklasse der Composed-Familie (Familien-Konsistenz zur Schnittstelle). |
| `ShaderProgramKind`        | `ShaderProgramExecutionKind`            | `Internal.Shader.Domain` | Interne Graphics/Compute-Klassifikation für Composition-Validierung. |
| `GraphicsShaderProgramDefinition` | `GraphicsShaderProgramArtifactDefinition` | `Internal.Shader.Domain` | Interne Definition über **Artefakt-Referenzen** (API-Definition trägt Stage-Quellen). |
| `ComputeShaderProgramDefinition`  | `ComputeShaderProgramArtifactDefinition`  | `Internal.Shader.Domain` | Wie oben, Compute-Kind. |
| `ShaderProgramVariantDefinition`  | `ShaderProgramVariantArtifactDefinition`  | `Internal.Shader.Domain` | Interne Variant-Definition über aufgelöste Stage-Zuweisungen (API trägt Konfiguration). |
| `ShaderProgramId`          | `ShaderProgramDomainId`                 | `Internal.Shader.Domain` | Domänen-Identität der Engine; die API behält die öffentliche Programm-Kennung. |
| `ShaderProgramVariantId`   | `ShaderProgramVariantDomainId`          | `Internal.Shader.Domain` | Wie oben, für Programm-Varianten. |
| `ShaderVariantConfiguration` | `ShaderVariantDefineSet`              | `Internal.Shader.Domain` | Deterministische, gefingerprintete Define-Menge (`Defines`, `Fingerprint`, `MergeInto`); API bleibt das einfache Konfigurations-Record. |
| `ShaderDiagnostic`         | `ShaderCompilationDiagnostic`           | `Internal.Shader.Compiler` | Diagnostic des Compilations-Workflows (Position, Origin); API behält ihre Diagnostic. |
| `ShaderDiagnosticSeverity` | `ShaderCompilationDiagnosticSeverity`   | `Internal.Shader.Compiler` | Severity der Compilations-Diagnostic. |
| `ShaderOptimizationLevel`  | `ShaderCompilationOptimizationLevel`    | `Internal.Shader.Domain` | Optimierungstufe der Compilations-Options; API behält ihre Konfigurations-Stufe. |

Datei-Umbenennung: `Internal/Shader/Domain/ShaderVariantConfiguration.cs` →
`ShaderVariantDefineSet.cs` (Datei-Name folgt dem Haupttyp).

Nicht umbenannt (bewusst, da keine Namensüberschneidung mit der API besteht):
`ShaderProgramState`, `GraphicsShaderProgram`, `ComputeShaderProgram`,
`IShaderProgramDefinition`, `ShaderProgramDiagnostic(Severity)`, `ShaderVariant*`,
`ShaderStage`, `ShaderArtifact*`, `ShaderSource*`, `ShaderReflection*`, `IShaderCompiler`.

## Architektonische Bereinigungen

1. **Alias-Konstruktionen entfernt** (Auftrag: keine Aliase als Dauerlösung):
   - `ShaderFacade.cs`: `InternalStage`-Alias → `using TKingEngine.Internal.Shader.Stage;`
   - `IShaderLoader.cs` / `ShaderLoader.cs`: `ShaderStage`- und `ShaderVariantConfiguration`-Aliase
   - `IShaderRegistry.cs` / `ShaderRegistry.cs`: `ShaderStage`-Alias
   - `RendererManager.cs`: `PublicShaderProgram`, `PublicShaderProgramView`,
     `PublicShaderVariantView`, `ShaderStage`, `InternalShaderStage` (5 Aliase, teils
     Doppel-Aliase für denselben Typ)
   - `ShaderModule.cs`: `IShader`-Alias
   - `ShaderHotReloadTests.cs`: 7× `Api*`-Aliase
2. **Vollqualifizierte Typnamen bereinigt**: Sämtliche Inline-Qualifizierungen wie
   `TKingEngine.Internal.Shader.Domain.*`, `TKingEngine.API.Module.Shader.*` und
   `TKingEngine.Modules.Shader.Variant.*` in Shader-Dateien wurden durch `using`-Direktiven
   und simple Namen ersetzt. Verblieben sind nur technisch notwendige Qualifizierungen
   (z. B. `TKingEngine.Neutral.*` in einem Test-Stub, dessen Namespaces nicht importiert werden).
3. **View-Platzierung nach TKE013**: `ShaderProgramView` / `ShaderProgramVariantView`
   implementieren öffentliche API-Verträge; Keeper-Regel TKE013 (Error) verlangt einen
   Facade-Namespace. Sie liegen jetzt in
   `TKingEngine.Modules.Shader.Facade.View.Runtime` / `...Facade.View.Variant`
   (Ordner `Modules/Shader/Facade/View/...`), weiterhin eine Klasse pro Datei.
4. **Namespace-Kongruenz nach User-Umbau** sichergestellt: `ShaderModule.cs` und
   `ShaderHotReloadTests.cs` importieren die neuen `Compilation.Registry/Resolver/Service/
   Validator.Request`-Namespaces; verwaiste Importe des alten Flat-Namespaces entfernt.
5. **XML-Dokumentation** der umbenannten Kerntypen ergänzt/angepasst, damit die interne
   Verantwortung dokumentiert ist (z. B. `IComposedShaderProgram`, `ShaderVariantDefineSet`,
   `ShaderProgramDomainId`).

## Auswirkung auf Verwender

- `TKingEngine.API`: **unverändert** (keine breaking changes; die einzige API-Änderung im
  ArbeitsTree war eine bereits vorhandene Formatierung im User-WIP).
- `TKingEngine.Modules` (Shader, Renderer, Material-Verdrahtung), `TKingEngine.Infrastructure`
  (ShaderCompiler, Vulkan), `TKingEngine.Neutral`, `TKingEngine.Tests`: Referenzen
  vollständig angepasst.
- Öffentliche Semantik unverändert: Registrierung, Composition, Hot-Reload und
  Renderer-Auflösung verhalten sich wie zuvor.

## Validierung

1. `dotnet build The-King-Engine.sln` → **0 Fehler**.
2. `dotnet test --filter FullyQualifiedName~Shader` → **90/90 bestanden**.
3. Globale Suche nach den alten internen Namen außerhalb von `TKingEngine.API`:
   nur API-seitige Verwendungen (korrekt).
4. Suche nach Inline-Vollqualifizierungen in Shader-Dateien: keine überflüssigen mehr.
5. `git status` auf `TKingEngine.API/`: keine vom Refactoring herrührenden Änderungen.

## Hinweise / Out-of-Scope

- Namensüberschneidungen außerhalb des Shader-Moduls existieren weiterhin
  (`ITime`: API ↔ Internal, `WindowConfig`: API ↔ Internal) – nicht Teil dieser Mission.
- Die 12 fehlgeschlagenen Tests in `CodeArchitectureAnalyzerTests` /
  `TkeFormattingFixerTests` gehören zum aktiven Keeper-WIP (neue Formatierungsregeln
  TKE040–TKE044) und sind nicht durch dieses Refactoring verursacht.
- Historische Changelog-Einträge in `TKingEngine.Documentation` wurde bewusst **nicht**
  umbenannt (zeitgebundene Aufzeichnungen).
