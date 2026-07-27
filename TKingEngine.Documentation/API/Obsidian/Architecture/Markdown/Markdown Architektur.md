---
Datum: 23.07.2026
Aktualisiert: 24.07.2026
tags:
  - Architecture
  - Markdown
---
# Markdown Architektur

Die **Markdown-Dokumentation** ist ein zentraler Bestandteil der Dokumentation innerhalb der **TKingEngine**,
als **eigener Layer** beschreibt wird. Geneinsam mit der **XML-Dokumentation** bildet sie die **Wissensgrundlage** der Engine nach **außen** dar und unterstützt sowohl **Entwickler** als auch **KI-Systeme (LLMs)** beim Verständnis eines **Architektur**

Beide **Dokumentationsarten** verfolgen unterschiedliche Aufgaben und ergänzen sich gegenseitig:

* Die `.md`*Dokumentation beantwortet die Frage:
  > **„Warum existiert dieses System und wie funktioniert es?“**

* Die `XML-Summary` [[XML Architektur|Dokumentation]] beantwortet die Frage:
  > **„Was ist dieses Programmelement, welche Verantwortung besitzt es und wie wird es verwendet?“**

Während die **XML-Dokumentation** die **direkte Bedeutung** von `Klassen`, `Methoden` und `Eigenschaften`
weitere direkt im Quellcode beschreibt, dokumentiert die **Markdown-Dokumentation** die **Makro-Architektur**, das **Zusammenspiel ganzer Systeme**, explizite **Verantwortungen** und **Abgrenzungen (Nicht-Verantwortlichkeiten)** sowie **Lifecycles** und **Pipelines**.

Durch den gezielten **Einsatz** von **Diagrammen (z. B. Graphen)** bleiben selbst **komplexe Systeme** leicht **beschreibbar** und **wartbar**.

## 📖 Dokumentationsphilosophie

Die **Markdown-Dokumentation** der **TKingEngine** folgt einem **fragebasierten Dokumentationsmodell**. Anstatt freie Themen zu beschreiben, **beantwortet** jede **Dokumentation** eine feste Menge **semantisch definierter Fragen**. Dadurch entsteht eine **einheitliche Wissensrepräsentation**, die sowohl für **Entwickler** als auch für **KI-Systeme** leicht interpretierbar ist.

## 🎯 Ziel

* **Architekturentscheidungen festhalten:** Transparenz darüber schaffen, _warum_ Systeme so gebaut wurden, wie sie sind.
    
* **Einarbeitung beschleunigen:** Entwicklern einen schnellen Einstieg und Interaktionsmöglichkeiten bieten.
    
* **Mensch & KI vereinen:** Sowohl für Entwickler nach mehrmonatigen Pausen als auch für LLMs sofort verständlich bleiben.
    
* **Fokus auf das Wesentliche:** Keine generischen Fließtexte oder belanglosen Standardbeispiele, sondern echte Identität, saubere Struktur und praxisnahe Relevanz.
    

## 📜 Allgemeine Regeln

* Jede Dokumentation **MUSS** der vordefinierten Struktur strikt folgen.
    
* Jede Überschrift **BESITZT** genau eine fachliche Bedeutung.
    
* Informationen **SOLLTEN** nur einmal dokumentiert werden. Duplikate über mehrere Abschnitte hinweg SIND VERBOTEN.
    
* Nicht zutreffende Abschnitte **SOLLTEN** entfallen oder ausdrücklich als _„Nicht relevant“_ gekennzeichnet werden.
    
* Dokumentationen **MÜSSEN** in deutscher Sprache verfasst werden. Englische Fachbegriffe DÜRFEN verwendet werden, wenn sie Bestandteil der Engine-API sind.
    
* Diagramme **SOLLTEN** eingesetzt werden, wenn Prozesse, Lifecycles oder Datenflüsse dadurch verständlicher werden.
    

## 🤖 KI-Regeln (Prompt-Integrität)

* Aussagen **SOLLTEN** aus dem Quellcode ableitbar sein.
    
* Architekturentscheidungen **SOLLTEN** anhand bestehender Dokumentation oder Kommentare begründet werden.
    
* Ist eine Information nicht eindeutig vorhanden, **MUSS** dies kenntlich gemacht werden.
    
* Beispiele **DÜRFEN NICHT** erfunden werden.
    
* Beziehungen zwischen Klassen **DÜRFEN** nur dokumentiert werden, wenn sie tatsächlich im Code existieren.
    
* Nicht verwendete Unterpunkte **DÜRFEN NICHT** künstlich mit Inhalt gefüllt werden.
    
* Die Dokumentation **SOLL** vorhandenes Wissen strukturieren und **NICHT** neues Wissen erzeugen.
    

---

## 📑 Die Dokumentations-Struktur

Jede System- oder Klassendokumentation hält folgende Standard-Reihenfolge ein:

* 🏗️ Architektur
    
    * ❓ Wo befindet sich diese Klasse?
        
    
    * ❓ Warum existiert diese Klasse?
        
    
    * ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?
        
        * ❔ Hat die Klasse Verträge oder Abstraktionen?
            
        * ❔ Hat die Klasse Gemeinsamkeiten mit einer anderen Klasse?
            
    
    * ❓ Warum wurde diese Architektur entschieden?
        
        * ❔ Warum wurde diese Umgesetzt?
            
        * ❔ Hätte es alternativen gegeben?(falls vorhanden)
            
    
    * ❓ Fehlerverhalten?
        
        * ❔ Was passiert genau bei Exception Fehlern?
            
        * ❔ Werden Fehler behandelt oder weitergegeben?
            
    
* ⚙️ Funktionsmechanismus
        
    * ❓ Wie funktioniert die Klasse?
        
        * ❔ Welche Aufgabe hat diese Klasse
            
        * ❔ Was passiert wenn sie die Aufgabe nicht tätigt?
            
    
    * ❓ Welche Prozesse führt sie aus?
        
        * ❔ Was ist seine Aufgabe?
            
        * ❔ Was darf sie nicht tätigen?
            
        * ❔ Macht sie für eine andere Klasse Aufgaben oder für sich?
            
    
    * ❓ Welche Verantwortungen besitzt die Klasse?
        
        * ❔ Wofür ist sie verantwortlich?
            
        * ❔ Wofür ist sie ausdrücklich nicht verantwortlich?
            
        * ❔ Welche Aufgaben gehören bewusst anderen Klassen?
            
    
    * ❓ Welche `IO-Daten`(`Input & Output`) Daten fließen durch?(falls vorhanden)
        
        * ❔ Wie ist der `Input`?
            
        * ❔ Wie ist der `Output`?
            
        * ❔ Wie ist der Datenfluss?
            
    
* ⚠️ Verhalten
    
    * ❓ Ist es Multi-Thread Safe oder Main-Thread ONLY?
        
        * ❔ Warum ist dieses Verhalten so?
            
    
    * ❓ Hat es besondere Performance Regeln?(falls vorhanden)
        
    * ❓ Gibt es bestimmte Vorraussetzungen?
        
    * ❓ Welche Garantien bzw. Invarianten gelten?
        
        * ❔ Welche Regeln dürfen niemals verletzt werden?
            
        * ❔ Welche Zustände garantiert die Klasse?
            
        * ❔ Gibt es eine feste Reihenfolge oder Abhängigkeiten?
            
    
* 🩷 Cycle (falls relevant)
    
    * ❓ Was ist ihr Cycle?
        
        * ❔ Macht die Klasse diese folgenden `Orchestrator` Phasen?
            
            * `Create`
                
            * `Build`
                
            * `Config`
                
            * `Wired`
                
            * `Validate`
                
            * `Activate`
                
            * `Runtime`
                
            * `Dispose`
                
            
        * ❔ Macht die Klasse diese folgenden Lifecycle Phasen?
            
            * `Initialization`
                
            * `PreTick`
                
            * `Tick`
                
            * `PostTick`
                
            * `Render`
                
            * `Dispose`
                
        
    * ❓ Welche Aufgabe hat die Klasse in diesem Cycle?
        
    
    * ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?
        
    
* 🐍 Pipeline (falls relevant)
        
    * ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?
        
        * ❔ Was beschreibt das Diagramm?
            
    
* 📂 Verweise
    
    * ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?
        
        * Klassen
            
        * Systeme
            
        * Interfaces
            
        * Weitere Dokumentation
            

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

Aus diesem **Grund** erfolgt in die **TKingEngine** eine **einheitliche Formatierung**. **Ausnahmen** gibt es wenn es bestimmte Klassen mit **bestimmten eigen Regeln** gibt.

Das Muster befindet sich in der [[Markdown Muster|Markdown Muster]].

### 📜 Regeln

* `ILogger` **MUSS NICHT** aufgelistet werden, da es in der Theorie einfach `Console.Writeline:"";` ist.
    
    * `ILogger` **MUSS NICHT** als Architekturbeziehung dokumentiert werden, da Logging kein Bestandteil der eigentlichen Systemarchitektur ist.
        
* Eine Markdown-Dokumentation **MUSS** in der Reihenfolge sein, wie oben in der Struktur beschrieben.
    
* Überschrift und die Haupt-Fragen **MÜSSEN** davor entsprechend dem Emoji-Vokabular gekennzeichnet werden. ([[XML Emoji Vokabular|Siehe Emoji Vokabular]])
    * Die Unter-Fragen **SOLLEN** nicht nach der Verarbeitung mit aufgeschrieben werden, **NUR** die Antwort
        
* Quellcode **SOLLTE** nur gezeigt werden, wenn dieser zum Verständnis der Architektur beiträgt.
    
* Markdown-Dateien **SOLLTEN** so geschrieben werden, dass sie sowohl von Menschen als auch von KI-Systemen ohne zusätzliche Erläuterung verstanden werden können.
    

* Die Stichpunkte **WERDEN** mit `*` erstellt.
    
* Bei jedem Stichpunkt, **WIRD** mindestens einer Zeile freigelassen.
    
* Die Stickpunkte die eine mit Unterpunkten antworten, MÜSSEN eine Reihe nach vorne gerückt

* Die Reihenfolge der Überschriften **MUSS** der Dokumentationsstruktur entsprechen. ([[Markdown Architektur#📑 Die Dokumentations*Struktur|Siehe oben]])
    
* Jede Hauptüberschrift **MUSS** genau eine fachliche Bedeutung besitzen.
    
* Informationen **DÜRFEN NICHT** mehrfach in verschiedenen Abschnitten beschrieben werden.
    
* Nicht relevante Unterpunkte **SOLLTEN** entfernt oder ausdrücklich als **„Nicht relevant.“** gekennzeichnet werden.
    

* Jede Frage **BEANTWORTET** ausschließlich ihre eigene **Fragestellung**.
    
* Listen **SOLLTEN** verwendet werden, wenn Informationen besser strukturiert dargestellt werden können.
    
* Fließtexte **SOLLTEN** verwendet werden, wenn Zusammenhänge erklärt werden müssen.
    

* Mermaid **SOLLTEN** eingesetzt werden, wenn Prozesse oder Datenflüsse dadurch leichter verständlich werden.
    
* Bei den Mermaid **SOLLEN** nicht `<|..` und `..|>` geschrieben werden, sondern `-->` werden.
    
* Bei den Mermaids **NIEMALS** die Pfeile von Links nach Rechts schreiben.
    
* Bei Interface, Struct Darstellung `.->` **VERWENDEN**.
    
* Bei Abstraction Darstellung `==>` **VERWENDEN**.
    

### 🧩 Referenz

```md

# 🧠 Engine-Orchestrator

Die Klasse `EngineOrchestrator` bildet die zentrale Orchestrierungs-Root der Engine und ist für die Verwaltung des gesamten **Module-Lifecycles** von der Registrierung über die phasenweise Initialisierung bis hin zur geordneten Entsorgung (Disposal) zuständig.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Core`
    
  
* **Namespace**: 
    
    * **Schnittstelle**: (falls es welche gibt)
        
    * **Implementierung**: `TKingEngine.Core.Orchestrator`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert als zentraler Kompositionspunkt (Single Composition Entry Point), um eine **deterministische Ausführungsreihenfolge** aller Engine-Module beim Starten und Herunterfahren des Systems zu garantieren. Sie verhindert undefinierte Zustände und Unvorhersehbarkeiten in der Modulabhängigkeit.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IModuleContext` – *Gemeinsamer Kontext zur Abhängigkeitsauflösung.*
        
    * `IModuleRegistry` – *Register zur Verwaltung von Modulinstanzen und deren Lebensdauer.*
        
    
    * `IModuleServices` – *Service-Container für den typbasierten Laufzeit-Lookup.*
        
    * `IModuleServiceRegistry` – *Gateway zur Registrierung von Services während der Kompositionsphase.*
        
    
    * `IModule` – *Grundlegende Schnittstelle aller verwalteten Modulinstanzen.*
        
    
    * `IBuildableModule` – *Modul-Schnittstelle für die Build-Phase.*
        
    * `IConfigurableModule` – *Modul-Schnittstelle für die Konfigurations-Phase.*
        
    * `IWireableModule` – *Modul-Schnittstelle für die Verdrahtungs-Phase.*
        
    * `IValidatableModule` – *Modul-Schnittstelle für die Validierungs-Phase.*
        
    * `IRuntimeableModule` – *Modul-Schnittstelle für die Laufzeitregistrierungs-Phase.*
        
    * `IDisposableModule` – *Modul-Schnittstelle für die Teardown- / Entsorgungs-Phase.*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        

#### **Schnittstellen-Dokumentationen** (falls vorhanden, wenn es wichtige Interfaces für Methoden sind)

##### `**Interface**`

### ❓ Warum wurde diese Architektur entschieden?

Der Orchestrator wurde entwickelt,
um eine **deterministische Ausführungsreihenfolge** von Modulen garantiert einzuhalten und
explizite Bugs durch unvorhersehbare Ladezeitpunkte zu vermeiden.

**Gründe für das Design:**
    
    * **Kapselung & Sicherheit:** Trennung von Modul-Registrierung, Service-Binding und Ausführung.
        
    * **Erweiterbarkeit:** Neue Module können einfach über die `IModule`-Schnittstellen hinzugefügt werden, ohne den Kern-Loop zu verändern.
        
    * **Alternative (Verworfen):** Ursprünglich wurde ein Singleton-Ansatz in Betracht gezogen. Mit wachsender Engine-Größe wurde dieser jedoch verworfen, da er zu hoher Kopplung führte. Der Orchestrator bietet stattdessen einen klaren, deterministischen Kompositionspunkt.
        

### ❓ Fehlerverhalten?

Im bereitgestellten Quellcode ist keine explizite Fehlerbehandlung (z. B. `try-catch`) enthalten. Exceptions in den einzelnen Phasenmethoden werden an den Aufrufer weitergegeben.

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Der `EngineOrchestrator` sammelt Module über die Methode `Register<TModule>(TModule module)` in einer internen Liste (`List<IModule> order`). Anschließend schaltet er in separaten Methoden aufgerufen (`RunBuildPhase`, `RunConfigPhase`, etc.) alle registrierten Module sequentiell durch die jeweiligen Phasen. In der `Dispose`-Phase durchläuft er die Liste in umgekehrter Reihenfolge (`reverse order`).

### ❓ Welche Prozesse führt sie aus?

1. **Register:** Nimmt Modulinstanzen entgegen, trägt sie in das `moduleRegistry` ein und speichert die Ausführungsreihenfolge in der Liste `order`.
    
2. **RunBuildPhase:** Führt `Build()` für alle Module aus, die `IBuildableModule` implementieren.
    
3. **RunConfigPhase:** Führt `Config()` für alle Module aus, die `IConfigurableModule` implementieren.
    
4. **RunWirePhase:** Führt `Wire(moduleContext, moduleServices)` für alle Module aus, die `IWireableModule` implementieren.
    
5. **RunValidatePhase:** Führt `Validate()` für alle Module aus, die `IValidatableModule` implementieren.
    
6. **RunActivatePhase:** Führt `Activate()` für alle Module aus, die `IActivatableModule` implementieren.
    
7. **RunRuntimePhase:** Führt `Runtime(registry)` für alle Module aus, die `IRuntimeableModule` implementieren.
    
8. **RunDisposePhase:** Führt `Dispose()` für alle Module, die `IDisposableModule` implementieren, in umgekehrter Registrierungsreihenfolge aus.
    
* **Was darf sie nicht tätigen?**: Nicht im Quellcode definiert.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt Orchestrierungsaufgaben für das Gesamtsystem und die registrierten Module aus.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Aufrechterhaltung der exakten Registrierungsreihenfolge der Module.
        
    * Sequentielle Ausführung aller Lifecycle-Phasen.
        
    * Entsorgung der Module in umgekehrter Reihenfolge.
        
    * Bereitstellung des `Context` und der `ServiceRegistry`.
       
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die konkrete interne Logik oder Implementierung der einzelnen Module.
        
    * Direktes Loop-Execution Management (überlässt dies `IEngineLoopBuilder` / `IRuntimeRegistry`).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `TModule module` über `Register<TModule>()`.
        
    * `IEngineLoopBuilder builder` in `RunActivatePhase()`.
        
    *  `IRuntimeRegistry registry` in `RunRuntimePhase()`.
       
* **Output**:
    
    * `Context` (`IModuleContext`)
        
    * `ServiceRegistry` (`IModuleServiceRegistry`)
        
    * `ModuleCount` (`int`)
        
* **Datenfluss**: Modul-Instanzen fließen bei der Registrierung hinein, werden intern in `order` gehalten und während der Phasenaufrufe mit den jeweiligen Infrastruktur-Objekten (`Context`, `Services`, `Registry`, `Builder`) versorgt.
    

---

## ⚠️ Verhalten

### ❓ Ist es Multi-Thread Safe oder Main-Thread ONLY?

* **Main-Thread ONLY**. Alle Phasen und Registrierungen müssen synchron auf dem Hauptthread ausgeführt werden.
    

### ❓ Hat es besondere Performance Regeln?

* Allokationen finden primär während der Registrierung statt (`order.Add(module)`). Die Phasen-Durchläufe iterieren ohne neue Allokationen direkt über die bestehende Liste.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Erfordert gültige Instanzen von `IModuleContext`, `IModuleRegistry`, `IModuleServices` und `IModuleServiceRegistry` bei der Instanziierung.
    
* Empfohlene Initialisierung erfolgt über die statische Factory-Methode `EngineOrchestrator.Create(ILogger logger)`.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Deterministische Ausführungsreihenfolge aller Lifecycle-Phasen in exakt der Reihenfolge der Registrierung (bzw. exakt umgekehrt während der `DisposePhase`).
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Die Klasse steuert selbst den **Orchestrator-Cycle** aller Engine-Module:
    
    1. `Register`
        
    2. `Build` (`RunBuildPhase`)
        
    3. `Config` (`RunConfigPhase`)
        
    4. `Wire` (`RunWirePhase`)
        
    5. `Validate` (`RunValidatePhase`)
        
    6. `Activate` (`RunActivatePhase`)
        
    7. `Runtime` (`RunRuntimePhase`)
        
    8. `Dispose` (`RunDisposePhase` – in umgekehrter Reihenfolge)
        

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie fungiert als die steuernde Root-Komponente, die den Durchlauf der einzelnen Phasen initiiert und steuert.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wenn der Cycle nicht abgearbeitet wird, werden die Module nicht initialisiert, Abhängigkeiten nicht verdrahtet und Laufzeitkomponenten nicht registriert, wodurch das Gesamtsystem betriebsunfähig bleibt.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

```
```
[Register] ➔ Build ➔ Config ➔ Wire ➔ Validate ➔ Activate ➔ Runtime ➔ Dispose (Reverse)
```
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```
```mermaid
graph TD
    Factory[EngineOrchestrator.Create] -->|instanziiert| Context[ModuleContext]
    Factory -->|instanziiert| Registry[ModuleRegistry]
    Factory -->|instanziiert| Services[ModuleServices]
    Factory -->|instanziiert| ServiceRegistry[ModuleServiceRegistry]
    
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
* **Interfaces**:
    
    * `IModule`
        
    * `IBuildableModule`
        
    * `IConfigurableModule`
        
    *  `IWireableModule`
        
    * `IValidatableModule`
        
    * `IActivatableModule`
        
    * `IRuntimeableModule`
        
    * `IDisposableModule`
        

* **Context & Registries**:
    
    * `IModuleContext`
        
    * `IModuleRegistry`
        
    * `IModuleServices`
        
    * `IModuleServiceRegistry`
        

* **Engine Loop**:
    
    * `IEngineLoopBuilder`
        
    * `IRuntimeRegistry`
        

---

```

### 🎯 Begründung

Eine **einheitliche Formatierung** sorgt dafür, dass jede **Dokumentation** unabhängig vom Autor denselben Aufbau besitzt.

Dadurch können **Informationen** schneller gefunden werden, ohne die **gesamte Datei** lesen zu müssen.

Die Dokumentation soll nicht literarisch wirken, sondern **technische Informationen** möglichst eindeutig transportieren.

Markdown dient dabei nicht nur der **Dokumentation für Entwickler**, sondern gleichzeitig als strukturierte **Wissensrepräsentation für KI-Systeme**.

Aus diesem Grund besitzt **jede Überschrift** eine feste **semantische Bedeutung** und darf **nicht** beliebig **umfunktioniert** werden.

---
