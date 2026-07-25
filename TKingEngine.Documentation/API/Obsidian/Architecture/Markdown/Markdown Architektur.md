---
Datum: 23.07.2026
Aktualisiert: 24.07.2026
tags:
  - Architecture
  - Markdown
---
# Markdown Architektur

Die **Markdown-Dokumentation** ist ein zentraler Bestandteil der Dokumentation innerhalb der **TKingEngine**,
als **eigener Layer** beschreibt wird.
Geneinsam mit der **XML-Dokumentation** bildet sie die **Wissensgrundlage** der Engine nach **außen** dar und unterstützt
sowohl **Entwickler** als auch **KI-Systeme (LLMs)** beim Verständnis eines **Architektur**

Beide **Dokumentationsarten** verfolgen unterschiedliche Aufgaben und ergänzen sich gegenseitig:

- Die `.md`-Dokumentation beantwortet die Frage:
  > **„Warum existiert dieses System und wie funktioniert es?“**

- Die `XML-Summary` [[XML Architektur|Dokumentation]] beantwortet die Frage:
  > **„Was ist dieses Programmelement, welche Verantwortung besitzt es und wie wird es verwendet?“**

Während die **XML-Dokumentation** die **direkte Bedeutung** von `Klassen`, `Methoden` und `Eigenschaften`
weitere direkt im Quellcode beschreibt,
dokumentiert die **Markdown-Dokumentation** die **Makro-Architektur**, das **Zusammenspiel ganzer Systeme**,
explizite **Verantwortungen** und **Abgrenzungen (Nicht-Verantwortlichkeiten)**
sowie **Lifecycles** und **Pipelines**.

Durch den gezielten **Einsatz** von **Diagrammen (z. B. Graphen)** bleiben selbst **komplexe Systeme** leicht **beschreibbar** und **wartbar**.

## 📖 Dokumentationsphilosophie

Die **Markdown-Dokumentation** der **TKingEngine** folgt einem **fragebasierten Dokumentationsmodell**.
Anstatt freie Themen zu beschreiben, **beantwortet** jede **Dokumentation** eine feste Menge **semantisch definierter Fragen**.
Dadurch entsteht eine **einheitliche Wissensrepräsentation**, die sowohl für **Entwickler** als auch für **KI-Systeme** leicht interpretierbar ist.

## 🎯 Ziel

- **Architekturentscheidungen festhalten:** Transparenz darüber schaffen, _warum_ Systeme so gebaut wurden, wie sie sind.
    
- **Einarbeitung beschleunigen:** Entwicklern einen schnellen Einstieg und Interaktionsmöglichkeiten bieten.
    
- **Mensch & KI vereinen:** Sowohl für Entwickler nach mehrmonatigen Pausen als auch für LLMs sofort verständlich bleiben.
    
- **Fokus auf das Wesentliche:** Keine generischen Fließtexte oder belanglosen Standardbeispiele, sondern echte Identität, saubere Struktur und praxisnahe Relevanz.

## 📜 Allgemeine Regeln

- Jede Dokumentation **MUSS** der vordefinierten Struktur strikt folgen.
- Jede Überschrift **BESITZT** genau eine fachliche Bedeutung.
- Informationen **SOLLTEN** nur einmal dokumentiert werden. Duplikate über mehrere Abschnitte hinweg SIND VERBOTEN.
- Nicht zutreffende Abschnitte **SOLLTEN** entfallen oder ausdrücklich als _„Nicht relevant“_ gekennzeichnet werden.
- Dokumentationen **MÜSSEN** in deutscher Sprache verfasst werden. Englische Fachbegriffe DÜRFEN verwendet werden,
  wenn sie Bestandteil der Engine-API sind.
- Diagramme **SOLLTEN** eingesetzt werden, wenn Prozesse, Lifecycles oder Datenflüsse dadurch verständlicher werden.

## 🤖 KI-Regeln (Prompt-Integrität)

- Aussagen **SOLLTEN** aus dem Quellcode ableitbar sein.
- Architekturentscheidungen **SOLLTEN** anhand bestehender Dokumentation oder Kommentare begründet werden.
- Ist eine Information nicht eindeutig vorhanden, **MUSS** dies kenntlich gemacht werden.
- Beispiele **DÜRFEN NICHT** erfunden werden.
- Beziehungen zwischen Klassen **DÜRFEN** nur dokumentiert werden, wenn sie tatsächlich im Code existieren.
- Nicht verwendete Unterpunkte **DÜRFEN NICHT** künstlich mit Inhalt gefüllt werden.
- Die Dokumentation **SOLL** vorhandenes Wissen strukturieren und **NICHT** neues Wissen erzeugen.

---

## 📑 Die Dokumentations-Struktur

Jede System- oder Klassendokumentation hält folgende Standard-Reihenfolge ein:

- 🏗️ Architektur
    - ❓ Wo befindet sich diese Klasse?
    - ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?
        - ❔ Hat die Klasse Verträge oder Abstraktionen?
        - ❔ Hat die Klasse Gemeinsamkeiten mit einer anderen Klasse?
    - ❓ Warum wurde diese Architektur entschieden?
        - ❔ Warum wurde diese Umgesetzt?
        - ❔ Hätte es alternativen gegeben?(falls vorhanden)
    
- ⚙️ Funktionsmechanismus
    - ❓ Wie funktioniert die Klasse?
        - ❔ Welche Aufgabe hat diese Klasse
        - ❔ Was passiert wenn sie die Aufgabe nicht tätigt?
    - ❓ Welche Prozesse führt sie aus?
        - ❔ Was ist seine Aufgabe?
        - ❔ Was darf sie nicht tätigen?
        - ❔ Macht sie für eine andere Klasse Aufgaben oder für sich?
    - ❓ Welche `IO-Daten`(`Input & Output`) Daten fließen durch?(falls vorhanden)
        - ❔ Wie ist der `Input`?
        - ❔ Wie ist der `Output`?
        - ❔ Wie ist der Datenfluss?
    
- ⚠️ Verhalten
    - ❓ Ist es Multi-Thread Safe oder Main-Thread ONLY?
    - ❓ Hat es besondere Performance Regeln?(falls vorhanden)
    - ❓ Gibt es bestimmte Vorraussetzungen?
    
- 🩷 Cycle (falls relevant)
    - ❓ Was ist ihr Cycle?
        - ❔ Macht die Klasse diese folgenden `Orchestrator` Phasen?
            - `Create`
            - `Build`
            - `Config`
            - `Wired`
            - `Validate`
            - `Activate`
            - `Runtime`
            - `Dispose`
        - ❔ Macht die Klasse diese folgenden Lifecycle Phasen?
            - `Initialization`
            - `PreTick`
            - `Tick`
            - `PostTick`
            - `Render`
            - `Dispose`
    - ❓ Welche Aufgabe hat die Klasse in diesem Cycle?
    - ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?
    
- 🐍 Pipeline (falls relevant)
    - ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?
        - ❔ Was beschreibt das Diagramm?
    
- 📂 Verweise
    - Klassen
    - Systeme
    - Weitere Dokumentation

### 🎯 Begründung

Die Reihenfolge der Dokumentation ist bewusst fest definiert.

Sie folgt dem natürlichen Verständnisprozess eines Entwicklers oder KI-Systems:

1. **Wo befindet sich die Klasse?**
2. **Warum existiert sie?**
3. **Wie arbeitet sie?**
4. **Unter welchen Bedingungen arbeitet sie?**
5. **Wann arbeitet sie?**
6. **Mit wem arbeitet sie zusammen?**

Dadurch muss weder ein **Entwickler** noch ein **KI-System** entscheiden, an welcher Stelle
bestimmte **Informationen** zu erwarten sind.

Jeder Abschnitt beantwortet ausschließlich eine **klar definierte Fragestellung**.

Die Struktur dient daher nicht nur der **Lesbarkeit**, sondern gleichzeitig als **semantischer Prompt** für KI-Systeme.

Durch diese feste Reihenfolge entsteht langfristig eine **konsistente Wissensbasis** innerhalb **der gesamten Engine**.

---

## 🗂️ Markdown Formatierung

Die **Markdown-Dokumentation** soll in der Dokumentation gut lesbar sein.

Aus diesem **Grund** erfolgt in die **TKingEngine** eine **einheitliche Formatierung**.
**Ausnahmen** gibt es wenn es bestimmte Klassen mit **bestimmten eigen Regeln** gibt.

Das Muster befindet sich in der [[Markdown Muster|Markdown Muster]].

### 📜 Regeln

- `ILogger` **MUSS NICHT** aufgelistet werden, da es in der Theorie einfach `Console.Writeline:"";` ist.
- Eine Markdown-Dokumentation MUSS in der Reihenfolge sein, wie oben in der Struktur beschrieben.
- Überschrift und die Haupt-Fragen MÜSSEN davor einen passenden Emoji besitzen 

- Die Reihenfolge der Überschriften **MUSS** der Dokumentationsstruktur entsprechen. ([[Markdown Architektur#📑 Die Dokumentations-Struktur|Siehe oben]])
- Jede Hauptüberschrift **MUSS** genau eine fachliche Bedeutung besitzen.
- Jede Frage **BEANTWORTET** ausschließlich ihre eigene **Fragestellung**.
- Informationen **DÜRFEN NICHT** mehrfach in verschiedenen Abschnitten beschrieben werden.
- Nicht relevante Unterpunkte **SOLLTEN** entfernt oder ausdrücklich als **„Nicht relevant.“** gekennzeichnet werden.
- Listen **SOLLTEN** verwendet werden, wenn Informationen besser strukturiert dargestellt werden können.
- Fließtexte **SOLLTEN** verwendet werden, wenn Zusammenhänge erklärt werden müssen.
- Diagramme **SOLLTEN** eingesetzt werden, wenn Prozesse oder Datenflüsse dadurch leichter verständlich werden.
- Quellcode **SOLLTE** nur gezeigt werden, wenn dieser zum Verständnis der Architektur beiträgt.
- `ILogger` **MUSS NICHT** als Architekturbeziehung dokumentiert werden, da Logging kein Bestandteil der eigentlichen Systemarchitektur ist.
- Überschriften und Haupt-Fragen **MÜSSEN** entsprechend dem Emoji-Vokabular gekennzeichnet werden. ([[XML Emoji Vokabular|Siehe Emoji Vokabular]])
- Markdown-Dateien **SOLLTEN** so geschrieben werden, dass sie sowohl von Menschen als auch von KI-Systemen ohne zusätzliche Erläuterung verstanden werden können.

### 🧩 Referenz

```md
# EngineOrchestrator

Die Klasse `EngineOrchestrator` bildet die zentrale Orchestrierungs-Root der Engine.
Sie ist für die Verwaltung des gesamten **Module-Lifecycles** zuständig – von der ersten Konstruktion
bis hin zur geordneten Entsorgung (Disposal) aller Engine-Module.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

- **Engine Layer**: `Core`
  
- **Namespace**: `TKingEngine.Core.Orchestrator`

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

Der Orchestrator hält und nutzt folgende Interfaces und Typen:

- `IModuleContext` – Gemeinsamer Kontext zur Abhängigkeitsauflösung.
    
- `IModuleRegistry` – Register zur Verwaltung von Modulinstanzen und deren Lebensdauer.
    
- `IModuleServices` – Service-Container für den typbasierten Laufzeit-Lookup.
    
- `IModuleServiceRegistry` – Gateway zur Registrierung von Services während der Kompositionsphase.
    
- `IModule` – Verwaltete Schnittstelle für alle registrierten Module.

**Klasseneigenschaften:**

- `sealed` (Kann nicht vererbt werden).

### ❓ Warum wurde diese Architektur entschieden?

Der Orchestrator wurde entwickelt,
um eine **deterministische Ausführungsreihenfolge** von Modulen garantiert einzuhalten und
explizite Bugs durch unvorhersehbare Ladezeitpunkte zu vermeiden.

**Gründe für das Design:**

- **Kapselung & Sicherheit:** Trennung von Modul-Registrierung, Service-Binding und Ausführung.
    
- **Erweiterbarkeit:** Neue Module können einfach über die `IModule`-Schnittstellen hinzugefügt werden, ohne den Kern-Loop zu verändern.
    
- **Alternative (Verworfen):** Ursprünglich wurde ein Singleton-Ansatz in Betracht gezogen. Mit wachsender Engine-Größe wurde dieser jedoch verworfen, da er zu hoher Kopplung führte. Der Orchestrator bietet stattdessen einen klaren, deterministischen Kompositionspunkt.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse

Der `EngineOrchestrator` sammelt Module in einer internen Liste
(`List<IModule> order`) in der exakten Reihenfolge ihrer Registrierung.

Anschließend schaltet er alle registrierten Module nacheinander durch dedizierte Phasen.
Tritt in einer Phase ein Fehler auf oder schlägt die Validierung fehl,
wird das System kontrolliert gestoppt, um undefinierte Zustände zur Laufzeit zu verhindern.

### ❓ Welche Prozesse führt sie aus?

Die Klasse führt den Modul-Lifecycle über folgende Phasen aus:

1. **Build Phase (`RunBuildPhase`):** Baut strukturelle Komponenten für `IBuildableModule`.
    
2. **Config Phase (`RunConfigPhase`):** Wendet Konfigurationen für `IConfigurableModule` an.
    
3. **Wire Phase (`RunWirePhase`):** Verknüpft Abhängigkeiten für `IWireableModule` über den `IModuleContext` und `IModuleServices`.
    
4. **Validate Phase (`RunValidatePhase`):** Überprüft für `IValidatableModule`, ob alle erforderlichen Bindungen und Referenzen vorhanden sind (Verhinderung von Null-Referenzen).
    
5. **Activate Phase (`RunActivatePhase`):** Bereitet `IActivatableModule` auf den Start vor und konfiguriert den `IEngineLoopBuilder`.
    
6. **Runtime Phase (`RunRuntimePhase`):** Registriert Laufzeitkomponenten von `IRuntimeableModule` im `IRuntimeRegistry`.
    
7. **Dispose Phase (`RunDisposePhase`):** Baut `IDisposableModule` bei Systemende ab.

### ❓ Welche `IO`(`Input & Output`) Daten fließen durch?

- **Input:**
    
    - Instanzen von `IModule` via `Register<TModule>()`.
        
    - Infrastruktur-Objekte (`IEngineLoopBuilder`, `IRuntimeRegistry`) bei den jeweiligen Phasenaufrufen.
        
- **Output:**
    
    - Bereitstellung von `Context` (`IModuleContext`), `ServiceRegistry` (`IModuleServiceRegistry`) und `ModuleCount`.
        
---

## ⚠️ Verhalten

### ❓ Ist es Multi-Thread Safe oder Main-Thread ONLY?

- Main-Thread ONLY. Sämtliche Phasen und Registrierungen müssen synchron auf dem Hauptthread ausgeführt werden.

### ❓ Hat es besondere Performance Regeln?

- Registrierungen und Lifecycle-Durchläufe finden primär beim Engine-Start bzw. -Shutdown statt. Es finden keine Allokationen innerhalb des eigentlichen Render- oder Tick-Loops statt.
  
### ❓ Gibt es bestimmte Vorraussetzungen?

- Die übergebene Logik erfordert funktionierende Instanzen von `IModuleContext`, `IModuleRegistry`, `IModuleServices` und `IModuleServiceRegistry`.
    
- Für die vereinfachte Initialisierung **sollte** die statische Factory-Methode `EngineOrchestrator.Create(ILogger logger)` verwendet werden.
  
---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Die Klasse steuert selbst den **Orchestrator-Cycle** für alle Engine-Module:

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Die Klasse steuert selbst den **Orchestrator-Cycle** für alle Engine-Module:
```
```
[Register] ➔ Build ➔ Config ➔ Wire ➔ Validate ➔ Activate ➔ Runtime ➔ Dispose (Reverse)
```
```
### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie ist der **Manager/Treiber** dieses Cycles. Sie iteriert durch die Modulliste und ruft für jedes Modul,
das das entsprechende Interface implementiert, die jeweilige Phasen-Methode auf.

### ❓ Was passiert, wenn die Klasse diesen Cycle nicht abarbeitet?

Ohne die korrekte Abarbeitung des Cycles werden Abhängigkeiten zwischen Modulen nicht aufgelöst (`Wire`),
Einstellungen nicht übernommen (`Config`) und Laufzeitkomponenten nicht im Game-Loop registriert (`Runtime`).
Die Engine stürzt entweder wegen fehlender Referenzen ab oder verharrt in einem uninitialisierten Zustand.

---

## 🐍 Pipeline

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?
```
```mermaid
graph TD
    Factory[EngineOrchestrator.Create] -->|instanziiert| Context[ModuleContext]
    Factory -->|instanziiert| Registry[ModuleRegistry]
    Factory -->|instanziiert| Services[ModuleServices]
    
    App[Engine Startup] -->|1 Register| Orchestrator[EngineOrchestrator]
    Orchestrator -->|speichert Reihenfolge| OrderList[List<IModule>]
    
    subgraph Lifecycle execution
        Orchestrator -->|2 RunBuildPhase| Build[IBuildableModule]
        Orchestrator -->|3 RunConfigPhase| Config[IConfigurableModule]
        Orchestrator -->|4 RunWirePhase| Wire[IWireableModule]
        Orchestrator -->|5 RunValidatePhase| Validate[IValidatableModule]
        Orchestrator -->|6 RunActivatePhase| Activate[IActivatableModule]
        Orchestrator -->|7 RunRuntimePhase| Runtime[IRuntimeableModule]
    end

    subgraph Teardown
        Orchestrator -->|8 RunDisposePhase Reverse| Dispose[IDisposableModule]
    end
```
```
---

## 📂 Verweise

- **Interfaces:** `IModule`, `IBuildableModule`, `IConfigurableModule`,
  `IWireableModule`, `IValidatableModule`, `IActivatableModule`,
  `IRuntimeableModule`, `IDisposableModule`
    
- **Context & Registries:** `IModuleContext`, `IModuleRegistry`,
  `IModuleServices`, `IModuleServiceRegistry`
    
- **Engine Loop:** `IEngineLoopBuilder`, `IRuntimeRegistry`
```

### 🎯 Begründung

Eine **einheitliche Formatierung** sorgt dafür,
dass jede **Dokumentation** unabhängig vom Autor denselben Aufbau besitzt.

Dadurch können **Informationen** schneller gefunden werden,
ohne die **gesamte Datei** lesen zu müssen.

Die Dokumentation soll nicht literarisch wirken, sondern **technische Informationen** möglichst eindeutig transportieren.

Markdown dient dabei nicht nur der **Dokumentation für Entwickler**, sondern gleichzeitig als strukturierte **Wissensrepräsentation für KI-Systeme**.

Aus diesem Grund besitzt **jede Überschrift** eine feste **semantische Bedeutung** und darf **nicht** beliebig **umfunktioniert** werden.

---
