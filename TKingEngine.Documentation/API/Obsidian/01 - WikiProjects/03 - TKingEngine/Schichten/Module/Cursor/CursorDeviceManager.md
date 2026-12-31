---
Datum: 29.08.2026
Siehe auch:
  - "[[CursorFacade]]"
  - "[[CursorState]]"
  - "[[CursorAPI]]"
Tags:
  - Documentation
  - Module
  - Cursor
  - Device
  - Manager
---

# 🧠 CursorDeviceManager & ICursorDeviceManager

Die Klasse `CursorDeviceManager` und das zugehörige Interface `ICursorDeviceManager` bilden die Verwaltungsschicht für die geräteabhängige Cursor-Steuerung innerhalb der Engine. Sie verwalten die Anbindung einer konkreten `ICursorDevice`-Instanz, leiten Befehle zur Positionierung und Modus-Steuerung weiter und kontrollieren den Lebenszyklus des Subsystems.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules.Cursor.Device`
    
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Modules.Cursor.Device`
        
    * **Implementierung**: `TKingEngine.Modules.Cursor.Device`
        
    * **Verwendete Abstraktionen**: `ICursorDeviceManager`, `ICursorDeviceControl`, `IDisposable`, `ICursorDevice`, `ILogger`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert, um als zentraler Manager für das aktuell aktive Cursor-Gerät zu dienen. Sie entkoppelt die Weiterleitung von Cursor-Steuerungsbefehlen von der eigentlichen Hardware- oder Low-Level-Implementierung (`ICursorDevice`), garantiert, dass zu jedem Zeitpunkt höchstens ein Gerät eingebunden ist, und kapselt den Freigabe-Zustand des Subsystems.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Klassenabhängigkeiten**:
    
    * Unterklassenabhängigkeiten: Nicht relevant (Klasse nutzt keine Vererbungshierarchien von Subklassen).
        
* **Verträge / Schnittstellen**:
    
    * `ICursorDeviceManager` – *Definiert den grundlegenden Management- und Lifecycle-Vertrag (`Dispose`).*
        
    * `ICursorDeviceControl` – *Definiert Befehle zur Cursor-Steuerung wie `SetMode` und `ConstrainPosition` (wird von CursorDeviceManager implementiert).*
        
    * `IDisposable` – *Standard-Schnittstelle zur Freigabe von Ressourcen.*
        
    * `ICursorDevice` – *Vertrag für das angebundene physische/konkrete Cursor-Gerät.*
        
* **Klasseneigenschaften**:
    
    * `internal` (Nur innerhalb der jeweiligen Assembly sichtbar).
        

#### **Schnittstellen-Dokumentationen**

##### `ICursorDeviceManager`
Stellt die Management-Schnittstelle des Cursor-Geräte-Subsystems dar und deklariert die Methode `Dispose()` zur Beendigung des Zustands und Freigabe von Ressourcen.

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur nutzt das **Manager- und Delegation-Muster**: Die Komponente kapselt die Verwaltung und Delegierung von Cursor-Befehlen an ein austauschbares `ICursorDevice`.

* **Warum wurde diese Umgesetzt?**:
    
    * **Entkopplung:** Höhere Subsysteme müssen keine Konkrete Hardware-Instanz halten, sondern interagieren über die Steuerungsschnittstellen.
        
    * **Single Device Guarding:** Durch die explizite Bindung (`AttachDevice`) wird sichergestellt, dass nicht mehrere Geräte gleichzeitig Konflikte bei der Cursor-Steuerung verursachen.
        
* **Hätte es alternativen gegeben?**:
    
    * Direktes Aufrufen des `ICursorDevice` ohne Managerschicht. Dies hätte jedoch die Lifecycle-Steuerung, das Guarding gegen Mehrfachanbindungen und die zentrale Fehlerbehandlung bei fehlenden Geräten erschwert.
        

### ❓ Fehlerverhalten?

* **Null-Prüfung im Konstruktor:** Ist `logger` `null`, wirft der Konstruktor eine `ArgumentNullException` (`ArgumentNullException.ThrowIfNull(logger)`).
    
* **Statusprüfung (Disposed):** Befindet sich der Manager im verworfenen Zustand (`disposed == true`), werfen `AttachDevice` sowie geräteabhängige Operationen (`GetAttachedDevice`) eine `ObjectDisposedException`.
    
* **Validierung der Geräte-Anbindung:**
    
    * Wird `AttachDevice` mit `null` aufgerufen, wird eine `ArgumentNullException` geworfen.
        
    * Wird `AttachDevice` aufgerufen, während bereits ein Gerät angebunden ist (`device is not null`), wird eine `InvalidOperationException` geworfen.
        
    * Werden Steuerungsmethoden (`SetMode`, `ConstrainPosition`) aufgerufen, ohne dass ein Gerät angehängt wurde, wirft `GetAttachedDevice` eine `InvalidOperationException`.
        

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Nach der Erzeugung über den Konstruktor nimmt der `CursorDeviceManager` mittels `AttachDevice` eine Referenz auf ein `ICursorDevice` entgegen. Nachfolgende Aufrufe der `ICursorDeviceControl`-Methoden (`SetMode`, `ConstrainPosition`) werden intern über die Hilfsmethode `GetAttachedDevice()` validiert und direkt an das angebundene `ICursorDevice` weitergeleitet. Bei `Dispose()` wird die Referenz zum Gerät getrennt und der Manager für weitere Zugriffe gesperrt.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion:** Prüft den übergebenen `ILogger` auf `null` und speichert diesen.
    
2. **Device Attachment:** Validiert den Zustand, stellt sicher, dass kein Gerät angebunden ist, speichert die `ICursorDevice`-Referenz und protokolliert den Vorgang via `logger.Info`.
    
3. **Command Forwarding:** Holt bei Aufruf von `SetMode` oder `ConstrainPosition` das angebundene Gerät und delegiert den Befehl unverändert weiter.
    
4. **Disposal:** Protokolliert den Beginn und das Ende der Entsorgung via `logger.Debug`, setzt die `device`-Referenz auf `null` und markiert `disposed` auf `true`.
    
* **Was darf sie nicht tätigen?**: Sie darf Positionsberechnungen oder Modus-Logiken nicht selbst ausführen oder manipulieren; diese obliegen allein dem `ICursorDevice`. Sie darf zudem nicht mehr als ein Gerät gleichzeitig halten.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt Verwaltungs- und Weiterleitungsaufgaben für das übergeordnete Cursor-Subsystem aus.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Verwaltung der Lebensdauer und Bindung des aktiven `ICursorDevice`.
        
    * Weiterleitung von `ICursorDeviceControl`-Befehlen an das gebundene Gerät.
        
    * Durchsetzung von Laufzeit-Regeln (z. B. Schutz vor Mehrfach-Anbindung oder Zugriff nach Freigabe).
        
    * Diagnose-Logging von Lifecycle-Events des Moduls.
        
* **Nicht Verantwortlich für**:
    
    * Die mathematische oder betriebssystemspezifische Umsetzung von `SetMode` und `ConstrainPosition`.
        
    * Die Erzeugung der konkreten `ICursorDevice`-Instanzen.
        
* **Andere Klassen sind verantwortlich für**:
    
    * Concretions von `ICursorDevice`: Verantwortlich für die Interaktion mit dem OS/Fenstersystem bezüglich Cursoranzeige und -begrenzung.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `ILogger logger` (Konstruktor)
        
    * `ICursorDevice cursorDevice` (via `AttachDevice`)
        
    * `CursorMode cursorMode` (via `SetMode`)
        
    * `Vec2F<double> position` (via `ConstrainPosition`)
        
* **Output**:
    
    * Kein expliziter Rückgabewert bei Befehlsmethoden (`void`). Interne Abfrage `GetAttachedDevice()` liefert das `ICursorDevice`.
        
* **Datenfluss**: Steuerungsdaten (`CursorMode`, `Vec2F<double>`) fließen über `ICursorDeviceControl`-Methoden in den `CursorDeviceManager` hinein und werden direkt an das aktuell gebundene `ICursorDevice` durchgereicht.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **❗Nicht-Thread-Sicher (Not-Thread-Safe)**.
    
* **Warum ist dieses Verhalten so?**: Es sind keine Synchronisationsmechanismen (z. B. `lock`-Statements oder atomare Operationen) vorhanden. Der Zugriff auf den Cursor-Zustand erfolgt im Threading-Modell der Engine in der Regel deterministisch über den Haupt-/Render-Thread.
    

### ❓ Hat es besondere Performance Regeln?

* Nahezu overhead-freie Weiterleitung von Befehlen durch direkte Methodenaufrufe ohne Allokationen während des Steuerungszyklus.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* Ein valider `ILogger` muss bei Konstruktion übergeben werden.
    
* Vor dem Aufruf von Steuerungsmethoden muss ein valides `ICursorDevice` über `AttachDevice` zugewiesen worden sein.
    

### ❓ Welche Garantien, Invarianten und Regeln gelten?

* **Garantien**: Nach erfolgreichem `AttachDevice` und vor dem `Dispose` ist `device` garantiert nicht `null`.
    
* **Invarianten**: Nach dem Aufruf von `Dispose()` bleibt der Manager dauerhaft im entsorgten Zustand (`disposed == true`) und Referenzen auf Geräte werden gelöscht.
    
* **Welche Regeln**:
    
    * Es darf maximal ein `ICursorDevice` gebunden werden.
        
    * Nach `Dispose()` dürfen keine weiteren Operationen auf dem Manager ausgeführt werden.
        

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Der Lebenszyklus der Klasse gliedert sich wie folgt:

1. **Instanziierung** (Konstruktor)
    
2. **Initalisierung/Binding** (`AttachDevice`)
    
3. **Operational Phase** (Wiederholte Aufrufe von `SetMode` / `ConstrainPosition` während der Frame-Pipeline)
    
4. **Termination** (`Dispose`)
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie fungiert im Laufzeit-Cycle als Verbindungselement zwischen Steuerungsanfragen und dem physikalischen Treiber/Gerät.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wird `AttachDevice` im Lifecycle übersprungen, schlagen alle Steuerungsversuche fehl (`InvalidOperationException`). Wird `Dispose()` am Ende des Engine-Lifecycles nicht aufgerufen, bleibt die Referenz auf das `ICursorDevice` aufrecht erhalten.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

Das folgende Diagramm beschreibt den Kontroll- und Befehlsfluss innerhalb des `CursorDeviceManager`:

```mermaid
graph TD
    Client[Cursor Subsystem / Client] -->|AttachDevice| Manager[CursorDeviceManager]
    Client -->|SetMode / ConstrainPosition| Manager
    
    subgraph Execution & Validation
        Manager -->|1. Check Disposed & Null| Check{Attached Device Present?}
        Check -->|Yes| Device[ICursorDevice]
        Check -->|No / Disposed| Err[Throw Exception]
    end
    
    Device -->|Execute OS/Hardware Cursor Action| HW[OS / Window System]
```

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
classDiagram
    
    class ICursorDeviceManager {
        <<interface>>
        +Dispose() void
    }
    
    class ICursorDeviceControl {
        <<interface>>
        +SetMode(CursorMode) void
        +ConstrainPosition(Vec2F~double~) void
    }
    
    class IDisposable {
        <<interface>>
        +Dispose() void
    }
    
    class ICursorDevice {
        <<interface>>
        +SetMode(CursorMode) void
        +ConstrainPosition(Vec2F~double~) void
    }
    
    class CursorDeviceManager {
        -ILogger logger
        -ICursorDevice device
        -bool disposed
        +CursorDeviceManager(ILogger)
        +AttachDevice(ICursorDevice) void
        +SetMode(CursorMode) void
        +ConstrainPosition(Vec2F~double~) void
        +Dispose() void
        -GetAttachedDevice() ICursorDevice
    }
    
    ICursorDeviceManager <|.. CursorDeviceManager
    ICursorDeviceControl <|.. CursorDeviceManager
    IDisposable <|.. CursorDeviceManager
    CursorDeviceManager o--> ICursorDevice : manages & delegates
```

* **Interfaces**:
    
    * `ICursorDeviceManager`
        
    * `ICursorDeviceControl`
        
    * `ICursorDevice`
        
    * `IDisposable`
        
* **Enums**:
    
    * `CursorMode`
        
* **Klassen**:
    
    * `CursorDeviceManager`
        
* **Systeme**:
    
    * `TKingEngine.API.Infrastructure.Logger` (`ILogger`, `LogCategory`)
        
    * `TKingEngine.Mathematics.Albredo.Vector2` (`Vec2F`)
        

## 📄 Weitere relevante Dokumentation

* `ICursorDevice` API-Dokumentation
    
* `ICursorDeviceControl` Interface-Spezifikation
    
* Engine Logging Subsystem Documentation
    

---
