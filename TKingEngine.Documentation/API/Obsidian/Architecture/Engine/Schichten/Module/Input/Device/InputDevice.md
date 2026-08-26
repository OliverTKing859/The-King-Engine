---
Datum: 15.08.2026
Siehe auch:
  - "[[InputActions]]"
  - "[[InputAnalyzer]]"
  - "[[InputBinding]]"
  - "[[InputFacade]]"
  - "[[InputManager]]"
  - "[[InputActionMap]]"
  - "[[InputSetMaps]]"
  - "[[InputRegistry]]"
  - "[[InputState]]"
  - "[[InputSubsystem]]"
Tags:
  - Documentation
  - Module
  - Input
---

# 🎮 InputDevice

Die Klasse `InputDevice` bildet die zentrale Verwaltungskomponente für die **Lebensdauer der aktiven Eingabegeräte** innerhalb des Input-Subsystems. Sie übernimmt das Anhängen, Initialisieren, Polling und Freigeben der vom Backend bereitgestellten Hardware-Geräte und kapselt dabei deren konkrete Lebenszyklusverwaltung gegenüber der restlichen Input-Runtime.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Module.Input`
    
* **Namespace**:
    
    * **Schnittstelle**: `TKingEngine.Abstractions.Module.Input.Device`
        
    * **Implementierung**: `TKingEngine.Modules.Input.Device`
        
* **Klasse**: `InputDevice`
    

### ❓ Warum existiert diese Klasse?

Die Klasse existiert, um den **Hardware-Lifecycle der Eingabegeräte vom eigentlichen Input-Runtime-Pipeline zu trennen**.

Sie übernimmt dabei die Verwaltung der vom Backend bereitgestellten Geräte und stellt deren korrekte Reihenfolge von:

`Attach → Initialize → Poll → Dispose`

sicher.

Dadurch muss der darüberliegende `InputManager` die einzelnen Hardware-Geräte nicht selbst verwalten.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IInputDevice` – Abstraktion für das Anhängen und Verwalten von Hardware-Eingabegeräten.
        
    * `IDisposable` – Ermöglicht die kontrollierte Freigabe der verwalteten Geräte.
        
* **Backend-Abstraktionen**:
    
    * `IInputDeviceBackend` – Repräsentiert die konkreten, vom Backend bereitgestellten Eingabegeräte.
        
    * `IInputMouseDeltaResetControl` – Optionales Backend-Control zum Zurücksetzen der Mausbewegungsdifferenz.
        
* **Input-Zustand**:
    
    * `InputState` – Empfängt die von den Geräten bereitgestellten Zustandsdaten und wird bei der Event-Registrierung sowie beim Polling verwendet.
        
* **Klasseneigenschaften**:
    
    * `sealed` – `InputDevice` kann nicht vererbt werden.
        

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur trennt die **Verwaltung von Hardware-Geräten** von der eigentlichen Verarbeitung des Input-Systems.

Die konkrete Begründung ist im Quellcode durch die Verantwortung der Klasse und die XML-Dokumentation definiert:

* Die Hardware-Geräte werden vom Backend bereitgestellt und erst anschließend an `InputDevice` übergeben.
    
* Die konkrete Hardware-Implementierung bleibt hinter `IInputDeviceBackend` verborgen.
    
* Hardware-spezifische Funktionen wie das Zurücksetzen des Maus-Deltas werden optional über `IInputMouseDeltaResetControl` angebunden.
    
* Der Lifecycle der Geräte wird zentral durch `InputDevice` kontrolliert.
    

Eine alternative Architektur ist im bereitgestellten Quellcode **nicht dokumentiert**.

### ❓ Fehlerverhalten?

`InputDevice` behandelt Fehler abhängig vom jeweiligen Vorgang:

* **Konstruktion**:
    
    * `null` beim `ILogger` führt unmittelbar zu einer `ArgumentNullException`.
        
* **Attachment**:
    
    * `null` führt zu einer `ArgumentNullException`.
        
    * Ein Attachment nach der Initialisierung führt zu einer `InvalidOperationException`.
        
    * Eine Verwendung nach `Dispose` führt zu einer `ObjectDisposedException`.
        
* **Initialisierung**:
    
    * `null` beim `InputState` führt zu einer `ArgumentNullException`.
        
    * Eine erneute Initialisierung führt zu einer `InvalidOperationException`.
        
* **Polling**:
    
    * `null` beim `InputState` führt zu einer `ArgumentNullException`.
        
    * Nach `Dispose` wird eine `ObjectDisposedException` ausgelöst.
        
    * Vor der Initialisierung oder ohne Geräte wird das Polling ohne weitere Verarbeitung beendet.
        
* **Dispose**:
    
    * Fehler bei der Freigabe einzelner Geräte werden abgefangen und protokolliert.
        
    * Dadurch wird die Freigabe weiterer Geräte nicht durch einen Fehler eines einzelnen Geräts verhindert.
        

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

`InputDevice` hält eine Liste der aktuell verwalteten `IInputDeviceBackend`-Instanzen.

Die Geräte werden zunächst über `AttachDevices()` gesetzt. Anschließend initialisiert `Initialize()` jedes Gerät und registriert dessen Events am gemeinsamen `InputState`.

Während der Runtime ruft `Poll()` die einzelnen Geräte nacheinander auf, damit diese ihren aktuellen Zustand in den `InputState` schreiben können.

Beim Beenden werden zunächst die registrierten Events entfernt und anschließend die einzelnen Geräte verworfen.

Zusätzlich kann ein optionales `IInputMouseDeltaResetControl` angebunden werden.

### ❓ Welche Prozesse führt sie aus?

1. **Attach**: Übernimmt die vom Backend bereitgestellte Geräteliste.
    
2. **Delta-Control Attachment**: Übernimmt optional das Backend-Control für das Zurücksetzen des Maus-Deltas.
    
3. **Initialize**: Initialisiert jedes angeschlossene Gerät und registriert dessen Events am `InputState`.
    
4. **Poll**: Pollt alle angeschlossenen Geräte und übergibt ihnen den `InputState`.
    
5. **Dispose**: Entfernt registrierte Events und gibt alle angeschlossenen Geräte frei.
    
* **Was darf sie nicht tätigen?**
    
    * Geräte dürfen nach erfolgter Initialisierung nicht mehr angehängt werden.
        
    * Das Delta-Control darf nach erfolgter Initialisierung nicht mehr geändert werden.
        
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**
    
    * `InputDevice` übernimmt ausschließlich die Verwaltung des Geräte-Lifecycles.
        
    * Die eigentliche Verarbeitung der Input-Daten erfolgt außerhalb dieser Klasse.
        

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Verwaltung der aktiven `IInputDeviceBackend`-Instanzen.
        
    * Initialisierung der angeschlossenen Geräte.
        
    * Registrierung und Entfernung der Geräte-Events.
        
    * Polling der angeschlossenen Geräte.
        
    * Verwaltung des optionalen `IInputMouseDeltaResetControl`.
        
    * Ordnungsgemäße Freigabe der Geräte.
        
    * Verwaltung des eigenen Initialisierungs- und Disposal-Zustands.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die konkrete Implementierung der Hardware-Geräte.
        
    * Die Interpretation oder Analyse der Input-Daten.
        
    * Die Verarbeitung von Input-Action-Maps.
        
    * Die Verwaltung des übergeordneten Input-Lifecycles.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `IReadOnlyList<IInputDeviceBackend>` über `AttachDevices()`.
        
    * Optionales `IInputMouseDeltaResetControl` über `AttachDeltaControl()`.
        
    * `InputState` über `Initialize()` und `Poll()`.
        
* **Output**:
    
    * Die angeschlossenen Geräte schreiben ihre Zustandsdaten über `Poll()` in den übergebenen `InputState`.
        
    * Die Geräte registrieren während `Initialize()` ihre Zustandsereignisse am `InputState`.
        
* **Datenfluss**:
    

```text
IInputDeviceBackend
        ↓
   InputDevice
        ↓
   Initialize
        ↓
   RegisterEvents
        ↓
   InputState
        ↑
      Poll
        ↑
IInputDeviceBackend
```

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

Im bereitgestellten Quellcode ist **kein explizites Threading- oder Synchronisationsverhalten definiert**.

Die Klasse verwendet keine sichtbaren Synchronisationsmechanismen wie Locks oder thread-sichere Collections.

### ❓ Hat es besondere Performance Regeln?

Das Polling verwendet eine indexbasierte `for`-Schleife über die gespeicherte Geräteliste.

Dadurch wird beim Durchlaufen der Geräte kein Enumerator verwendet.

Das Polling selbst führt keine erkennbaren zusätzlichen Allokationen innerhalb der Schleife aus.

### ❓ Gibt es bestimmte Voraussetzungen?

* `AttachDevices()` muss vor `Initialize()` ausgeführt werden, wenn Geräte verwendet werden sollen.
    
* `AttachDeltaControl()` muss vor `Initialize()` ausgeführt werden.
    
* `InputState` muss für `Initialize()` und `Poll()` gültig sein.
    
* Nach `Initialize()` dürfen weder Geräte noch das Delta-Control verändert werden.
    
* Nach `Dispose()` darf die Instanz nicht mehr für weitere Lifecycle-Operationen verwendet werden.
    
* Eine leere Geräteliste ist zulässig. In diesem Fall wird die Initialisierung erfolgreich abgeschlossen, jedoch bleibt die Hardware inaktiv.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* Eine bereits initialisierte Instanz kann nicht erneut initialisiert werden.
    
* Nach der Initialisierung bleibt die Geräteliste unverändert.
    
* Nach der Initialisierung bleibt das Delta-Control unverändert.
    
* `Poll()` verarbeitet nur Geräte, wenn `InputDevice` initialisiert wurde und mindestens ein Gerät vorhanden ist.
    
* `Dispose()` ist idempotent: Eine bereits verworfene Instanz wird bei einem weiteren `Dispose()`-Aufruf nicht erneut verarbeitet.
    
* Bei der Freigabe eines Geräts wird dessen Fehler isoliert behandelt, sodass die weiteren Geräte weiterhin freigegeben werden können.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

`InputDevice` besitzt einen eigenen **Geräte-Lifecycle**:

1. `Attach`
    
2. `Initialize`
    
3. `Poll`
    
4. `Dispose`
    

Zusätzlich kann zwischen `Attach` und `Initialize` das optionale `DeltaControl` angebunden werden.

Die Klasse implementiert selbst keine `Tick`-, `PreTick`- oder `PostTick`-Schnittstelle.

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

`InputDevice` stellt sicher, dass die angeschlossenen Hardware-Geräte innerhalb ihres vorgesehenen Lifecycles korrekt verwaltet werden.

Dabei übernimmt sie:

* die Übernahme der Geräte,
    
* deren Initialisierung,
    
* das frameweise Polling,
    
* die Event-Registrierung und -Entfernung,
    
* sowie die abschließende Freigabe.
    

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wenn `Initialize()` nicht ausgeführt wird, werden die angeschlossenen Geräte nicht initialisiert und ihre Events nicht registriert.

`Poll()` führt in diesem Zustand keine Geräteverarbeitung aus.

Wenn `Dispose()` nicht ausgeführt wird, werden die angeschlossenen Geräte nicht durch `InputDevice` freigegeben und registrierte Events nicht entfernt.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Das Diagramm beschreibt den **Geräte-Lifecycle und den Datenfluss zwischen Backend-Geräten und `InputState`**.

```mermaid
graph TD
    Backend[IInputDeviceBackend] -->|AttachDevices| Device[InputDevice]
    Delta[IInputMouseDeltaResetControl] -->|AttachDeltaControl| Device

    Device -->|Initialize| Backend
    Device -->|RegisterEvents| State[InputState]

    Backend -->|Poll State| Device
    Device -->|Schreibt Zustandsdaten| State

    Device -->|UnregisterEvents| Backend
    Device -->|Dispose| Backend
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

* **Klassen**:
    
    * `InputDevice`
        
    * `InputState`
        
* **Interfaces**:
    
    * `IInputDevice`
        
    * `IInputDeviceBackend`
        
    * `IInputMouseDeltaResetControl`
        
    * `IDisposable`
        
* **Systeme**:
    
    * Input-Subsystem
        
    * Input-Backend
        
* **Weitere Dokumentation**:
    
    * `InputManager`
        
    * `IInputDevice`
        

---
