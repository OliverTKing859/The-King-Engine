---
Datum: 30.07.2026
Siehe auch:
  - "[[InputBackendSubsystem]]"
  - "[[SNInputConverter]]"
  - "[[SNInputDevice]]"
Tags:
  - Documentation
  - Infrastructure
  - Input
  - SilkNet
  - Backend
---

# 🛠️ Silk-Net-Input-Backend

Die Klasse `SilkNetInputBackend` bildet eine konkrete **Silk.NET-Implementierung** des `IInputBackend`-Interfaces innerhalb der TKingEngine. Sie fungiert als Low-Level-Brücke (Infrastructure Seam) zwischen dem nativen Silk.NET-Input-Kontext und den abstrahierten Input-Systemen der Engine.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure`
    
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Abstractions.Infrastructure.Input.Backend`
        
    * **Implementierung**: `TKingEngine.Infrastructure.Input.API.SilkNet`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert, um native Ressourcenallokationen und die Initialisierung des Silk.NET-Input-Systems zu verzögern (**Deferred Initialization**). Bei der Instanziierung werden lediglich Konfigurationsparameter gespeichert. Die eigentliche Erzeugung nativer Hardware-Kontexte und Geräte erfolgt erst explizit durch den Aufruf der `Initialize()`-Methode.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IInputBackend` – *Low-Level-Vertrag für das Hardware-Input-Lifecycle-Management, Geräte-Instanziierung und Mouse-Delta-Steuerung.*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        
    * `internal` (Kapselung innerhalb des Infrastructure-Layers).
        

#### Schnittstellen-Dokumentationen

##### `IInputBackend`

* **Schnittstelle**: `IInputBackend`
    
* **Namespace**: `TKingEngine.Abstractions.Infrastructure.Input.Backend`
    
* **Verantwortung**: Definiert Methoden für die Initialisierung nativer Kontexte (`Initialize`), das Abfragen der erzeugten Eingabegeräte (`GetDevices`) und den Zugriff auf die optionale Maus-Delta-Unterdrückung (`GetMouseDeltaControl`).
    

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur wurde so gewählt, um native Plattform-Abhängigkeiten und Silk.NET-Spezifika vollständig hinter der Engine-Abstraktion zu kapseln.

* **Gründe für das Design:**
    
    * **Ressourcenschonung & Entkopplung:** Keine Zuweisung nativer Windows-/Plattform-Handles während der Konstruktor-Phase.
        
    * **Infrastruktur-Seam:** Der native Silk.NET `IInputContext` wird in `SilkNetInputContext` verborgen und nicht nach außen hin exponiert.
        

### ❓ Fehlerverhalten?

* **Behandlung von nicht-initialisierten Aufrufen**:
    
    * WIRD `GetDevices()` aufgerufen, bevor `Initialize()` ausgeführt wurde, wirft die Klasse eine `InvalidOperationException`.
        
    * WIRD `GetMouseDeltaControl()` vor `Initialize()` aufgerufen, wird der Aufruf abgefangen und es wird `null` zurückgegeben.
        * Gibt `null` zurück, wenn das Backend nicht initialisiert wurde oder keine Maus-Delta-Steuerung verfügbar ist.
        

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Die `SilkNetInputBackend`-Klasse nimmt beim Erzeugen eine `InputBackendContext`-Instanz entgegen. Beim Aufruf von `Initialize()` instanziiert sie intern einen `SilkNetInputContext`, der wiederum den abstrakten `IWindowInputContext` in den nativen `SilkNetWindowInputContext` umwandelt. Über den internen Kontext werden anschließend die Eingabegeräte erzeugt oder die Delta-Control-Schnittstelle abgefragt.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktor:** Nimmt `InputBackendContext` entgegen und speichert diesen intern ab, ohne native Handles zu erzeugen.
    
2. **Initialize:** Instanziiert das native Kontext-Wrapper-Objekt `SilkNetInputContext` unter Verwendung der gespeicherten Konfiguration.
    
3. **GetDevices:** Erstellt (oder liefert bei gecachter Implementierung) die konfigurierten Eingabegeräte über `SilkNetInputContext`.
    
4. **GetMouseDeltaControl:** Fragt die Maus-Delta-Rücksetzfunktion über den internen `SilkNetInputContext` ab.
    
* **Was darf sie nicht tätigen?**: Native `Silk.NET.Input`-Typen direkt über die eigene Klassengrenze hinweg nach außen exponieren.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie agiert als Bridge für die High-Level-Input-Systeme der Engine, um Zugriff auf die native Hardware zu gewähren.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Verwaltung des Lebenszyklus des Silk.NET-Input-Backends.
        
    * Verzögerte Erzeugung des nativen `SilkNetInputContext`.
        
    * Koordiniert die Erstellung des nativen Eingabekontexts und delegiert die Geräteerzeugung an `SilkNetInputContext`.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die direkte Verarbeitung oder Abfrage von konkreten Tasten- und Mauseingaben (Dies obliegt den jeweiligen `IInputDevice`-Implementierungen wie `SilkNetKeyboardDevice`, `SilkNetMouseDevice`, etc.).
        
    * Das direkte Rendern oder Verwalten von Fenster-Instanzen.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `InputBackendContext` (enthält `WindowInputContext`, `DeviceConfig`, `Logger`) beim Konstruktoraufruf.
        
* **Output**:
    
    * `IReadOnlyList<IInputDevice>` über `GetDevices()`.
        
    * `IInputMouseDeltaResetControl?` über `GetMouseDeltaControl()`.
        
* **Datenfluss**: Die Infrastruktur-Konfiguration fließt hinein, wird bei `Initialize()` in den nativen Kontext konvertiert und stellt abstrahierte `IInputDevice`-Implementierungen bereit, welche die nativen Silk.NET-Geräte kapseln.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**. Es sind keine expliziten Synchronisationsmechanismen im Quellcode enthalten.
    

### ❓ Hat es besondere Performance Regeln?

* Keine Allokation von nativen System-Handles vor dem Aufruf von `Initialize()`.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Vor dem Aufruf von `GetDevices()` **MUSS** die Methode `Initialize()` erfolgreich ausgeführt worden sein.
    
* Der übergebene `IWindowInputContext` im `InputBackendContext` muss sich erfolgreich in einen `SilkNetWindowInputContext` casten lassen.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Bis zum Aufruf von `Initialize()` werden keinerlei native Plattform-Ressourcen belegt.
    

---

## 🩷 Cycle

Nicht relevant. Die Klasse implementiert keine Orchestrator- oder Engine-Lifecycle-Phasen (`IModule`, `IBuildableModule`, etc.) direkt.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

`InputBackendContext` ➔ `SilkNetInputBackend` ➔ `Initialize` ➔ `SilkNetInputContext` ➔ `CreateDevices` ➔ `IReadOnlyList<IInputDevice>`

`SilkNetInputContext` ➔ `GetMouseDeltaControl()` ➔ `IInputMouseDeltaResetControl`

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    Context[InputBackendContext] .-> Backend[SilkNetInputBackend]
    Backend ==>|implementiert| IBackend[IInputBackend]
    
    Backend -->|erzeugt bei Initialize| NetContext[SilkNetInputContext]
    
    NetContext .->|wandelt um| WindowCtx[SilkNetWindowInputContext]
    
    NetContext -->|erzeugt| Keyboard[SilkNetKeyboardDevice]
    NetContext -->|erzeugt| Mouse[SilkNetMouseDevice]
    NetContext -->|erzeugt| Gamepad[SilkNetGamepadDevice]
    
    Keyboard ==>|implementiert| IDevice[IInputDevice]
    Mouse ==>|implementiert| IDevice
    Gamepad ==>|implementiert| IDevice
    
    Mouse ==>|implementiert| IDelta[IInputMouseDeltaResetControl]
```

* **Interfaces**:
    
    * `IInputBackend`
        
    * `IInputDevice`
        
    * `IInputMouseDeltaResetControl`
        
    * `IWindowInputContext`
        
* **Klassen / Komponenten**:
    
    * `SilkNetInputContext`
        
    * `InputBackendContext`
        
    * `SilkNetWindowInputContext`
        
    * `SilkNetKeyboardDevice`
        
    * `SilkNetMouseDevice`
        
    * `SilkNetGamepadDevice`
        

---
