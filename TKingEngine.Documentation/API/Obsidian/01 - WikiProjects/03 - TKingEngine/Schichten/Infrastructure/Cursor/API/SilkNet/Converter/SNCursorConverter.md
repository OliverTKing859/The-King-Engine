---
Datum: 31.07.2026
Siehe auch:
  - "[[CursorBackend]]"
  - "[[SNCursorBackend]]"
  - "[[SNCursorDevice]]"
Tags:
  - Documentation
  - Infrastructure
  - Cursor
  - Converter
---

# ⚙️ CursorConverter

Die statische Klasse `CursorConverter` bildet Engine-interne Cursorzustände auf die jeweils bestmöglichen plattformspezifischen Cursorzustände von Silk.NET ab.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure`
      
* **Namespace**: 
      
    * **Schnittstelle**: Nicht vorhanden
          
    * **Implementierung**: `TKingEngine.Infrastructure.Cursor.API.SilkNet.Converter`
          

### ❓ Warum existiert diese Klasse?

Die Klasse existiert als statische Utility-Klasse, um eine unidirektionale Mapping-Logik zwischen den abstrakten Engine-Cursor-Modi (`EngineCursorMode`) und den plattformspezifischen Silk.NET-Cursor-Modi (`SilkNetCursorMode`) bereitzustellen. Die Klasse kapselt ausschließlich die Abbildungslogik zwischen Engine- und Plattform-Enums und stellt sicher, dass plattformspezifische Einschränkungen zentral behandelt werden.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
      
    * Nicht vorhanden
          
* **Typenbeziehungen / Abhängigkeiten**:
      
    * `TKingEngine.Abstractions.Module.Cursor.Modes.CursorMode` (Aliased als `EngineCursorMode`) – *Quell-Enum für die Konvertierung.*
          
    * `Silk.NET.Input.CursorMode` (Aliased als `SilkNetCursorMode`) – *Ziel-Enum für die Konvertierung.*
          
* **Klasseneigenschaften**:
      
    * `internal static class` (Kann nicht instanziiert oder vererbt werden).
          

### ❓ Warum wurde diese Architektur entschieden?

Die Wahl einer statischen Utility-Klasse trennt die Konvertierungslogik von der eigentlichen Cursor-Verwaltung.

**Gründe für das Design:**

* **Kapselung von Plattform-Einschränkungen:** Silk.NET und GLFW unterstützen keine nativen "Confined"-Modi (`Confined` und `ConfinedHidden`). Die Konvertierung auf die entsprechenden Basismodi (`Normal` und `Hidden`) wird zentral in dieser Klasse definiert, während das eigentliche Clamping in höheren Schichten erfolgt.
      
* **Leichtgewichtigkeit:** Als rein statische Konvertierungsfunktion erzeugt das Mapping keine Allokationen und benötigt keinen Objektzustand.
      

### ❓ Fehlerverhalten?

* **Was passiert genau bei Exception Fehlern?**: Es werden keine Exceptions geworfen.
      
* **Werden Fehler behandelt oder weitergegeben?**: Für nicht unterstützte Enumwerte wird absichtlich `SilkNetCursorMode.Normal` zurückgegeben.
      

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Die Klasse stellt eine statische Methode `ToSilkNetMode(EngineCursorMode CursorMode)` bereit, welche den eingehenden `EngineCursorMode` per `switch`-Ausdruck auf einen `SilkNetCursorMode` abbildet.

### ❓ Welche Prozesse führt sie aus?

1. **ToSilkNetMode:** Ordnet jeden `EngineCursorMode` dem nächstmöglichen `SilkNetCursorMode` zu:
      
    * `EngineCursorMode.Visible` ➔ `SilkNetCursorMode.Normal`
          
    * `EngineCursorMode.Hidden` ➔ `SilkNetCursorMode.Hidden`
          
    * `EngineCursorMode.Locked` ➔ `SilkNetCursorMode.Disabled`
          
    * `EngineCursorMode.Confined` ➔ `SilkNetCursorMode.Normal` (da kein nativer GLFW-Support)
          
    * `EngineCursorMode.ConfinedHidden` ➔ `SilkNetCursorMode.Hidden` (da kein nativer GLFW-Support)
          
    * Fallback (`_`) ➔ `SilkNetCursorMode.Normal`
          

* **Was darf sie nicht tätigen?**: Sie darf keine Zustandshaltung durchführen, keine direkte Plattform-API aufrufen und das Bounding-Box-Clamping für `Confined`-Zustände nicht selbst berechnen.
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt reine Transformationsaufgaben für höhere Cursor-Pipeline-Schichten aus.

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
      
    * Exaktes und korrektes Mapping von `EngineCursorMode` auf `SilkNetCursorMode`.
          
    * Sichere Behandlung nicht unterstützter Plattformzustände.
          
* **Ausdrücklich nicht verantwortlich für**:
      
    * Das physische Beschränken der Mauszeiger-Position (Bounding Box Confinement Clamping).
          
    * Die Interaktion mit Silk.NET-Input-Devices oder Fenstern.
          
    * Die Verfeinerung oder Verarbeitung von Input-Events.
          

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**: `EngineCursorMode CursorMode`
      
* **Output**: `SilkNetCursorMode`
      
* **Datenfluss**: Ein `EngineCursorMode` wird der Methode `ToSilkNetMode()` übergeben und als entsprechender plattformkompatibler `SilkNetCursorMode` zurückgegeben.
      

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Thread-Safe**: Da die Klasse zustandslos ist und nur eine reine, statische Funktion ohne Nebeneffekte ausführt, ist sie vollkommen thread-sicher.
      

### ❓ Hat es besondere Performance Regeln?

* Reine Inline-Konvertierung ohne Speicherallokationen (Zero Allocation).
      

### ❓ Gibt es bestimmte Vorraussetzungen?

* Keine.
      

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Gibt für jeden gültigen oder ungültigen `EngineCursorMode` garantiert einen validen `SilkNetCursorMode` zurück (kein Null-Wert, keine Exception).
      

---

## 🩷 Cycle

Nicht relevant. (Die Klasse nimmt an keinen Orchestrator- oder Lifecycle-Phasen teil).

---

## 🐍 Pipeline

Nicht relevant.

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    Engine[Engine Cursor Pipeline] -->|Input: EngineCursorMode| Converter[CursorConverter.ToSilkNetMode]
    Converter -->|Output: SilkNetCursorMode| SilkNet[Silk.NET Platform Layer]
````

* **Klassen / Enums**:
    
    * `TKingEngine.Abstractions.Module.Cursor.Modes.CursorMode`
        
    * `Silk.NET.Input.CursorMode`
        

---
